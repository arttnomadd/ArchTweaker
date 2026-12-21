// ArchTweaker: Startup trace (/trace), auto-resume after a restart, and SeDebugPrivilege.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ArchTweaker
{
    // ---------------- startup timeline ----------------
    public static class StartupTrace
    {
        static Stopwatch sw; static List<string> lines; static bool exitAfter; static int ui;
        public static bool On { get { return sw != null; } }

        // 3.53: what a slow PC feels after the window is there: waits of the UI thread, page switches, idle CPU, memory
        static bool pages; static long worstWait;
        [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

        // every 10 ms a message to the UI thread; the longest time until it runs is the longest freeze
        static void WatchUi(Control ui)
        {
            new Thread(delegate()
            {
                var ran = new AutoResetEvent(false);
                try
                {
                    while (sw != null && !ui.IsDisposed)
                    {
                        long t = Stopwatch.GetTimestamp();
                        ui.BeginInvoke((Action)(() => ran.Set()));
                        ran.WaitOne(5000);
                        worstWait = Math.Max(worstWait, (Stopwatch.GetTimestamp() - t) * 1000 / Stopwatch.Frequency);
                        Thread.Sleep(10);
                    }
                }
                catch (InvalidOperationException) { }   // the window closed
            }) { IsBackground = true, Name = "ArchTweaker trace" }.Start();
        }
        static void Pages(MainForm f)
        {
            foreach (int visit in new[] { 1, 2 })
                foreach (var name in f.PageNames)
                {
                    var t = Stopwatch.StartNew();
                    f.ShowPage(name);
                    RedrawWindow(f.Handle, IntPtr.Zero, IntPtr.Zero, 0x100 | 0x80);   // RDW_UPDATENOW | RDW_ALLCHILDREN: the page is on the screen
                    Add(string.Format(CultureInfo.InvariantCulture, "{0,7:0.0} ms  page {1}, visit {2}", t.Elapsed.TotalMilliseconds, name, visit));
                    Application.DoEvents(); Thread.Sleep(30); Application.DoEvents();
                }
        }

        public static void Begin(bool exit, bool withPages)
        {
            pages = withPages;
            sw = Stopwatch.StartNew(); lines = new List<string>(); exitAfter = exit; ui = Thread.CurrentThread.ManagedThreadId;
            double before = -1;
            try { before = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds; } catch { }
            Add("ArchTweaker " + Program.Version + " startup trace · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " · " + OSInfo.Name);
            Add("time is from Main(); process start → Main() took " + (before >= 0 ? before.ToString("0") + " ms (CLR start + JIT)" : "?"));
            Add("");
            Shell.TraceDone = (file, args, ms) =>
                Add(string.Format(CultureInfo.InvariantCulture, "{0,7} ms  {1} {2} {3}  ({4} ms)", sw == null ? 0 : sw.ElapsedMilliseconds, Thread.CurrentThread.ManagedThreadId == ui ? "UI" : "bg", Path.GetFileName(file), Cut(args, 60), ms));
        }
        public static void Mark(string what) { if (sw != null) Add(string.Format(CultureInfo.InvariantCulture, "{0,7} ms  ── {1}", sw.ElapsedMilliseconds, what)); }
        static void Add(string s) { var l = lines; if (l != null) lock (l) l.Add(s); }
        static string Cut(string s, int n) { s = s ?? ""; return s.Length > n ? s.Substring(0, n) + "…" : s; }

        // called once the window has painted: writes the file 15 s later (background state reads included)
        public static void FinishLater(MainForm form)
        {
            if (sw == null) return;
            Mark("first paint");
            WatchUi(form);
            var me = Process.GetCurrentProcess(); TimeSpan cpu = TimeSpan.Zero;
            var idle = new System.Windows.Forms.Timer { Interval = 10000 };
            idle.Tick += delegate { idle.Dispose(); me.Refresh(); cpu = me.TotalProcessorTime; };
            idle.Start();
            var t = new System.Windows.Forms.Timer { Interval = 15000 };
            t.Tick += delegate
            {
                t.Stop(); t.Dispose();
                Mark("+15 s");
                me.Refresh();
                Add(string.Format(CultureInfo.InvariantCulture, "{0,7} ms  longest wait of the UI thread after first paint", worstWait));
                Add(string.Format(CultureInfo.InvariantCulture, "{0,7:0.0} ms  CPU time used from +10 s to +15 s", (me.TotalProcessorTime - cpu).TotalMilliseconds));
                Add(string.Format(CultureInfo.InvariantCulture, "{0,7:0.0} MB  private memory", me.PrivateMemorySize64 / 1048576.0));
                if (pages) Pages(form);
                string file = Path.Combine(Paths.Root, "trace-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
                try { lock (lines) File.WriteAllLines(file, lines.ToArray()); Log.W("Startup trace: {0}", file); } catch (Exception ex) { Log.W("Startup trace: {0}", ex.Message); }
                Shell.TraceDone = null; sw = null;
                if (exitAfter) Application.Exit();
            };
            t.Start();
        }
    }

    // ---------------- open ArchTweaker after the next sign-in ----------------
    public static class AutoResume
    {
        const string Task = "ArchTweaker resume";
        static string TaskFile { get { return Path.Combine(Environment.SystemDirectory, "Tasks", Task); } }
        public static bool Armed { get { return File.Exists(TaskFile); } }

        // one-shot task: at the next sign-in of this user, run ArchTweaker elevated with /resume
        public static bool Arm()
        {
            string exe = Application.ExecutablePath;
            string user = Environment.UserDomainName + "\\" + Environment.UserName;
            Shell.Run("schtasks.exe", "/Create /TN \"" + Task + "\" /TR \"\\\"" + exe + "\\\" /resume\" /SC ONLOGON /RU \"" + user + "\" /IT /RL HIGHEST /F", true, 15000);
            bool ok = Armed;
            Log.W(ok ? "ArchTweaker will open by itself after the restart." : "Couldn't schedule ArchTweaker to open after the restart: open it yourself.");
            return ok;
        }
        public static void Disarm() { if (Armed) Shell.Run("schtasks.exe", "/Delete /TN \"" + Task + "\" /F", true, 15000); }
    }

    // ---------------- SeDebugPrivilege ----------------
    public static class Privilege
    {
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValue(string system, string name, out long luid);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll, ref TOKEN_PRIVILEGES state, int len, IntPtr prev, IntPtr retLen);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct TOKEN_PRIVILEGES { public int Count; public long Luid; public int Attributes; }
        const uint TOKEN_ADJUST_PRIVILEGES = 0x20, TOKEN_QUERY = 0x8; const int SE_PRIVILEGE_ENABLED = 2;

        // true when the privilege is now enabled for this process
        public static bool Enable(string name)
        {
            IntPtr tok = IntPtr.Zero;
            try
            {
                if (!OpenProcessToken(GetCurrentProcess(), TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out tok)) return false;
                long luid; if (!LookupPrivilegeValue(null, name, out luid)) return false;
                var tp = new TOKEN_PRIVILEGES { Count = 1, Luid = luid, Attributes = SE_PRIVILEGE_ENABLED };
                return AdjustTokenPrivileges(tok, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 0;
            }
            catch { return false; }
            finally { if (tok != IntPtr.Zero) CloseHandle(tok); }
        }
    }
}
