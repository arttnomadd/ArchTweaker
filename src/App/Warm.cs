// Warm-up at start: loads fonts, the theme, the icon and the code of the first window on other threads (3.53).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;

namespace ArchTweaker
{
    // Most of the start is not work, it is Windows compiling code: about 500 of 800 ms on a PC that has no native images
    // for .NET. That part runs on several threads here, while the UI thread loads WinForms. Nothing here changes what the
    // window shows: each step only loads or compiles what the UI thread needs a moment later. When a step fails, the UI
    // thread does that work itself.
    public static class Warm
    {
        static Thread theme, icon;
        static Icon appIcon;

        public static void Begin()
        {
            if (Environment.ProcessorCount < 4) return;   // no free cores: more threads only compete with the window
            theme = Run("theme", delegate { var c = Theme.Bg; var f = Theme.F; f.GetHeight(); });
            icon = Run("icon", delegate { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); });
            Run("language", delegate { L.T("Home"); });
            Run("controls", Controls);
            Run("window", delegate { Compile(typeof(MainForm), true); });
            Run("home", delegate { Compile(typeof(HomePage), false); Compile(typeof(TweakPage), false); });
            Run("parts", delegate
            {
                foreach (var t in new[] { typeof(NavItem), typeof(NavHeader), typeof(SearchField), typeof(FilterChips), typeof(InfoBar), typeof(Toast), typeof(StatTiles),
                    typeof(TickBox), typeof(SideFooter), typeof(ModeSwitch), typeof(Chrome), typeof(Gfx), typeof(Skin) }) Compile(t, false);
            });
        }

        // On the UI thread, before the main window: load WinForms, then wait until the theme is complete. The window must
        // not start the theme's static constructor while the warm-up thread is in it.
        public static void BeforeWindow()
        {
            if (theme == null) return;
            using (new Control()) { }
            theme.Join();
        }

        // The program's icon. Asking Windows for it takes about 45 ms the first time.
        public static Icon AppIcon()
        {
            if (icon != null) icon.Join();
            return appIcon != null ? (Icon)appIcon.Clone() : Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }

        static Thread Run(string name, Action work)
        {
            var t = new Thread(delegate() { try { work(); } catch (Exception ex) { Log.W("Warm-up {0}: {1}", name, ex.Message); } }) { IsBackground = true, Name = "ArchTweaker warm-up: " + name };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            return t;
        }

        // the standard controls of the first window: measured once here, never shown, no window handle
        static void Controls()
        {
            WindowsFormsSynchronizationContext.AutoInstall = false;   // for this thread only
            using (var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.TopDown })
            {
                f.Controls.Add(new Label { Text = "x", AutoSize = true }); f.Controls.Add(new TextBox()); f.Controls.Add(new LinkLabel { Text = "x" });
                f.Controls.Add(new ComboBox()); f.Controls.Add(new Button { Text = "x", AutoSize = true });
                f.PerformLayout();
                var size = f.PreferredSize;
                TextRenderer.MeasureText("x", f.Font);
            }
        }

        static void Compile(Type t, bool constructorsOnly)
        {
            const BindingFlags own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var l = new List<MethodBase>(t.GetConstructors(own));
            if (!constructorsOnly) l.AddRange(t.GetMethods(own));
            foreach (var m in l)
            {
                if (m.IsAbstract || m.ContainsGenericParameters || m.GetMethodBody() == null || m is ConstructorInfo && m.IsStatic) continue;
                RuntimeHelpers.PrepareMethod(m.MethodHandle);
            }
        }
    }
}
