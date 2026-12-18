using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace EthernetSwitch
{
    internal static class Tests
    {
        sealed class Fake : IAdapters
        {
            public List<Adapter> Items;
            public int Calls;
            public Guid Last;
            public List<Adapter> Read() { return Items.ToList(); }
            public void SetEnabled(Adapter target, bool enabled)
            {
                Calls++;
                Last = target.Id;
                Items.Single(x => x.Id == Last).Admin = enabled ? 1 : 2;
            }
        }

        static void Check(bool value, string label)
        {
            if (!value) throw new Exception(label);
            Console.WriteLine("PASS  " + label);
        }

        static void Capture(Window window, string file)
        {
            var root = (FrameworkElement)window.Content;
            root.Measure(new Size(558, Double.PositiveInfinity));
            var size = new Size(558, Math.Ceiling(root.DesiredSize.Height));
            root.Arrange(new Rect(size));
            root.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96,96,PixelFormats.Pbgra32);
            var drawing = new DrawingVisual();
            using (var dc = drawing.RenderOpen())
            {
                dc.DrawRectangle(window.Background,null,new Rect(size));
                dc.DrawRectangle(new VisualBrush(root),null,new Rect(size));
            }
            bitmap.Render(drawing);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var output = File.Create("artifacts/tmp/" + file + ".png")) encoder.Save(output);
        }

        static async Task Run()
        {
            // The real adapter provider is only read. All switch actions use fake devices.
            var live = new WindowsAdapters().Read();
            foreach (var a in live)
                Console.WriteLine("{0}  ethernet={1}  admin={2}  {3}", a.Name, a.Ethernet, a.Admin, a.State);
            Check(live.Select(a=>a.Id).Distinct().Count() == live.Count, "unique adapter GUIDs");
            var fake = new Fake { Items = live };
            var view = new MainView(fake);
            var window = view.Window;
            var cards = (ListBox)window.FindName("Cards");
            var button = (Button)window.FindName("Switch");
            var label = (TextBlock)window.FindName("SwitchText");
            var all = (RadioButton)window.FindName("All");
            await view.RefreshAsync(false);
            Check(cards.Items.Count == live.Count(a => a.Ethernet), "ethernet filter");
            Capture(window, "wired");
            all.IsChecked = true;
            Check(cards.Items.Count == live.Count, "all adapters");
            Capture(window, "all");
            var one = new Adapter { Name="以太网", Description="Test A", Id=Guid.NewGuid(), Ethernet=true, Admin=1, Operational=1 };
            var two = new Adapter { Name="以太网 2", Description="Test B", Id=Guid.NewGuid(), Ethernet=true, Admin=1, Operational=2 };
            fake.Items = new List<Adapter> {one,two};
            await view.RefreshAsync(false);
            cards.SelectedIndex=1;
            Check(button.IsEnabled && label.Text == "禁用接口" && two.State == "未连接", "unplugged is enabled");
            await view.SwitchAsync(a=>false);
            Check(fake.Calls == 0, "cancel");
            fake.Items.Reverse();
            await view.RefreshAsync(false);
            Check(cards.SelectedIndex == 0, "selection follows GUID after reorder");
            await view.SwitchAsync(a=>true);
            Check(fake.Calls == 1 && fake.Last == two.Id && one.Admin == 1 && label.Text == "启用接口", "disable only selected");
            await view.SwitchAsync(a=>false);
            Check(fake.Calls == 2 && fake.Last == two.Id && two.Admin == 1 && label.Text == "禁用接口", "enable");
            fake.Items.Remove(two);
            await view.RefreshAsync(false);
            Check(cards.SelectedIndex == -1 && !button.IsEnabled, "no silent replacement on removal");
            fake.Items.Clear();
            await view.RefreshAsync(false);
            Check(!button.IsEnabled && cards.Items.Count == 0, "no devices");
        }

        [STAThread]
        static int Main()
        {
            var app = new Application();
            int result = 1;
            app.Startup += async delegate {
                try { await Run(); result = 0; }
                catch (Exception e) { Console.Error.WriteLine(e); }
                app.Shutdown();
            };
            app.Run();
            return result;
        }
    }
}
