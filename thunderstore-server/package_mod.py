"""Build the server-only Thunderstore ZIP; no client or game assemblies."""
from pathlib import Path
import json
import re
import struct
import zlib
import zipfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent
REPO = ROOT.parent
manifest = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))
version = ET.parse(REPO / "src/FarmChunkServer.csproj").findtext(".//Version")
assert version == manifest["version_number"]
assert re.fullmatch(r"[A-Za-z0-9_]{1,128}", manifest["name"])
assert re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version)
assert 0 < len(manifest["description"]) <= 250
assert manifest["dependencies"] == ["denikson-BepInExPack_Valheim-5.4.2360"]
dll = REPO / "src/bin/Release/net462/FarmChunkServer.dll"
assert dll.is_file() and dll.stat().st_size > 0

def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

# Original procedural icon: a wooden farm sign with a glowing sector grid.
# No bundled game art or external assets.
def icon():
    rows = bytearray()
    for y in range(256):
        rows.append(0)
        for x in range(256):
            rgb = (18, 30, 25)
            if 24 <= x <= 231 and 24 <= y <= 231:
                rgb = (33, 56, 42)
                if min(x-24, 231-x, y-24, 231-y) < 5:
                    rgb = (128, 191, 131)
                elif abs(x-128) <= 2 or abs(y-128) <= 2:
                    rgb = (69, 111, 78)
            if 115 <= x <= 140 and 105 <= y <= 209:
                rgb = (121, 76, 43)
                if x < 120 or x > 136:
                    rgb = (75, 47, 28)
            if 54 <= x <= 201 and 58 <= y <= 145:
                rgb = (169, 116, 64)
                if min(x-54, 201-x, y-58, 145-y) < 5:
                    rgb = (91, 56, 32)
                elif y in (85, 114):
                    rgb = (125, 80, 41)
                # Centered plus: an active sector symbol.
                if (120 <= x <= 135 and 77 <= y <= 128) or (102 <= x <= 153 and 95 <= y <= 110):
                    rgb = (247, 215, 121)
            rows.extend(rgb)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 256, 256, 8, 2, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + chunk(b"IEND", b""))

dist = ROOT / "dist"
dist.mkdir(exist_ok=True)
target = dist / f"FarmChunkServer-{version}-Thunderstore.zip"
with zipfile.ZipFile(target, "w", compression=zipfile.ZIP_DEFLATED) as z:
    for name in ("manifest.json", "README.md", "CHANGELOG.md"):
        z.write(ROOT / name, name)
    for name in ("LICENSE", "THIRD-PARTY-NOTICES.md"):
        z.write(REPO / name, name)
    z.writestr("icon.png", icon())
    z.write(dll, "plugins/FarmChunkServer.dll")
with zipfile.ZipFile(target) as z:
    assert z.testzip() is None
    assert set(z.namelist()) == {"manifest.json", "README.md", "CHANGELOG.md", "LICENSE", "THIRD-PARTY-NOTICES.md", "icon.png", "plugins/FarmChunkServer.dll"}
    assert json.loads(z.read("manifest.json")) == manifest
    assert struct.unpack(">II", z.read("icon.png")[16:24]) == (256, 256)
    assert z.read("plugins/FarmChunkServer.dll") == dll.read_bytes()
    for name in ("README.md", "CHANGELOG.md", "LICENSE", "THIRD-PARTY-NOTICES.md"):
        z.read(name).decode("utf-8")
print(f"Verified server-only Thunderstore package: {target}")

