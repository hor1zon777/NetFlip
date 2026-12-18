using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

[assembly: AssemblyTitle("NetFlip")]
[assembly: AssemblyProduct("NetFlip")]
[assembly: AssemblyVersion("1.0.1.0")]

namespace NetFlip
{
    internal sealed class MainView
    {
        public readonly Window Window;
        readonly IAdapters devices;
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        readonly ListBox cards;
        readonly RadioButton wired, all;
        readonly Button change, refresh;
        readonly StackPanel mainPanel;
        readonly Grid disableDialog;
        readonly Button cancelDisable;
        TaskCompletionSource<bool> pendingDisable;
        readonly Border details;
        readonly TextBlock changeText, empty;
        List<Adapter> snapshot = new List<Adapter>();
        Guid? preferred;
        bool reading, working, initial = true;
        int generation;
        Adapter Selected { get { return cards.SelectedItem as Adapter; } }

        public MainView(IAdapters devices)
        {
            this.devices = devices;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
                Window = (Window)XamlReader.Load(stream);
            cards = (ListBox)Window.FindName("Cards");
            all = (RadioButton)Window.FindName("All");
            wired = (RadioButton)Window.FindName("Wired");
            refresh = (Button)Window.FindName("Refresh");
            change = (Button)Window.FindName("Switch");
            details = (Border)Window.FindName("Details");
            empty = (TextBlock)Window.FindName("Empty");
            changeText = (TextBlock)Window.FindName("SwitchText");
            cards.SelectionChanged += delegate {
                if (Selected != null) preferred = Selected.Id;
                UpdateAction();
            };
            all.Checked += delegate { Render(); };
            wired.Checked += delegate { Render(); };
            refresh.Click += async delegate { await RefreshAsync(true); };
            mainPanel = (StackPanel)Window.FindName("MainPanel");
            disableDialog = (Grid)Window.FindName("DisableDialog");
            cancelDisable = (Button)Window.FindName("CancelDisable");
            cancelDisable.Click += delegate { ResolveDisable(false); };
            ((Button)Window.FindName("ConfirmDisable")).Click += delegate { ResolveDisable(true); };
            change.Click += async delegate { await SwitchAsync(); };
            ((Button)Window.FindName("Connections")).Click += delegate {
                try
                {
                    Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "control.exe"),
                        "ncpa.cpl") { WorkingDirectory = Environment.SystemDirectory, UseShellExecute = false });
                }
                catch (Exception ex) { Error(ex.Message); }
            };
            Window.PreviewKeyDown += (sender, e) => {
                if (pendingDisable != null && e.Key == Key.Escape)
                {
                    e.Handled = true;
                    ResolveDisable(false);
                }
            };
            Window.KeyDown += async (sender, e) => {
                if (e.Key == Key.F5) { e.Handled = true; await RefreshAsync(true); }
            };
            timer.Tick += async delegate { await RefreshAsync(false); };
            Window.Loaded += async delegate { timer.Start(); await RefreshAsync(true); };
            Window.Closed += delegate { timer.Stop(); ResolveDisable(false); };
        }

        void Render()
        {
            var visible = snapshot.Where(a => all.IsChecked == true || a.Ethernet).ToList();
            var current = visible.FirstOrDefault(a => a.Id == preferred);
            if (preferred == null && visible.Count > 0) current = visible[0];
            cards.ItemsSource = visible;
            cards.SelectedItem = current;
            if (current != null) cards.ScrollIntoView(current);
            empty.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            empty.Text = all.IsChecked == true ? "没有找到网络接口，请检查设备后刷新。" :
                "没有找到以太网接口，切换到“全部”查看其他接口。";
            UpdateAction();
        }

        void UpdateAction()
        {
            var a = Selected;
            details.DataContext = a;
            cards.IsEnabled = wired.IsEnabled = all.IsEnabled = !working;
            refresh.IsEnabled = !reading && !working;
            change.IsEnabled = a != null && a.CanChange && !working;
            bool enable = a != null && a.Disabled;
            changeText.Text = a == null ? "请选择接口" : !a.CanChange ? "不可操作" :
                working ? (enable ? "正在启用…" : "正在禁用…") : (enable ? "启用接口" : "禁用接口");
            change.Background = new SolidColorBrush(a == null || !a.CanChange ? Color.FromRgb(102,119,143) :
                enable ? Color.FromRgb(32,100,218) : Color.FromRgb(206,51,69));
            AutomationProperties.SetName(change, changeText.Text);
            change.ToolTip = a == null ? null : changeText.Text + "  " + a.Name;
        }

        void Error(string message)
        {
            if (Window.IsVisible)
                MessageBox.Show(Window, message, Window.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        public async Task RefreshAsync(bool manual)
        {
            if (working || reading) return;
            int request = generation;
            reading = true;
            refresh.IsEnabled = false;
            try
            {
                var items = await Task.Run(() => devices.Read());
                if (request != generation) return;
                if (initial || items.Count != snapshot.Count || !items.Zip(snapshot, (a,b) => a.SameAs(b)).All(x => x))
                {
                    initial = false;
                    snapshot = items;
                    Render();
                }
            }
            catch (Exception ex)
            {
                if (request != generation) return;
                initial = true;
                snapshot.Clear();
                Render();
                empty.Text = "读取网络接口失败，请刷新重试。";
                if (manual) Error(empty.Text + Environment.NewLine + ex.Message);
            }
            finally { reading = false; refresh.IsEnabled = !working; }
        }

        void ResolveDisable(bool confirmed)
        {
            if (pendingDisable != null) pendingDisable.TrySetResult(confirmed);
        }

        async Task<bool> ConfirmDisableAsync(Adapter target)
        {
            pendingDisable = new TaskCompletionSource<bool>();
            disableDialog.DataContext = target;
            disableDialog.Visibility = Visibility.Visible;
            mainPanel.IsEnabled = false;
            cancelDisable.Focus();
            try { return await pendingDisable.Task; }
            finally
            {
                pendingDisable = null;
                disableDialog.Visibility = Visibility.Collapsed;
                disableDialog.DataContext = null;
                mainPanel.IsEnabled = true;
            }
        }

        internal async Task SwitchAsync()
        {
            Adapter target = Selected;
            if (working || target == null || !target.CanChange) return;
            bool enable = target.Disabled;
            generation++; // Invalidate an automatic refresh started before the change.
            working = true;
            try
            {
                if (!enable && !await ConfirmDisableAsync(target)) return;
                UpdateAction();
                await Task.Run(() => devices.SetEnabled(target, enable));
                for (int attempt = 0; attempt < 16; attempt++)
                {
                    var items = await Task.Run(() => devices.Read());
                    if (items.Any(a => a.Id == target.Id && a.Admin == (enable ? 1 : 2)))
                    {
                        snapshot = items;
                        Render();
                        return;
                    }
                    await Task.Delay(400);
                }
                Error("Windows 尚未确认“" + target.Name + "”的状态变化，请稍后刷新。");
            }
            catch (Exception ex)
            {
                Error((enable ? "启用" : "禁用") + "“" + target.Name + "”失败。\n" + ex.Message);
            }
            finally
            {
                working = false;
                UpdateAction();
                if (Window.IsActive) change.Focus();
            }
            await RefreshAsync(false);
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            try
            {
                var app = new Application();
                app.Run(new MainView(new WindowsAdapters()).Window);
            }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "NetFlip"); }
        }
    }
}
