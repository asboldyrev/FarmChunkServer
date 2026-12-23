// Generated from runtime-values.json, extracted from Hearth UI 1.0.12 tokens.json.
// Do not edit by hand. See generate_runtime.py and import_upstream.py.
using System;

namespace HearthUI
{
    public enum Theme { Day, Night }
    public enum Density { Regular, Compact }
    public static class HearthTokens
    {
        public const string Version = "1.0.12";
        public static string Color(Theme theme, string key)
        {
            bool night = theme == Theme.Night;
            switch (key)
            {
            case "accent": return night ? "#DEA035" : "#905C1D";
            case "accent-hover": return night ? "#CF8F20" : "#7B4F18";
            case "accent-ink": return night ? "#EEC277" : "#854C14";
            case "accent-pressed": return night ? "#BF831D" : "#6F4715";
            case "danger": return night ? "#F2968C" : "#86241D";
            case "focus-ring": return night ? "#7BC2F4" : "#1F66AD";
            case "info": return night ? "#92CAF2" : "#1F5175";
            case "ink-1": return night ? "#F4F1EB" : "#2E2519";
            case "ink-2": return night ? "#E0DBD1" : "#4E4232";
            case "ink-3": return night ? "#CAC5B9" : "#625647";
            case "ink-4": return night ? "#B6B0A4" : "#6B6052";
            case "line-control": return night ? "#67777E" : "#A28153";
            case "line-hairline": return night ? "#3A454A" : "#D0C6B3";
            case "line-strong": return night ? "#A68A59" : "#A67130";
            case "ok": return night ? "#90CD84" : "#32592C";
            case "on-accent": return night ? "#20170E" : "#FCF9F3";
            case "surface-1": return night ? "#151B1E" : "#E7E3DA";
            case "surface-2": return night ? "#1E2629" : "#F2EFE9";
            case "surface-3": return night ? "#273034" : "#F8F6F2";
            case "surface-active": return night ? "#493D27" : "#ECE0CB";
            case "surface-hover": return night ? "#3D3424" : "#F3E9D8";
            case "warn": return night ? "#F6A85A" : "#954109";
            case "hud-ink": return "#FAF8F5";
            case "hud-halo": return "#0C1418";
            default: throw new ArgumentException("Unknown Hearth color: " + key);
            }
        }
        public static int Measure(Density density, string key)
        {
            bool compact = density == Density.Compact;
            switch (key)
            {
            case "ctl-h": return compact ? 26 : 32;
            case "ctl-h-sm": return compact ? 22 : 26;
            case "gap": return compact ? 6 : 8;
            case "icon": return compact ? 14 : 16;
            case "pad-x": return compact ? 8 : 12;
            case "pad-y": return compact ? 4 : 8;
            case "row-gap": return compact ? 2 : 4;
            case "row-h": return compact ? 24 : 30;
            default: throw new ArgumentException("Unknown Hearth density token: " + key);
            }
        }
        public static int Size(string key)
        {
            switch (key)
            {
            case "bar-h": return 8;
            case "bar-h-thin": return 4;
            case "border-control": return 2;
            case "border-frame": return 3;
            case "border-hairline": return 1;
            case "content-max": return 720;
            case "icon": return 16;
            case "icon-lg": return 20;
            case "icon-sm": return 14;
            case "icon-xl": return 24;
            case "min-target": return 24;
            case "window-w": return 420;
            case "window-w-full": return 720;
            case "window-w-narrow": return 320;
            case "window-w-wide": return 560;
            default: throw new ArgumentException("Unknown Hearth size: " + key);
            }
        }
        public static int FontSize(string key)
        {
            switch (key)
            {
            case "body": return 15;
            case "caption": return 12;
            case "display": return 36;
            case "h1": return 30;
            case "h2": return 25;
            case "h3": return 21;
            case "h4": return 18;
            case "small": return 13;
            default: throw new ArgumentException("Unknown Hearth type size: " + key);
            }
        }
        public const float PanelAlphaFloorDay = 0.94f;
        public const float PanelAlphaFloorNight = 0.50f;
        public static float PanelAlpha(Theme theme, int configured)
        {
            if (configured <= 0) return theme == Theme.Night ? 0.92f : 0.94f;
            return Math.Min(1f, Math.Max(theme == Theme.Night ? PanelAlphaFloorNight : PanelAlphaFloorDay, configured / 100f));
        }
        public const string DisplayFont = "Forum";
        public const string TextFont = "Spectral";
        public const string DataFont = "PT Sans";
        public const string VanillaBlendFont = "Averia Serif Libre";
    }
}
