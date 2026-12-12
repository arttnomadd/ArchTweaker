// ArchTweaker 3.51: theme presets: one click sets the scheme, accent, progress colour and (for a custom scheme) the background.
using System;
using System.Drawing;

namespace ArchTweaker
{
    // Bg is null for a built-in scheme; for Theme.CustomScheme it is the background that SchemeMaker builds the palette from.
    public class ThemePreset
    {
        public string Name; public int Scheme, Accent, Progress; public string Bg;
        public ThemePreset(string name, int scheme, int accent, int progress, string bg) { Name = name; Scheme = scheme; Accent = accent; Progress = progress; Bg = bg; }
    }

    public static partial class Theme
    {
        // Indexes: SchemeNames (0 Carbon dark, 1 Carbon light, 2 OLED black, 3 Custom), AccentNames (0 Red, 1 Blue, 2 Teal,
        // 3 Graphite, 4 Pink, 5 Neon cyan), ProgressNames (0 Green, 1 Accent, 2 Pink, 3 Blue, 4 Purple).
        // Custom backgrounds go through SchemeMaker and AccentMaker, so text keeps its contrast on them.
        public static readonly ThemePreset[] Presets =
        {
            new ThemePreset("Teal",           CustomScheme, 0, 1, "#008080"),   // the new-install look (3.44); red shows blue in Lite, see EffectiveAccent
            new ThemePreset("Carbon classic", 0, 0, 1, null),
            new ThemePreset("OLED neon",      2, 5, 1, null),
            new ThemePreset("Graphite",       0, 3, 0, null),
            new ThemePreset("Midnight blue",  CustomScheme, 1, 3, "#0F172A"),
            new ThemePreset("Royal amethyst", CustomScheme, 4, 4, "#1E1530"),
            new ThemePreset("Arctic light",   1, 1, 3, null),
            new ThemePreset("Rose light",     1, 4, 2, null),
        };

        // the preset that matches the current choices, or -1
        public static int CurrentPreset()
        {
            for (int i = 0; i < Presets.Length; i++)
            {
                var p = Presets[i];
                if (p.Scheme != Scheme || p.Accent != AccentIndex || p.Progress != ProgressIndex) continue;
                if (p.Bg != null && !string.Equals(p.Bg, AccentMaker.Hex(SchemeCustom), StringComparison.OrdinalIgnoreCase)) continue;
                return i;
            }
            return -1;
        }

        // the colours of a preset without switching to it (swatches and the Appearance preview)
        public static Look PresetLook(int i)
        {
            var p = Presets[i];
            if (p.Bg == null) return Preview(p.Scheme, p.Accent, p.Progress);
            Color keep = SchemeCustom;
            try { SchemeCustom = C(p.Bg); return Preview(p.Scheme, p.Accent, p.Progress); }
            finally { SchemeCustom = keep; }
        }

        // Sets the preset's choices and the colours. The caller saves and rebuilds the window.
        // A preset with a custom background replaces the custom background colour picked before.
        public static void ApplyPreset(int i)
        {
            if (i < 0 || i >= Presets.Length) return;
            var p = Presets[i];
            AccentIndex = p.Accent; ProgressIndex = p.Progress;
            if (p.Bg != null) SchemeCustom = C(p.Bg);
            FollowWindows = false;   // choosing a look by hand stops following Windows (as the Dark / Light switch does)
            SetScheme(p.Scheme);
            if (Dark) LastDarkPreset = i; else LastLightPreset = i;
        }

        // 3.51: Ctrl+Shift+L goes between the last dark and the last light preset (defaults: Carbon classic, Arctic light)
        public const int DefaultDarkPreset = 0, DefaultLightPreset = 6;
        public static int LastDarkPreset = DefaultDarkPreset, LastLightPreset = DefaultLightPreset;
        public static bool PresetIsDark(int i)
        {
            var p = Presets[i];
            return p.Bg != null ? SchemeMaker.IsDark(C(p.Bg)) : IsDarkScheme(p.Scheme);
        }
        // a saved value that is not a preset of the right kind falls back to the default
        static int SavedPreset(object v, bool dark)
        {
            int i;
            if (v != null && int.TryParse(v.ToString(), out i) && i >= 0 && i < Presets.Length && PresetIsDark(i) == dark) return i;
            return dark ? DefaultDarkPreset : DefaultLightPreset;
        }
        static void LoadPresetMemory()
        {
            LastDarkPreset = SavedPreset(Reg.Get(Hive.HKCU, @"Software\ArchTweaker", "DarkPreset"), true);
            LastLightPreset = SavedPreset(Reg.Get(Hive.HKCU, @"Software\ArchTweaker", "LightPreset"), false);
        }

        // The header switch with presets: a preset look goes to the last preset of the other kind. Returns false
        // when the colours are your own mix (no preset matches); then the caller switches only the scheme.
        public static bool SwitchPreset()
        {
            if (CurrentPreset() < 0) return false;
            ApplyPreset(Dark ? LastLightPreset : LastDarkPreset);
            return true;
        }
    }
}
