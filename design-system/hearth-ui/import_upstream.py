"""Import the exact designer delivery alongside the client, not into the game runtime.

Usage from any directory:
  python3 design-system/hearth-ui/import_upstream.py /path/to/hearth-ui-1.0.12.tar.gz
Then review and commit design-system/hearth-ui/upstream/1.0.12 with git.
"""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import shutil
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parent
ORIGIN = json.loads((ROOT / "origin.json").read_text(encoding="utf-8"))

def digest(path):
    result = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            result.update(chunk)
    return result.hexdigest()

def extract_values(node):
    if isinstance(node, dict):
        if "value" in node and "src" in node:
            return node["value"]
        return {k: extract_values(v) for k, v in node.items() if k != "$meta"}
    return node

def verify(directory):
    assert digest(directory / "tokens.json") == ORIGIN["tokens_json_sha256"], "Unexpected tokens.json"
    assert digest(directory / "tokens.cs") == ORIGIN["tokens_cs_sha256"], "Unexpected tokens.cs"
    source = json.loads((directory / "tokens.json").read_text(encoding="utf-8"))
    projected = json.loads((ROOT / "runtime-values.json").read_text(encoding="utf-8"))
    assert source["$meta"]["version"] == ORIGIN["version"]
    assert extract_values(source) == projected, "Native runtime token snapshot differs from designer source"
    for name in ("DESIGN-SYSTEM.md","README.md","LICENSES.md","tokens.css","config","demo","shots","docs","licences","refs","tools"):
        assert (directory / name).exists(), "Missing upstream deliverable: " + name

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("archive", nargs="?", type=Path)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    target = ROOT / "upstream" / ORIGIN["version"]
    if args.check:
        verify(target)
        print("Original Hearth delivery and runtime values match.")
        return
    if args.archive is None:
        parser.error("Provide the original tar.gz, or use --check")
    assert digest(args.archive) == ORIGIN["archive_sha256"], "Archive SHA256 does not match designer delivery"
    if target.exists():
        verify(target)
        print("Original delivery already present:", target)
        return
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target.parent) as tmp:
        stage = Path(tmp) / "source"
        stage.mkdir()
        with tarfile.open(args.archive, "r:gz") as archive:
            for member in archive:
                relative = PurePosixPath(member.name)
                if relative.is_absolute() or ".." in relative.parts or not (member.isdir() or member.isfile()):
                    raise ValueError("Unsafe member: " + member.name)
                dest = stage.joinpath(*relative.parts)
                if member.isdir():
                    dest.mkdir(parents=True, exist_ok=True)
                else:
                    dest.parent.mkdir(parents=True, exist_ok=True)
                    with archive.extractfile(member) as src, dest.open("wb") as out:
                        shutil.copyfileobj(src, out)
        verify(stage)
        stage.rename(target)
    origin_path = ROOT / "origin.json"
    recorded = json.loads(origin_path.read_text(encoding="utf-8"))
    recorded["full_archive_status"] = "imported"
    origin_path.write_text(json.dumps(recorded, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print("Imported exact design source:", target)
    print("Review git status; commit the imported source directory and origin.json.")

if __name__ == "__main__":
    main()
