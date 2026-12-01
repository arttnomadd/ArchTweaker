// ArchTweaker: Share card (3.47): one picture of this PC's result to post (health score, latency, tweaks), no personal data.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ArchTweaker
{
    // What goes on the card. Only measured numbers and hardware names: never the user name, the PC name, a path or
    // a serial number (UiTests.ShareCard_HasNoPersonalData checks).
    public class ShareData
    {
        public int Score = -1, Applied, SpeedTotal, Proven;
        public LatencyRun First, Last;   // the oldest and the newest driver latency scan (null = none)
        public string Cpu = "", Gpu = "", Windows = "", Version = Program.Version;
    }

    public static class ShareCard
    {
        public const int W = 1200, H = 630;   // the size Reddit, Discord and X show without cropping

        // the texts on the card, in drawing order (also what the test reads). The last three are always:
        // tweaks, hardware, where it comes from.
        public static List<string> Lines(ShareData d)
        {
            var o = new List<string>();
            o.Add(L.T("Health score"));
            o.Add(d.Score < 0 ? "–" : d.Score.ToString(CultureInfo.InvariantCulture));
            if (d.Last != null)
            {
                bool two = d.First != null && d.First.When < d.Last.When;
                o.Add(L.T("Worst driver delay (DPC/ISR)"));
                o.Add(two ? L.F("{0} → {1} µs", d.First.WorstUs.ToString("0"), d.Last.WorstUs.ToString("0")) : L.F("{0} µs", d.Last.WorstUs.ToString("0")));
                o.Add(L.T("Spikes over 500 µs"));
                o.Add(two ? L.F("{0} → {1} per min", d.First.SpikesPerMin.ToString("0.#"), d.Last.SpikesPerMin.ToString("0.#")) : L.F("{0} per min", d.Last.SpikesPerMin.ToString("0.#")));
                o.Add(L.T("Driver time"));
                o.Add(two ? L.F("{0} → {1} ms/s", d.First.BusyMsPerSec.ToString("0.0"), d.Last.BusyMsPerSec.ToString("0.0")) : L.F("{0} ms/s", d.Last.BusyMsPerSec.ToString("0.0")));
                if (two) o.Add(L.F("First scan {0} · latest {1}", d.First.When.ToString("d", CultureInfo.CurrentCulture), d.Last.When.ToString("d", CultureInfo.CurrentCulture)));
            }
            else o.Add(L.T("No latency scan yet"));
            o.Add(L.F("{0} of {1} speed tweaks applied · {2} measured as helping on this PC", d.Applied, d.SpeedTotal, d.Proven));
            o.Add(string.Join(" · ", new[] { d.Cpu, d.Gpu, d.Windows }.Where(x => !string.IsNullOrEmpty(x)).ToArray()));
            o.Add("ArchTweaker " + d.Version + " · github.com/arttnomadd/ArchTweaker");
            return o;
        }

        // Fixed dark colours, so a card looks the same whatever theme the app uses; the accent is the app's.
        static readonly Color Bg = Color.FromArgb(18, 20, 24), Panel = Color.FromArgb(28, 31, 37), Ink = Color.FromArgb(240, 242, 245),
            Mut = Color.FromArgb(150, 156, 166), Good = Color.FromArgb(80, 200, 120), Off = Color.FromArgb(55, 60, 68);

        public static Bitmap Render(ShareData d)
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format24bppRgb);
            var lines = Lines(d);
            int tail = lines.Count - 3;   // index of the tweaks line
            using (var g = Graphics.FromImage(bmp))
            using (var fCap = new Font(Theme.BodyFace, 22f, GraphicsUnit.Pixel))
            using (var fBig = new Font(Theme.HeadFace, 150f, GraphicsUnit.Pixel))
            using (var fVal = new Font(Theme.HeadFace, 40f, GraphicsUnit.Pixel))
            using (var fSmall = new Font(Theme.BodyFace, 20f, GraphicsUnit.Pixel))
            using (var mut = new SolidBrush(Mut)) using (var ink = new SolidBrush(Ink))
            using (var scoreInk = new SolidBrush(d.Score >= 80 ? Good : Ink))
            using (var sf = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Bg);
                Color acc = Theme.Accent;
                using (var b = new SolidBrush(acc)) g.FillRectangle(b, 0, 0, W, 8);
                using (var p = Gfx.Round(new RectangleF(48, 56, 440, 460), 18f)) using (var b = new SolidBrush(Panel)) g.FillPath(b, p);

                // left: the health score with its 20-cell scale
                g.DrawString(lines[0], fCap, mut, new RectangleF(84, 92, 380, 30), sf);
                g.DrawString(lines[1], fBig, scoreInk, new PointF(74, 150), sf);
                float nw = g.MeasureString(lines[1], fBig, PointF.Empty, sf).Width;
                if (d.Score >= 0)
                {
                    g.DrawString("/100", fVal, mut, new PointF(84 + nw, 272), sf);
                    Gfx.Segments(g, new RectangleF(84, 390, 370, 10), 20, d.Score / 100.0, acc, Off);
                }

                // right: the latency numbers, label above value; the scan dates under them
                float y = 70; int i = 2;
                if (d.Last == null) g.DrawString(lines[2], fVal, mut, new RectangleF(540, 200, 620, 54), sf);
                else
                {
                    for (; i + 1 < tail && y < 400; i += 2, y += 120)
                    {
                        g.DrawString(lines[i], fCap, mut, new RectangleF(540, y, 620, 30), sf);
                        g.DrawString(lines[i + 1], fVal, ink, new RectangleF(540, y + 30, 620, 54), sf);
                    }
                    if (i < tail) g.DrawString(lines[i], fSmall, mut, new RectangleF(540, 440, 620, 28), sf);
                }

                // bottom: tweaks, hardware; top right: where it comes from
                g.DrawString(lines[tail], fSmall, ink, new RectangleF(48, 548, W - 96, 28), sf);
                g.DrawString(lines[tail + 1], fSmall, mut, new RectangleF(48, 580, W - 96, 28), sf);
                float fw = g.MeasureString(lines[tail + 2], fSmall, PointF.Empty, sf).Width;
                g.DrawString(lines[tail + 2], fSmall, mut, new PointF(W - 48 - fw, 24), sf);
            }
            return bmp;
        }

        // Reads the numbers (off the UI thread: the score samples the DPC load for a second). restartPending as Home
        // reads it, so the card shows the same score as the Home page.
        public static ShareData Gather(bool restartPending)
        {
            var h = Health.Read(restartPending);
            var runs = LatencyRuns.All();
            var d = new ShareData { Score = h.Score, Applied = h.SpeedApplied, SpeedTotal = h.SpeedTotal, First = runs.FirstOrDefault(), Last = runs.LastOrDefault() };
            d.Proven = Catalog.All.Count(t => ProofStore.KindOf(t.Id) == ProofKind.Proven);
            try { d.Cpu = (HwProbe.Cpu.Name ?? "").Trim(); } catch { }
            try { d.Gpu = (HwProbe.GpuName() ?? "").Trim(); } catch { }
            try { d.Windows = OSInfo.Name; } catch { }
            return d;
        }

        // Saves the card to Pictures, copies it to the clipboard and shows the file
        public static void Create()
        {
            ShareData d = null;
            bool restart = MainForm.Instance != null && MainForm.Instance.RestartPending;
            AppShell.Current.LoadData("Making the share card…", delegate { d = Gather(restart); }, delegate
            {
                if (d == null) return;
                try
                {
                    string dir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                    if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    string file = Path.Combine(dir, "ArchTweaker result " + DateTime.Now.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture) + ".png");
                    using (var bmp = Render(d))
                    {
                        bmp.Save(file, ImageFormat.Png);
                        try { Clipboard.SetImage(bmp); } catch (Exception ex) { Log.W("Share card: clipboard: {0}", ex.Message); }
                    }
                    HomeFlow.Mark(HomeFlow.ShareValue);
                    Log.Say("Share card saved: {0}. It is also on the clipboard, so you can paste it into a post.", file);
                    Shell.OpenVisible("explorer.exe", "/select,\"" + file + "\"");
                    if (MainForm.Instance != null) MainForm.Instance.RefreshHomeTiles();
                }
                catch (Exception ex) { Dlg.Error("Couldn't save the share card", ex.Message); }
            });
        }
    }
}
