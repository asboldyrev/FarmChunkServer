"""Convert designer-provided OFL WOFF2 subsets into native Unity Font assets.

Build-time only. Requires Python fonttools[brotli] and a Unity Editor matching
the game's runtime version (see Player.log). No fonts are fetched at runtime.
"""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parent
REPO = ROOT.parent.parent
VERSION = "1.0.12"
SOURCE = ROOT / "upstream" / VERSION
OUT = REPO / "client" / "native-fonts"

# Explicitly rename the derivative families to respect OFL Reserved Font Names.
FACES = [
    ("forum",400,"Hearth Display","Regular",True),
    ("spectral",400,"Hearth Text","Regular",True),
    ("spectral",700,"Hearth Text","Bold",True),
    ("pt-sans",400,"Hearth Data","Regular",True),
    ("pt-sans",700,"Hearth Data","Bold",True),
    ("averia-serif-libre",400,"Hearth Blend","Regular",False),
    ("averia-serif-libre",700,"Hearth Blend","Bold",False),
]

def rename(font, family, style):
    name = font["name"]
    ps = family.replace(" ", "") + "-" + style
    new_names = {1: family, 2: style, 3: ps+";HearthUI"+VERSION, 4: family+" "+style,
                 6: ps, 16: family, 17: style, 18: family+" "+style, 20: ps,
                 21: family, 22: style, 25: family.replace(" ", "")}
    for record in list(name.names):
        if record.nameID in new_names:
            name.setName(new_names[record.nameID], record.nameID,
                         record.platformID, record.platEncID, record.langID)
    for name_id, value in new_names.items():
        name.setName(value, name_id, 3, 1, 0x409)
    # Keep upstream copyright and OFL notice fields (0, 13, 14) unchanged.

def fonts_into(destination):
    from fontTools.ttLib import TTFont
    from fontTools.merge import Merger
    destination.mkdir(parents=True, exist_ok=True)
    for prefix, weight, family, style, cyrillic in FACES:
        subset = sorted((SOURCE / "demo" / "fonts").glob(f"{prefix}-{weight}-*.woff2"))
        if not subset:
            raise RuntimeError(f"No original subsets: {prefix} {weight}")
        with tempfile.TemporaryDirectory() as work:
            ttf = []
            for item in subset:
                font = TTFont(item)
                font.flavor = None
                path = Path(work) / (item.stem+".ttf")
                font.save(path)
                font.close()
                ttf.append(str(path))
            font = Merger().merge(ttf) if len(ttf)>1 else TTFont(ttf[0])
            rename(font, family, style)
            cmap = font.getBestCmap()
            expected = "AZaz09äöüÄÖÜß" + ("АЯаяЁё" if cyrillic else "")
            missing = [c for c in expected if ord(c) not in cmap]
            if missing:
                raise RuntimeError(f"{family} {style} lacks {missing}")
            name = family.replace(" ", "")+"-"+style+".ttf"
            font.save(destination / name)
            font.close()
            print(f"{name}: {len(cmap)} mapped characters")

EDITOR = r"""
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class HearthFontBuild
{
    public static void Build()
    {
        try
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string key) {
                int i = Array.IndexOf(args, key);
                if (i < 0 || i + 1 >= args.Length) throw new Exception("Missing " + key);
                return args[i+1];
            }
            var output = Arg("-hearthOut");
            var targetName = Arg("-hearthTarget");
            BuildTarget target = targetName=="linux"?BuildTarget.StandaloneLinux64:
                                 targetName=="windows"?BuildTarget.StandaloneWindows64:
                                 BuildTarget.StandaloneOSX;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var assets = Directory.GetFiles("Assets/HearthFonts", "*.ttf").OrderBy(p=>p)
                .Select(p=>p.Replace('\\','/')).ToArray();
            if (assets.Length != 7 || assets.Any(p=>AssetDatabase.LoadAssetAtPath<Font>(p)==null))
                throw new Exception("Expected seven imported native Font assets.");
            Directory.CreateDirectory(output);
            var build = new AssetBundleBuild {
                assetBundleName = "hearth-fonts-"+targetName,
                assetNames = assets
            };
            var result = BuildPipeline.BuildAssetBundles(output,new[]{build},
                BuildAssetBundleOptions.ChunkBasedCompression, target);
            if (result==null) throw new Exception("Native font bundle build failed.");
            Debug.Log("Hearth native font bundle built for "+targetName);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
"""

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--unity", type=Path, help="Unity Editor executable matching Valheim")
    parser.add_argument("--target", choices=["linux","windows","macos"], default="linux")
    parser.add_argument("--check-glyphs", action="store_true", help="convert in temporary storage and validate coverage only")
    args = parser.parse_args()
    subprocess.run(["python3", str(ROOT / "import_upstream.py"), "--check"], check=True)
    if not args.check_glyphs and not args.unity:
        parser.error("--unity is required for a native bundle")
    with tempfile.TemporaryDirectory() as tmp:
        project = Path(tmp) / "HearthFonts"
        (project / "Assets" / "Editor").mkdir(parents=True)
        fonts_into(project / "Assets" / "HearthFonts")
        if args.check_glyphs:
            return
        (project / "Assets" / "Editor" / "HearthFontBuild.cs").write_text(EDITOR, encoding="utf-8")
        (project / "Packages").mkdir()
        (project / "Packages" / "manifest.json").write_text(json.dumps({"dependencies": {}}), encoding="utf-8")
        (project / "ProjectSettings").mkdir()
        result = Path(tmp) / "bundle"
        result.mkdir()
        subprocess.run([str(args.unity.resolve()), "-batchmode", "-nographics", "-projectPath",
                        str(project), "-executeMethod", "HearthFontBuild.Build",
                        "-hearthOut", str(result), "-hearthTarget", args.target, "-logFile", "-"], check=True)
        bundle = result / ("hearth-fonts-"+args.target)
        if not bundle.is_file() or bundle.stat().st_size==0:
            raise RuntimeError("Missing Unity-built native bundle")
        OUT.mkdir(exist_ok=True)
        shutil.copy2(bundle, OUT / bundle.name)
        licences = OUT / "licences"
        licences.mkdir(exist_ok=True)
        for file in sorted((SOURCE / "licences").glob("*OFL.txt")):
            shutil.copy2(file, licences / file.name)
        (licences / "HEARTH-FONT-NOTICE.md").write_text(
            "Native fonts derived from Hearth UI 1.0.12's vendored OFL subsets. "
            "Original copyright and license fields are retained; subset glyphs were "
            "merged, converted to TrueType and renamed to Hearth Display, Hearth Text, "
            "Hearth Data and Hearth Blend to avoid reserved font names. "
            "See the four included SIL OFL 1.1 texts.\n", encoding="utf-8")
        print("Native runtime bundle:", OUT / bundle.name)

if __name__ == "__main__":
    main()
