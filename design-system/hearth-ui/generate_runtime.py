"""Generate the native, Unity-independent token projection from Hearth values."""
import argparse
import json
import hashlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent
v = json.loads((ROOT / "runtime-values.json").read_text(encoding="utf-8"))
origin = json.loads((ROOT / "origin.json").read_text(encoding="utf-8"))
canonical = json.dumps(v, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
assert hashlib.sha256(canonical).hexdigest() == origin["runtime_values_canonical_sha256"], "Value snapshot differs from the original Hearth 1.0.12 delivery"
def lines(keys, f):
    return "\n".join(f(k) for k in keys)
p = lines(v["color"]["day"], lambda k: f'            case "{k}": return night ? "{v["color"]["night"][k]}" : "{v["color"]["day"][k]}";')
d = lines(v["density"]["regular"], lambda k: f'            case "{k}": return compact ? {v["density"]["compact"][k]} : {v["density"]["regular"][k]};')
s = lines(v["size"], lambda k: f'            case "{k}": return {v["size"][k]};')
f = lines(v["typography"]["size"], lambda k: f'            case "{k}": return {v["typography"]["size"][k]};')
template = '''// Generated from runtime-values.json, extracted from Hearth UI 1.0.12 tokens.json.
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
@@COLORS@@
            case "hud-ink": return "@@HUDINK@@";
            case "hud-halo": return "@@HUDHALO@@";
            default: throw new ArgumentException("Unknown Hearth color: " + key);
            }
        }
        public static int Measure(Density density, string key)
        {
            bool compact = density == Density.Compact;
            switch (key)
            {
@@DENSITY@@
            default: throw new ArgumentException("Unknown Hearth density token: " + key);
            }
        }
        public static int Size(string key)
        {
            switch (key)
            {
@@SIZES@@
            default: throw new ArgumentException("Unknown Hearth size: " + key);
            }
        }
        public static int FontSize(string key)
        {
            switch (key)
            {
@@FONTS@@
            default: throw new ArgumentException("Unknown Hearth type size: " + key);
            }
        }
        public const float PanelAlphaFloorDay = 0.94f;
        public const float PanelAlphaFloorNight = 0.50f;
        public static float PanelAlpha(Theme theme, int configured)
        {
            if (configured <= 0) return theme == Theme.Night ? @@NIGHTALPHA@@f : @@DAYALPHA@@f;
            return Math.Min(1f, Math.Max(theme == Theme.Night ? PanelAlphaFloorNight : PanelAlphaFloorDay, configured / 100f));
        }
        public const string DisplayFont = "@@DISPLAY@@";
        public const string TextFont = "@@TEXT@@";
        public const string DataFont = "@@DATA@@";
        public const string VanillaBlendFont = "@@BLEND@@";
    }
}
'''
replacements = {
    "@@COLORS@@": p, "@@DENSITY@@": d, "@@SIZES@@": s, "@@FONTS@@": f,
    "@@HUDINK@@": v["color"]["hud"]["hud-ink"], "@@HUDHALO@@": v["color"]["hud"]["hud-halo"],
    "@@NIGHTALPHA@@": v["color"]["alpha"]["panel-alpha-night"], "@@DAYALPHA@@": v["color"]["alpha"]["panel-alpha-day"],
}
for role, placeholder in [("display","DISPLAY"),("text","TEXT"),("data","DATA"),("vanilla-blend","BLEND")]:
    replacements["@@"+placeholder+"@@"] = v["typography"]["family"][role].split(",")[0].strip("' ")
for key, value in replacements.items():
    template = template.replace(key, value)
parser = argparse.ArgumentParser()
parser.add_argument("--check", action="store_true")
args = parser.parse_args()
target = ROOT / "HearthTokens.cs"
if args.check:
    assert target.read_text(encoding="utf-8") == template, "HearthTokens.cs differs from runtime-values.json"
    print("Hearth runtime projection matches.")
else:
    target.write_text(template, encoding="utf-8")
