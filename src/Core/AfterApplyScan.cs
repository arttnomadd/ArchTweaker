// ArchTweaker: Quick scan after apply.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ArchTweaker
{
    // ================= LATENCY SCAN AFTER APPLY =================
    // Off by default. Records driver activity for 30 s before and after each apply and saves both runs, so Home, the
    // Latency page and the apply history show what the apply did.
    public static class AfterApplyScan
    {
        public const int Secs = 30;
        const string Key = @"Software\ArchTweaker";
        public static bool Enabled
        {
            get { object o = Reg.Get(Hive.HKCU, Key, "LatencyAfterApply"); return o is int && (int)o == 1; }
            set { try { using (var b = Reg.Base(Hive.HKCU)) using (var k = b.CreateSubKey(Key)) k.SetValue("LatencyAfterApply", value ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord); } catch { } }
        }
        // the sentence for the toast and the log; prev = the run before this one, or null
        public static string Summary(LatencyRun now, LatencyRun prev)
        {
            string s = L.F("Latency after apply: worst DPC/ISR {0} µs", now.WorstUs.ToString("0"));
            if (prev != null && prev.WorstUs > 0)
            {
                double d = CompareCards.Delta(prev.WorstUs, now.WorstUs);
                s += Math.Abs(d) < 10 ? " (" + L.T("about the same as before") + ")" : " (" + (d < 0 ? "▼ " : "▲ ") + Math.Abs(d).ToString("0") + " % " + L.T("since the scan before") + ")";
            }
            return s;
        }
        // 3.46: a real before/after. With the option on, a 30 s scan runs right before the apply (Before) and another right
        // after it. A change that needs a restart gets its second scan when ArchTweaker opens after the restart. The result
        // compares three numbers; when one tweak alone was applied it is also kept as that tweak's measurement
        // (one run each side, so never marked significant).
        public static LatencyRun Before;
        // 3.47: Fix my PC measures this one apply even when the option is off
        public static bool Once;
        public static bool Active { get { return Enabled || Once; } }
        // 3.47: undo by itself (instead of offering Undo) when the scan after the apply is clearly worse. Off by default.
        public static bool AutoUndo
        {
            get { object o = Reg.Get(Hive.HKCU, Key, "UndoWhenWorse"); return o is int && (int)o == 1; }
            set { try { using (var b = Reg.Base(Hive.HKCU)) using (var k = b.CreateSubKey(Key)) k.SetValue("UndoWhenWorse", value ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord); } catch { } }
        }
        public static void MeasureBefore()
        {
            Before = null;
            if (!Active) return;
            Log.Say("Measuring latency before the change ({0} seconds)…", Secs);
            string err; var res = DriverTrace.Run(Secs, out err);
            if (res == null) { Log.Say("Latency scan before apply did not run: {0}", err ?? "the kernel trace is in use"); return; }
            Before = LatencyRuns.From(res, Secs); LatencyRuns.Save(Before);
        }

        // the before/after sentence: worst delay, spikes per minute and driver time per second
        public static string Compare(LatencyRun was, LatencyRun now)
        {
            return L.F("Latency before → after: worst DPC/ISR {0} → {1} µs · spikes over 500 µs {2} → {3} per min · driver time {4} → {5} ms/s",
                was.WorstUs.ToString("0"), now.WorstUs.ToString("0"), was.SpikesPerMin.ToString("0.#"), now.SpikesPerMin.ToString("0.#"),
                was.BusyMsPerSec.ToString("0.0"), now.BusyMsPerSec.ToString("0.0"));
        }

        // 3.47: clearly worse = a rise that is large in percent and in absolute size, so one noisy 30 s run alone does not
        // count: worst DPC/ISR +30 % and +100 µs, or spikes +50 % and +3 per min, or driver time +30 % and +1 ms/s.
        public static bool Worse(LatencyRun was, LatencyRun now)
        {
            if (was == null || now == null) return false;
            Func<double, double, double, double, bool> up = (a, b, pct, abs) => b - a >= abs && (a <= 0 || (b - a) / a * 100 >= pct);
            return up(was.WorstUs, now.WorstUs, 30, 100) || up(was.SpikesPerMin, now.SpikesPerMin, 50, 3) || up(was.BusyMsPerSec, now.BusyMsPerSec, 30, 1);
        }
        // 3.47: clearly better (same rule the other way): Fix my PC says so in its result
        public static bool Better(LatencyRun was, LatencyRun now) { return Worse(now, was); }

        public static void Run(MainForm m) { Run(m, null); }
        public static void Run(MainForm m, List<Tweak> changed)
        {
            var before = Before; Before = null;
            bool fix = Once; Once = false;
            List<DriverStat> res = null; string err = null;
            m.Busy(L.F("Latency scan after apply ({0} seconds)…", Secs), delegate { res = DriverTrace.Run(Secs, out err); }, delegate
            {
                if (res == null) { Log.Say("Latency scan after apply did not run: {0}", err ?? "the kernel trace is in use"); return; }
                var prev = LatencyRuns.All().LastOrDefault();
                var run = LatencyRuns.From(res, Secs);
                LatencyRuns.Save(run);
                History.NoteLast(run.WorstUs.ToString("0", CultureInfo.InvariantCulture));
                if (fix) FixMyPc.ShowResult(m, before, run, changed);   // 3.47: one result dialog, with Undo when worse
                else if (before != null)
                {
                    string cmp = Compare(before, run);
                    if (Worse(before, run) && changed != null && changed.Count > 0)
                    {   // 3.47: the apply made latency clearly worse: undo it (if the person chose so) or offer Undo
                        if (AutoUndo) Log.Say("{0}", cmp);
                        // busy with other work: offer the button instead
                        if (!AutoUndo || !m.UndoApply(changed, L.T("Latency got clearly worse, so ArchTweaker undid the apply.")))
                            m.Offer(cmp + "\n" + L.T("Latency got clearly worse. Undo this apply?"), L.T("Undo"), () => m.UndoApply(changed, null));
                    }
                    else m.Notify(cmp, Toast.Kind.Ok);
                }
                else m.Notify(Summary(run, prev), Toast.Kind.Ok);
                if (before != null && changed != null && changed.Count == 1 && before.BusyMsPerSec > 0)
                    ProofStore.Record(changed[0], "Driver time", "ms/s", -CompareCards.Delta(before.BusyMsPerSec, run.BusyMsPerSec), 1, false, "Before/after check");
                m.RefreshHomeTiles();
            });
        }

        // ---- the second scan after a restart: remembered as "<time of the before scan>|<tweak id>,<tweak id>..."
        const string PendingValue = "AfterCheckPending";
        public static void ArmAfterRestart(LatencyRun before, IEnumerable<Tweak> changed)
        {
            if (before == null) return;
            string v = before.When.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "|" + string.Join(",", changed.Select(t => t.Id).ToArray()) + (Once ? "|fix" : "");
            try { using (var b = Reg.Base(Hive.HKCU)) using (var k = b.CreateSubKey(Key)) k.SetValue(PendingValue, v); } catch { }
            Log.Say("The second latency scan runs after the restart: ArchTweaker offers it when it opens.");
        }
        // when ArchTweaker opens after the restart: offer the second scan once (a toast with a Measure button)
        public static void OfferPending(MainForm m)
        {
            var v = Reg.Get(Hive.HKCU, Key, PendingValue) as string;
            if (string.IsNullOrEmpty(v)) return;
            var p = v.Split(new[] { '|' }, 3);
            DateTime when;
            if (!DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)) { Clear(); return; }
            DateTime boot = DateTime.Now - TimeSpan.FromMilliseconds((uint)Environment.TickCount);
            if (boot < when) return;   // no restart yet: keep waiting
            Clear();
            var before = LatencyRuns.All().LastOrDefault(r => Math.Abs((r.When - when).TotalSeconds) < 1);
            if (before == null) return;
            var ids = new HashSet<string>(p.Length > 1 ? p[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries) : new string[0]);
            var changed = Catalog.All.Where(t => ids.Contains(t.Id)).ToList();
            bool fix = p.Length > 2 && p[2] == "fix";
            m.Offer(L.T("Your last apply is live now. Measure its effect on latency (30 s)?"), L.T("Measure"), () => { Before = before; Once = fix; Run(m, changed); return true; });
        }
        static void Clear() { try { using (var b = Reg.Base(Hive.HKCU)) using (var k = b.CreateSubKey(Key)) k.DeleteValue(PendingValue, false); } catch { } }
    }
}
