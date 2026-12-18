using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace EthernetSwitch
{
    internal sealed class Adapter
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool Ethernet { get; set; }
        public bool Virtual { get; set; }
        public bool Wifi { get; set; }
        public int Admin { get; set; }
        public int Operational { get; set; }
        public string Mac { get; set; }
        public string IPv4 { get; set; }
        public string Speed { get; set; }

        // A disconnected cable leaves the adapter administratively enabled.
        public bool Disabled { get { return Admin == 2; } }
        public bool Connected { get { return Admin == 1 && Operational == 1; } }
        public bool CanChange { get { return (Admin == 1 || Disabled) && Operational != 6; } }
        public string State
        {
            get
            {
                if (Operational == 6) return "设备不在位";
                if (Disabled) return "已禁用";
                if (Connected) return "已连接";
                if (Admin != 1) return "状态未知";
                return Operational == 2 ? "未连接" : "已启用";
            }
        }

        public bool SameAs(Adapter other)
        {
            return Id == other.Id && Name == other.Name && Description == other.Description &&
                Admin == other.Admin && Operational == other.Operational && Ethernet == other.Ethernet &&
                Virtual == other.Virtual && Wifi == other.Wifi && Mac == other.Mac &&
                IPv4 == other.IPv4 && Speed == other.Speed;
        }
    }

    internal interface IAdapters
    {
        List<Adapter> Read();
        void SetEnabled(Adapter target, bool enabled);
    }

    internal sealed class WindowsAdapters : IAdapters
    {
        const string Scope = @"root\StandardCimv2";
        const string Query = "SELECT * FROM MSFT_NetAdapter WHERE Hidden = FALSE";

        static Dictionary<Guid, string> Addresses()
        {
            var result = new Dictionary<Guid, string>();
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    Guid id;
                    if (!Guid.TryParse(nic.Id, out id)) continue;
                    try
                    {
                        result[id] = String.Join(", ", nic.GetIPProperties().UnicastAddresses
                            .Where(ip => ip.Address.AddressFamily == AddressFamily.InterNetwork)
                            .Select(ip => ip.Address.ToString()));
                    }
                    catch (NetworkInformationException) { } // Device removed during enumeration.
                }
            }
            catch (NetworkInformationException) { }
            return result;
        }

        static string FormatSpeed(ulong bps)
        {
            if (bps == 0 || bps == ulong.MaxValue) return "—";
            if (bps >= 1000000000) return (bps / 1e9).ToString("0.##") + " Gbps";
            if (bps >= 1000000) return (bps / 1e6).ToString("0.##") + " Mbps";
            return (bps / 1e3).ToString("0.##") + " Kbps";
        }

        public List<Adapter> Read()
        {
            var result = new List<Adapter>();
            var addresses = Addresses();
            using (var search = new ManagementObjectSearcher(Scope, Query))
            using (var items = search.Get())
            foreach (ManagementObject item in items)
            using (item)
            {
                Guid id;
                if (!Guid.TryParse(item["InterfaceGuid"] as string, out id)) continue;
                int type = Convert.ToInt32(item["InterfaceType"]);
                int medium = Convert.ToInt32(item["NdisMedium"] ?? -1);
                int physical = Convert.ToInt32(item["NdisPhysicalMedium"]);
                bool wifi = type == 71 || medium == 16 || physical == 1 || physical == 9;
                string ip;
                addresses.TryGetValue(id, out ip);
                var macs = item["NetworkAddresses"] as string[];
                var mac = (macs == null ? null : macs.FirstOrDefault()) ?? "";
                if (mac.Length == 12)
                    mac = String.Join("-", Enumerable.Range(0, 6).Select(i => mac.Substring(i * 2, 2)));
                var adapter = new Adapter
                {
                    Id = id, Name = (string)item["Name"], Description = (string)item["InterfaceDescription"],
                    Ethernet = !wifi && (type == 6 || medium == 0 || physical == 14),
                    Wifi = wifi, Virtual = Convert.ToBoolean(item["Virtual"]),
                    Admin = Convert.ToInt32(item["InterfaceAdminStatus"]),
                    Operational = Convert.ToInt32(item["InterfaceOperationalStatus"]),
                    Mac = String.IsNullOrEmpty(mac) ? "—" : mac
                };
                adapter.IPv4 = adapter.Connected && !String.IsNullOrEmpty(ip) ? ip : "—";
                adapter.Speed = adapter.Connected ? FormatSpeed(Convert.ToUInt64(item["TransmitLinkSpeed"])) : "—";
                result.Add(adapter);
            }
            return result.OrderBy(a => a.Virtual).ThenByDescending(a => a.Ethernet).ThenBy(a => a.Name).ToList();
        }

        public void SetEnabled(Adapter target, bool enabled)
        {
            // Resolve the device again by GUID. A name or list position can be reused.
            using (var search = new ManagementObjectSearcher(Scope, Query))
            using (var items = search.Get())
            foreach (ManagementObject item in items)
            using (item)
            {
                Guid id;
                if (!Guid.TryParse(item["InterfaceGuid"] as string, out id) || id != target.Id) continue;
                if ((string)item["Name"] != target.Name || Convert.ToInt32(item["InterfaceOperationalStatus"]) == 6)
                    throw new InvalidOperationException("接口信息已变化，请重新选择。");
                int admin = Convert.ToInt32(item["InterfaceAdminStatus"]);
                if (admin == (enabled ? 1 : 2)) return;
                if (admin != (enabled ? 2 : 1)) throw new InvalidOperationException("当前接口状态不允许操作。");
                using (var output = item.InvokeMethod(enabled ? "Enable" : "Disable", null, null))
                {
                    if (output == null || output["ReturnValue"] == null)
                        throw new InvalidOperationException("Windows 未返回操作结果，请刷新确认。");
                    uint code = Convert.ToUInt32(output["ReturnValue"]);
                    if (code != 0) throw new InvalidOperationException("Windows 返回错误代码 " + code + "。");
                }
                return;
            }
            throw new InvalidOperationException("找不到所选接口，请检查设备是否仍在连接。");
        }
    }
}
