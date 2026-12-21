// Live system probes (boot store, WMI network/memory state, DISM reserved storage) and the whole-PC scan.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Text;
using System.Threading;

namespace ArchTweaker
{
    public static class Probe
    {
        static Dictionary<string, string> bcd, ps;
        // 3.50: one lock per probe. With one shared lock, a bcdedit check (45 ms) waited behind the PowerShell probe (2.5 s).
        static readonly object syncBcd = new object(), syncPs = new object();

        public static void Invalidate() { lock (syncBcd) bcd = null; lock (syncPs) ps = null; lock (syncReserved) reservedRead = false; StateCache.Clear(); }

        // ---- boot configuration: element names are never translated, so this works on any Windows language
        static readonly string[] No = { "no", "нет", "nein", "non", "nee", "não", "nie", "否", "いいえ", "아니요", "off" };
        static Dictionary<string, string> Bcd()
        {
            lock (syncBcd)
            {
                if (bcd != null) return bcd;
                // 3.53: the boot store is a registry hive; reading it takes about 5 ms, bcdedit about 40 ms
                bcd = BcdStore.Read() ?? BcdEdit();
                return bcd;
            }
        }
        internal static Dictionary<string, string> BcdEdit()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in Shell.Run("bcdedit.exe", "/enum {current}", true).Replace("\r", "").Split('\n'))
            {
                var line = raw.Trim();
                int i = line.IndexOf(' ');
                if (i <= 0) continue;
                string k = line.Substring(0, i), v = line.Substring(i).Trim();
                if (k.All(c => char.IsLetterOrDigit(c)) && !d.ContainsKey(k)) d[k] = v;
            }
            return d;
        }
        public static bool BcdHas(string element) { return Bcd().ContainsKey(element); }
        public static string BcdValue(string element) { string v; return Bcd().TryGetValue(element, out v) ? v : null; }
        public static bool BcdYes(string element)
        {
            string v = BcdValue(element);
            return v != null && !No.Contains(v.Trim().ToLowerInvariant());
        }
        public static string BcdRaw() { return Shell.Run("bcdedit.exe", "/enum {current}", true).Trim(); }

        // ---- PowerShell probe: enum values are always English
        const string Script =
            "$o=[ordered]@{};" +
            "try{$t=Get-NetTCPSetting -SettingName Internet -EA Stop;$o.AutoTuning=$t.AutoTuningLevelLocal;$o.Heuristics=$t.ScalingHeuristics;$o.Congestion=$t.CongestionProvider;$o.InitialRto=$t.InitialRto}catch{};" +
            "try{$g=Get-NetOffloadGlobalSetting -EA Stop;$o.RSS=$g.ReceiveSideScaling;$o.RSC=$g.ReceiveSegmentCoalescing}catch{};" +
            "try{$o.Teredo=(Get-NetTeredoConfiguration -EA Stop).Type}catch{};" +
            "try{$m=Get-MMAgent -EA Stop;$o.MemCompression=$m.MemoryCompression;$o.PageCombining=$m.PageCombining;$o.Prefetcher=$m.ApplicationPreLaunch}catch{};" +
            "try{$o.DNS=((Get-DnsClientServerAddress -AddressFamily IPv4 -EA Stop|?{$_.ServerAddresses}|%{$_.ServerAddresses}|Select -Unique) -join ',')}catch{};" +
            "try{$o.NicPower=((Get-NetAdapter -Physical -EA Stop|Get-NetAdapterPowerManagement -EA SilentlyContinue|%{$_.AllowComputerToTurnOffDevice}) -join ',')}catch{};" +
            "try{$o.LLDP=((Get-NetAdapterBinding -ComponentID ms_lldp -EA Stop|%{$_.Enabled}) -join ',')}catch{};" +
            "try{$o.QoS=((Get-NetAdapterBinding -ComponentID ms_pacer -EA Stop|%{$_.Enabled}) -join ',')}catch{};" +
            "try{$o.Implat=((Get-NetAdapterBinding -ComponentID ms_implat -EA Stop|%{$_.Enabled}) -join ',')}catch{};" +
            "try{$o.IPv6=((Get-NetAdapterBinding -ComponentID ms_tcpip6 -EA Stop|%{$_.Enabled}) -join ',')}catch{};" +
            "try{$c=Get-CimInstance Win32_ComputerSystem -EA Stop;$o.HypervisorPresent=$c.HypervisorPresent}catch{};" +
            "try{$v=Get-CimInstance -Namespace root\\Microsoft\\Windows\\DeviceGuard -ClassName Win32_DeviceGuard -EA Stop;$o.VbsRunning=$v.VirtualizationBasedSecurityStatus;$o.HvciRunning=($v.SecurityServicesRunning -contains 2)}catch{};" +
            "$o.GetEnumerator()|%{\"$($_.Key)=$($_.Value)\"}";

        // 3.51: the keys the tweak checks read. If a native read leaves one out, PowerShell fills it in.
        internal static readonly string[] Needed = { "AutoTuning", "Heuristics", "RSS", "RSC", "Teredo", "MemCompression", "DNS", "NicPower", "LLDP", "QoS", "Implat", "IPv6" };

        static Dictionary<string, string> Ps()
        {
            lock (syncPs)
            {
                if (ps != null) return ps;
                // 3.51: the same values from WMI and the DISM API in this process (about 0.3 s). Starting PowerShell
                // and its CIM session cost about 2.5 s; it runs now only for a value the native reads can't get.
                var d = NativeProbe.Read();
                var missing = Needed.Where(k => !d.ContainsKey(k)).ToList();
                if (missing.Count > 0)
                {
                    Log.W("Probe: PowerShell for {0}", string.Join(", ", missing));
                    foreach (var kv in PsRead()) if (!d.ContainsKey(kv.Key)) d[kv.Key] = kv.Value;
                }
                ps = d;
                return d;
            }
        }
        internal static Dictionary<string, string> PsRead()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in Shell.PS(Script).Replace("\r", "").Split('\n'))
            {
                int i = raw.IndexOf('=');
                if (i > 0) d[raw.Substring(0, i).Trim()] = raw.Substring(i + 1).Trim();
            }
            return d;
        }
        public static string Get(string key)
        {
            if (key.Equals("ReservedStorage", StringComparison.OrdinalIgnoreCase)) return Reserved();
            string v; return Ps().TryGetValue(key, out v) ? v : null;
        }

        // 3.51: one PowerShell call (about 0.9 s) for the one row that needs it, when that row's state is read
        static string reserved; static bool reservedRead;
        static readonly object syncReserved = new object();
        static string Reserved()
        {
            lock (syncReserved)
            {
                if (reservedRead) return reserved;
                // 3.53: the DISM call that the cmdlet makes (about 0.1 s). PowerShell (1 to 2 s) runs only when this Windows
                // has no such call. "Access denied" is an answer: the cmdlet gets the same error and prints nothing.
                if (!DismReserved.TryRead(out reserved)) reserved = ReservedPs();
                reservedRead = true;
                return reserved;
            }
        }
        internal static string ReservedPs()
        {
            string v = Shell.PS("try{(Get-WindowsReservedStorageState -EA Stop).ReservedStorageState}catch{}").Trim();
            return v.Length == 0 ? null : v;
        }
        public static bool Is(string key, string value) { string v = Get(key); return v != null && v.Equals(value, StringComparison.OrdinalIgnoreCase); }
        public static bool AllAre(string key, string value)
        {
            string v = Get(key);
            if (string.IsNullOrEmpty(v)) return false;
            var parts = v.Split(',').Where(p => p.Length > 0 && !p.Equals("Unsupported", StringComparison.OrdinalIgnoreCase)).ToList();
            return parts.Count > 0 && parts.All(p => p.Equals(value, StringComparison.OrdinalIgnoreCase));
        }
        public static IEnumerable<KeyValuePair<string, string>> All()
        {
            var d = new Dictionary<string, string>(Ps(), StringComparer.OrdinalIgnoreCase);
            d["ReservedStorage"] = Reserved() ?? "";
            return d;
        }

        // 3.50: both at once (bcdedit no longer waits for PowerShell to finish)
        public static void Warm()
        {
            ThreadPool.QueueUserWorkItem(delegate { try { Bcd(); } catch (Exception ex) { Log.W("Probe bcdedit: {0}", ex.Message); } });
            try { Ps(); } catch (Exception ex) { Log.W("Probe PowerShell: {0}", ex.Message); }
        }
    }

    // 3.53: the boot entry of the running Windows, read from the boot store's registry hive (HKLM\BCD00000000).
    // Only the elements that the tweak checks use, with the names and values that bcdedit prints. null = not readable
    // (another layout, no access): Probe then asks bcdedit.
    static class BcdStore
    {
        [System.Runtime.InteropServices.DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int cls, byte[] buf, int size, out int len);
        const int SystemBootEnvironmentInformation = 90;

        static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "25000020", "nx" }, { "250000c2", "bootmenupolicy" }, { "250000f0", "hypervisorlaunchtype" },
            { "260000a2", "useplatformclock" }, { "260000a4", "useplatformtick" }, { "260000a5", "disabledynamictick" }, { "250000a6", "tscsyncpolicy" },
        };
        static readonly Dictionary<string, string[]> Values = new Dictionary<string, string[]>
        {
            { "nx", new[] { "OptIn", "OptOut", "AlwaysOff", "AlwaysOn" } },
            { "bootmenupolicy", new[] { "Legacy", "Standard" } },
            { "hypervisorlaunchtype", new[] { "Off", "Auto" } },
            { "tscsyncpolicy", new[] { "Default", "Legacy", "Enhanced" } },
        };
        internal static IEnumerable<string> Elements { get { return Names.Values; } }

        public static Dictionary<string, string> Read()
        {
            try
            {
                var id = new byte[64]; int len;
                if (NtQuerySystemInformation(SystemBootEnvironmentInformation, id, id.Length, out len) != 0 || len < 16) return null;
                var entry = new Guid(id.Take(16).ToArray());
                if (entry == Guid.Empty) return null;
                using (var b = Reg.Base(Hive.HKLM))
                using (var k = b.OpenSubKey(@"BCD00000000\Objects\" + entry.ToString("B") + @"\Elements"))
                    return k == null ? null : Read(k);
            }
            catch (Exception ex) { Log.W("Boot store: {0} (using bcdedit)", ex.Message); return null; }
        }
        internal static Dictionary<string, string> Read(Microsoft.Win32.RegistryKey elements)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var sub in elements.GetSubKeyNames())
            {
                string name; if (!Names.TryGetValue(sub, out name)) continue;
                using (var e = elements.OpenSubKey(sub))
                {
                    var v = e == null ? null : e.GetValue("Element") as byte[];
                    if (v == null || v.Length == 0) return null;   // unknown layout: let bcdedit answer
                    d[name] = Text(name, v);
                }
            }
            return d;
        }
        internal static string Text(string name, byte[] v)
        {
            string[] map;
            if (!Values.TryGetValue(name, out map)) return v[0] != 0 ? "Yes" : "No";
            ulong n = v.Length >= 8 ? BitConverter.ToUInt64(v, 0) : v[0];
            return n < (ulong)map.Length ? map[n] : n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    // 3.53: DismGetReservedStorageState, the call behind Get-WindowsReservedStorageState
    static class DismReserved
    {
        [System.Runtime.InteropServices.DllImport("dismapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int DismInitialize(int logLevel, string logFile, string scratch);
        [System.Runtime.InteropServices.DllImport("dismapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int DismOpenSession(string image, string windowsDir, string drive, out uint session);
        [System.Runtime.InteropServices.DllImport("dismapi.dll")] static extern int DismGetReservedStorageState(uint session, out uint state);
        [System.Runtime.InteropServices.DllImport("dismapi.dll")] static extern int DismCloseSession(uint session);
        [System.Runtime.InteropServices.DllImport("dismapi.dll")] static extern int DismShutdown();
        const int AccessDenied = unchecked((int)0x80070005);

        // false = no answer from the API: ask PowerShell. state null = the API answered that it can't tell.
        public static bool TryRead(out string state)
        {
            state = null;
            try
            {
                if (DismInitialize(2, null, null) != 0) return false;   // 2 = errors only
                try
                {
                    uint s; if (DismOpenSession("DISM_{53BFAE52-B167-4E2F-A258-0A37B57FF845}", null, null, out s) != 0) return false;
                    uint v; int hr = DismGetReservedStorageState(s, out v);
                    DismCloseSession(s);
                    if (hr == AccessDenied) return true;
                    if (hr != 0 || v > 1) return false;
                    state = v == 1 ? "Enabled" : "Disabled";
                    return true;
                }
                finally { DismShutdown(); }
            }
            catch (Exception ex) { Log.W("Reserved storage: {0} (using PowerShell)", ex.Message); return false; }
        }
    }

    // 3.51: the PowerShell probe's values, read in this process. The network cmdlets wrap these WMI classes
    // (root\StandardCimv2) and Get-MMAgent wraps PS_MMAgent.Get. Each part that fails leaves its keys out, and Probe
    // asks PowerShell for those.
    // Reserved storage has its own read (DismReserved), only when its row asks.
    static class NativeProbe
    {
        const string Std = @"root\StandardCimv2";

        public static Dictionary<string, string> Read()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Part("TCP", delegate
            {
                foreach (var o in Query(Std, "SELECT AutoTuningLevelLocal, ScalingHeuristics, CongestionProvider, InitialRto FROM MSFT_NetTCPSetting WHERE SettingName='Internet'", false))
                {
                    d["AutoTuning"] = Name("MSFT_NetTCPSetting", "AutoTuningLevelLocal", o["AutoTuningLevelLocal"]);
                    d["Heuristics"] = Name("MSFT_NetTCPSetting", "ScalingHeuristics", o["ScalingHeuristics"]);
                    d["Congestion"] = Name("MSFT_NetTCPSetting", "CongestionProvider", o["CongestionProvider"]);
                    d["InitialRto"] = Convert.ToString(o["InitialRto"]);
                }
            });
            Part("offload", delegate
            {
                foreach (var o in Query(Std, "SELECT ReceiveSideScaling, ReceiveSegmentCoalescing FROM MSFT_NetOffloadGlobalSetting", false))
                {
                    d["RSS"] = Name("MSFT_NetOffloadGlobalSetting", "ReceiveSideScaling", o["ReceiveSideScaling"]);
                    d["RSC"] = Name("MSFT_NetOffloadGlobalSetting", "ReceiveSegmentCoalescing", o["ReceiveSegmentCoalescing"]);
                }
            });
            Part("Teredo", delegate
            {
                foreach (var o in Query(Std, "SELECT Type FROM MSFT_NetTeredoConfiguration", false))
                    d["Teredo"] = Name("MSFT_NetTeredoConfiguration", "Type", o["Type"]);
            });
            Part("MMAgent", delegate
            {
                using (var c = new ManagementClass(new ManagementScope(@"root\Microsoft\Windows\PS_MMAgent"), new ManagementPath("PS_MMAgent"), null))
                {
                    var r = c.InvokeMethod("Get", null, null);
                    var m = r == null ? null : r["CmdletOutput"] as ManagementBaseObject;
                    if (m == null) return;
                    d["MemCompression"] = Bool(m["MemoryCompression"]);
                    d["PageCombining"] = Bool(m["PageCombining"]);
                    d["Prefetcher"] = Bool(m["ApplicationPreLaunch"]);
                }
            });
            Part("DNS", delegate
            {
                var list = new List<string>();
                foreach (var o in Query(Std, "SELECT ServerAddresses FROM MSFT_DNSClientServerAddress WHERE AddressFamily=2", false))
                {
                    var a = o["ServerAddresses"] as string[];
                    if (a != null) foreach (var x in a) if (!list.Contains(x)) list.Add(x);
                }
                d["DNS"] = string.Join(",", list);
            });
            Part("NIC power", delegate
            {
                // Get-NetAdapter -Physical: the provider's "Physical" option, passed the same way
                var names = new HashSet<string>(Query(Std, "SELECT Name FROM MSFT_NetAdapter", true).Select(o => Convert.ToString(o["Name"])), StringComparer.OrdinalIgnoreCase);
                var list = new List<string>();
                foreach (var o in Query(Std, "SELECT Name, AllowComputerToTurnOffDevice FROM MSFT_NetAdapterPowerManagementSettingData", false))
                    if (names.Contains(Convert.ToString(o["Name"])))
                        list.Add(Name("MSFT_NetAdapterPowerManagementSettingData", "AllowComputerToTurnOffDevice", o["AllowComputerToTurnOffDevice"]));
                d["NicPower"] = string.Join(",", list);
            });
            Part("bindings", delegate
            {
                var all = Query(Std, "SELECT ComponentID, Enabled FROM MSFT_NetAdapterBindingSettingData", false);
                foreach (var kv in new[] { new[] { "ms_lldp", "LLDP" }, new[] { "ms_pacer", "QoS" }, new[] { "ms_implat", "Implat" }, new[] { "ms_tcpip6", "IPv6" } })
                    d[kv[1]] = string.Join(",", all.Where(o => string.Equals(Convert.ToString(o["ComponentID"]), kv[0], StringComparison.OrdinalIgnoreCase)).Select(o => Bool(o["Enabled"])));
            });
            Part("hypervisor", delegate
            {
                foreach (var o in Query(@"root\cimv2", "SELECT HypervisorPresent FROM Win32_ComputerSystem", false))
                    d["HypervisorPresent"] = Bool(o["HypervisorPresent"]);
            });
            Part("VBS", delegate
            {
                foreach (var o in Query(@"root\Microsoft\Windows\DeviceGuard", "SELECT VirtualizationBasedSecurityStatus, SecurityServicesRunning FROM Win32_DeviceGuard", false))
                {
                    d["VbsRunning"] = Convert.ToString(o["VirtualizationBasedSecurityStatus"]);
                    var run = o["SecurityServicesRunning"] as uint[];
                    d["HvciRunning"] = run != null && run.Contains(2u) ? "True" : "False";
                }
            });
            return d;
        }

        static void Part(string what, Action a)
        {
            try { a(); }
            catch (Exception ex) { Log.W("Probe {0}: {1}", what, ex.Message); }
        }

        static List<ManagementBaseObject> Query(string ns, string wql, bool physical)
        {
            var opt = new EnumerationOptions { ReturnImmediately = false, Rewindable = false };
            if (physical) { opt.Context = new ManagementNamedValueCollection(); opt.Context.Add("Physical", true); }
            using (var s = new ManagementObjectSearcher(new ManagementScope(ns), new ObjectQuery(wql), opt))
            using (var r = s.Get())
                return r.Cast<ManagementBaseObject>().ToList();
        }

        static string Bool(object v) { return v is bool ? ((bool)v ? "True" : "False") : Convert.ToString(v); }

        // An enum value as PowerShell prints it: the class's own value names (ValueMap → Values), spaces removed,
        // first letter upper case ("disabled" → "Disabled", "Highly Restricted" → "HighlyRestricted")
        static readonly Dictionary<string, Dictionary<string, string>> names = new Dictionary<string, Dictionary<string, string>>();
        static string Name(string cls, string prop, object v)
        {
            if (v == null) return "";
            Dictionary<string, string> m;
            string key = cls + "." + prop;
            if (!names.TryGetValue(key, out m))
            {
                m = new Dictionary<string, string>();
                using (var c = new ManagementClass(new ManagementScope(Std), new ManagementPath(cls), new ObjectGetOptions { UseAmendedQualifiers = true }))
                {
                    var p = c.Properties[prop];
                    var map = p.Qualifiers["ValueMap"].Value as string[];
                    var val = p.Qualifiers["Values"].Value as string[];
                    if (map != null && val != null) for (int i = 0; i < map.Length && i < val.Length; i++) m[map[i]] = val[i];
                }
                names[key] = m;
            }
            string s;
            return m.TryGetValue(Convert.ToString(v), out s) ? EnumText(s) : Convert.ToString(v);
        }
        internal static string EnumText(string s)
        {
            s = (s ?? "").Replace(" ", "");
            return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        }
    }

    public static partial class Catalog
    {
        static void Probe_(string id, Func<bool> f, string how)
        {
            var t = all.FirstOrDefault(x => x.Id == id);
            if (t == null) return;
            t.Detect = f; t.DetectHow = how;
        }

        // Live detection for tweaks that are applied by commands, so the scan shows the PC's REAL state
        // even when something other than ArchTweaker changed it.
        static void How_(string id, string how) { var t = all.FirstOrDefault(x => x.Id == id); if (t != null) t.DetectHow = how; }

        static void AttachProbes()
        {
            How_("hibernate", "registry: Control\\Power\\HibernateEnabled");
            How_("nagle", "registry: TcpAckFrequency/TCPNoDelay on every active interface");
            How_("netbios", "registry: NetBT interfaces NetbiosOptions");
            How_("svchostsplit", "registry: SvcHostSplitThresholdInKB vs installed RAM");
            How_("pp_plan", "powercfg /getactivescheme");
            How_("il_timerres", "service ArchTimerRes + registry GlobalTimerResolutionRequests");
            How_("sys_pauseupdates", "registry: WindowsUpdate\\UX\\Settings PauseUpdatesExpiryTime");
            Probe_("cmd_dynamictick", () => Probe.BcdYes("disabledynamictick"), "bcdedit /enum {current} → disabledynamictick");
            Probe_("cmd_bootmenu", () => (Probe.BcdValue("bootmenupolicy") ?? "").Trim().Equals("Legacy", StringComparison.OrdinalIgnoreCase), "bcdedit /enum {current} → bootmenupolicy");
            Probe_("cmd_hypervisor", () => (Probe.BcdValue("hypervisorlaunchtype") ?? "").Trim().Equals("Off", StringComparison.OrdinalIgnoreCase), "bcdedit /enum {current} → hypervisorlaunchtype");
            Probe_("cmd_trim", () => Reg.Norm(Reg.Get(Hive.HKLM, @"SYSTEM\CurrentControlSet\Control\FileSystem", "DisableDeleteNotification")) != "1", "registry: FileSystem\\DisableDeleteNotification (same as fsutil behavior query disabledeletenotify)");
            Probe_("cmd_autotuning", () => Probe.Is("AutoTuning", "Normal"), "WMI: MSFT_NetTCPSetting Internet → AutoTuningLevelLocal (same as Get-NetTCPSetting)");
            Probe_("cmd_rsc", () => Probe.Is("RSC", "Disabled"), "WMI: MSFT_NetOffloadGlobalSetting → ReceiveSegmentCoalescing (same as Get-NetOffloadGlobalSetting)");   // 3.5
            Probe_("cmd_timerclean", () => !Probe.BcdHas("useplatformclock") && !Probe.BcdHas("useplatformtick") && !Probe.BcdHas("tscsyncpolicy"), "bcdedit /enum {current} → useplatformclock, useplatformtick and tscsyncpolicy absent");
            Probe_("cmd_rss", () => Probe.Is("RSS", "Enabled"), "WMI: MSFT_NetOffloadGlobalSetting → ReceiveSideScaling (same as Get-NetOffloadGlobalSetting)");
            Probe_("cmd_heuristics", () => Probe.Is("Heuristics", "Disabled"), "WMI: MSFT_NetTCPSetting Internet → ScalingHeuristics (same as Get-NetTCPSetting)");
            Probe_("cmd_teredo", () => Probe.Is("Teredo", "Disabled"), "WMI: MSFT_NetTeredoConfiguration → Type (same as Get-NetTeredoConfiguration)");
            Probe_("cmd_fastopen", () => NetshGlobal.FastOpen() ?? State.Get("cmd_fastopen"), "netsh int tcp show global → Fast Open (remembered state if the output isn't English)");   // 3.6.2
            Probe_("cmd_dupplans", () => PowerPlans.Duplicates().Count == 0, "powercfg /list → no two plans with the same name (built-in and active plans excepted)");
            Probe_("memcompress", () => Probe.Is("MemCompression", "False"), "WMI: PS_MMAgent → MemoryCompression (same as Get-MMAgent)");
            Probe_("reservedstorage", () => Probe.Is("ReservedStorage", "Disabled"), "DISM: DismGetReservedStorageState (same as Get-WindowsReservedStorageState)");
            Probe_("dnscloudflare", () => (Probe.Get("DNS") ?? "").Split(',').Contains("1.1.1.1"), "WMI: MSFT_DNSClientServerAddress → DNS servers (same as Get-DnsClientServerAddress)");
            Probe_("dnsadguard", () => (Probe.Get("DNS") ?? "").Split(',').Contains("94.140.14.14"), "WMI: MSFT_DNSClientServerAddress → DNS servers (same as Get-DnsClientServerAddress)");   // 3.39
            Probe_("nicpower", () => Probe.AllAre("NicPower", "Disabled"), "WMI: MSFT_NetAdapterPowerManagementSettingData of the physical adapters → AllowComputerToTurnOffDevice (same as Get-NetAdapterPowerManagement)");
            Probe_("net_bindings", () => Probe.AllAre("LLDP", "False") && Probe.AllAre("Implat", "False"), "WMI: MSFT_NetAdapterBindingSettingData ms_lldp / ms_implat (same as Get-NetAdapterBinding)");
            Probe_("net_pacer", () => Probe.AllAre("QoS", "False"), "WMI: MSFT_NetAdapterBindingSettingData ms_pacer (same as Get-NetAdapterBinding)");   // 3.30
            Probe_("net_ipv6off", () => Probe.AllAre("IPv6", "False"), "WMI: MSFT_NetAdapterBindingSettingData ms_tcpip6 (same as Get-NetAdapterBinding)");
        }
    }

    // ---- whole-PC scan
    public class ScanRow
    {
        public Tweak T; public string Status, Source;
    }

    public static class Scanner
    {
        public static List<ScanRow> Run(Action<int, int> progress)
        {
            Probe.Invalidate(); PowerCache.Invalidate();
            Probe.Warm();
            var rows = new List<ScanRow>();
            int i = 0, n = Catalog.All.Count;
            foreach (var t in Catalog.All)
            {
                var r = new ScanRow { T = t, Source = t.DetectSource };
                try
                {
                    if (!t.Applicable) r.Status = "N/A";
                    else r.Status = t.IsApplied() ? "ON" : "OFF";
                }
                catch (Exception ex) { r.Status = "ERROR"; r.Source += " (" + ex.Message + ")"; }
                rows.Add(r);
                if (progress != null) progress(++i, n);
            }
            return rows;
        }

        public static string RawState()
        {
            var sb = new StringBuilder();
            Action<string> H = h => sb.Append("\r\n==================== ").Append(h).Append(" ====================\r\n");
            sb.Append("ArchTweaker " + Program.Version + " system state report — " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\r\n" + OSInfo.Name + "\r\n");

            H("BOOT CONFIGURATION (bcdedit /enum {current})");
            sb.Append(Probe.BcdRaw()).Append("\r\n");

            H("NETWORK / MEMORY / STORAGE (PowerShell)");
            foreach (var kv in Probe.All()) sb.Append(kv.Key.PadRight(20)).Append(kv.Value).Append("\r\n");
            sb.Append(Shell.Run("netsh.exe", "int tcp show global", true).Trim()).Append("\r\n");

            H("POWER PLAN");
            sb.Append(Shell.Run("powercfg.exe", "/getactivescheme", true).Trim()).Append("\r\n");
            foreach (var s in new[] { "PROCTHROTTLEMIN", "PROCTHROTTLEMAX", "PERFBOOSTMODE", "PERFEPP", "CPMINCORES", "IDLEDISABLE", "PERFINCPOL", "LATENCYHINTPERF", "SCHEDPOLICY" })
            {
                var v = PowerCache.Get("SUB_PROCESSOR", s);
                sb.Append(("  " + s).PadRight(22)).Append(v == null ? "(not present)" : "AC " + v[0] + " / DC " + v[1]).Append("\r\n");
            }
            var a = PowerCache.Get("SUB_PCIEXPRESS", "ASPM"); sb.Append("  ASPM".PadRight(22)).Append(a == null ? "(not present)" : "AC " + a[0] + " / DC " + a[1]).Append("\r\n");
            sb.Append(Shell.Run("powercfg.exe", "/a", true).Trim()).Append("\r\n");

            H("TIMER");
            sb.Append(TimerRes.Query()).Append("\r\n");
            sb.Append("GlobalTimerResolutionRequests = " + (Reg.Get(Hive.HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests") ?? "(not set)")).Append("\r\n");
            sb.Append("Timer service (" + TimerRes.SVC + "): " + (Svc.Exists(TimerRes.SVC) ? "installed" : "not installed")).Append("\r\n");

            H("KEY REGISTRY VALUES");
            Action<Hive, string, string> R = (h, p, n) => sb.Append(("  " + n).PadRight(36)).Append(Reg.Norm(Reg.Get(h, p, n)) ?? "(not set)").Append("   [" + h + "\\" + p + "]\r\n");
            R(Hive.HKLM, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation");
            R(Hive.HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness");
            R(Hive.HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex");
            R(Hive.HKLM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode");
            R(Hive.HKCU, @"Software\Microsoft\GameBar", "AutoGameModeEnabled");
            R(Hive.HKCU, @"System\GameConfigStore", "GameDVR_Enabled");
            R(Hive.HKLM, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff");
            R(Hive.HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverride");
            R(Hive.HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled");
            R(Hive.HKLM, @"SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB");
            R(Hive.HKCU, @"Control Panel\Mouse", "MouseSpeed");
            R(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");

            H("SERVICES");
            try
            {
                var sv = ServicesModule.Load();
                sb.Append(sv.Count + " services — " + sv.Count(s => s.Status == "Running") + " running, " + sv.Count(s => s.Start == 4) + " disabled\r\n");
                foreach (var s in sv.Where(s => s.Group != "")) sb.Append(("  " + s.Name).PadRight(44)).Append(Svc.StartName(s.Start, s.Delayed).PadRight(22)).Append(s.Status).Append("\r\n");
            }
            catch (Exception ex) { sb.Append(ex.Message + "\r\n"); }

            H("ARCHTWEAKER");
            sb.Append("Hosts block: " + (HostsModule.IsActive() ? "active" : "not active") + "\r\n");
            sb.Append("Undo journal entries: " + Journal.Count + "\r\n");
            return sb.ToString();
        }
    }
}
