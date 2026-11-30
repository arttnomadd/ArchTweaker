// ArchTweaker: Fix my PC (3.46): measure, apply the safe picks, measure again, show the difference.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ArchTweaker
{
    // The first win in about three minutes. MainForm.RunFixMyPc picks the tweaks and applies them through the normal
    // review (with a restore point); AfterApplyScan measures 30 s on each side and calls ShowResult. A change that needs
    // a restart gets its second scan when ArchTweaker opens after the restart, and the same result then.
    public static class FixMyPc
    {
        // the three before → after numbers, one per line (the toast sentence split at its separators)
        public static string Lines(LatencyRun was, LatencyRun now)
        {
            return string.Join("\n", AfterApplyScan.Compare(was, now).Split(new[] { " · " }, StringSplitOptions.RemoveEmptyEntries).Select(x => "•  " + x.Trim()).ToArray());
        }

        public static void ShowResult(MainForm m, LatencyRun before, LatencyRun now, List<Tweak> changed)
        {
            int n = changed == null ? 0 : changed.Count;
            HomeFlow.Mark(HomeFlow.FixValue);   // 3.47: step 1 of the Home path (AfterApplyScan repaints Home after this)
            string head = L.F("{0} safe tweak(s) applied.", n);
            if (before == null)
            {
                Log.Say("{0}", AfterApplyScan.Summary(now, null));
                Dlg.Info(L.T("Fix my PC: done"), head + "\n\n" + L.T("The scan before the apply did not run, so there is nothing to compare.") + "\n\n" + AfterApplyScan.Summary(now, null));
                return;
            }
            string lines = Lines(before, now);
            Log.Say("Fix my PC: {0}", AfterApplyScan.Compare(before, now));
            if (AfterApplyScan.Worse(before, now) && n > 0)
            {
                if (Dlg.Confirm(L.T("Fix my PC: latency got worse"), head + "\n\n" + lines + "\n\n" + L.T("Latency got clearly worse after these tweaks. One 30-second scan can be noisy, but the undo is exact."), L.T("Undo the apply"), L.T("Keep the tweaks")))
                    m.UndoApply(changed, null);
                return;
            }
            string verdict = AfterApplyScan.Better(before, now)
                ? L.T("Latency is clearly better.")
                : L.T("No clear change in driver latency. The tweaks also cut background work that this scan does not measure. To see frame times, run a Benchmark with a game.");
            Dlg.Info(L.T("Fix my PC: done"), head + "\n\n" + lines + "\n\n" + verdict);
        }
    }
}
