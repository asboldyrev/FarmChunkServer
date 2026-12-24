"""Create a publication-ready Thunderstore/r2modman package from the compiled client DLL."""
from pathlib import Path
import json
import struct
import zlib
import zipfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent
REPO = ROOT.parent
manifest = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))
palette = {"surface-1":"171611","surface-2":"25211B","line-strong":"88704A","line-control":"5A4934","accent":"E5BC78"}
def rgb(key):
    return tuple(bytes.fromhex(palette[key]))
version = ET.parse(ROOT / "FarmChunkClient.csproj").findtext(".//Version")
assert version == manifest["version_number"], "Manifest and assembly versions differ"
dll = ROOT / "bin" / "Release" / "net462" / "FarmChunkClient.dll"
assert dll.is_file(), "Build the client first"

# Original, procedurally drawn package icon. PNG 256 x 256, no external assets.
def png_chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

def icon():
    rows = bytearray()
    for y in range(256):
        rows.append(0)
        for x in range(256):
            color = rgb("surface-1")
            if 30 <= x <= 225 and 30 <= y <= 225:
                color = rgb("surface-2")
                if min(x - 30, 225 - x, y - 30, 225 - y) < 4:
                    color = rgb("line-strong")
                elif abs(x - 128) < 2 or abs(y - 128) < 2:
                    color = rgb("line-control")
            # Direction arrow inside the sector.
            px, py = x - 155, y - 104
            if -23 <= py <= 25 and abs(px) <= (py + 23) * 0.52 and (py < 9 or abs(px) > (py - 9) * 0.75):
                color = rgb("accent")
            rows.extend(color)
    return (b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", struct.pack(">IIBBBBB", 256, 256, 8, 2, 0, 0, 0))
            + png_chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + png_chunk(b"IEND", b""))

dist = ROOT / "dist"
dist.mkdir(exist_ok=True)
target = dist / f"asboldyrev-FarmChunkClient-{version}.zip"
with zipfile.ZipFile(target, "w", compression=zipfile.ZIP_DEFLATED) as z:
    z.write(ROOT / "manifest.json", "manifest.json")
    z.write(ROOT / "README.md", "README.md")
    z.write(ROOT / "CHANGELOG.md", "CHANGELOG.md")
    z.write(REPO / "LICENSE", "LICENSE")
    z.write(REPO / "THIRD-PARTY-NOTICES.md", "THIRD-PARTY-NOTICES.md")
    z.writestr("icon.png", icon())
    z.write(dll, "plugins/FarmChunkClient.dll")
with zipfile.ZipFile(target) as z:
    assert z.testzip() is None
    expected = {"manifest.json", "README.md", "CHANGELOG.md", "LICENSE", "THIRD-PARTY-NOTICES.md", "icon.png", "plugins/FarmChunkClient.dll"}
    assert set(z.namelist()) == expected
    assert json.loads(z.read("manifest.json"))["version_number"] == version
    assert struct.unpack(">II", z.read("icon.png")[16:24]) == (256, 256)
print(f"Verified package: {target}")
