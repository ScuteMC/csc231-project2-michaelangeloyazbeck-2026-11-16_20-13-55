"""Turn a Vesper Unity Web player ZIP into a responsive itch.io upload."""
import argparse
import hashlib
import json
import shutil
from binascii import crc32
from pathlib import Path
from tempfile import NamedTemporaryFile
from zipfile import ZIP_DEFLATED, ZipFile


HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
PAINTING = PROJECT / "Assets/Resources/Visions/NightPost.png"
LICENSE = "StreamingAssets/Licenses/CrimsonText-OFL.txt"
PART_SIZE = 1024 * 1024


def player_files(archive):
    entries = [item for item in archive.infolist() if not item.is_dir()]
    roots = [item.filename.removesuffix("index.html") for item in entries
             if item.filename.split("/")[-1] == "index.html"]
    if len(roots) != 1:
        raise ValueError("Expected one Unity Web index.html")
    root = roots[0]
    files = {}
    for item in entries:
        if not item.filename.startswith(root):
            continue
        path = item.filename[len(root):]
        if not path.startswith(("Build/", "StreamingAssets/")):
            continue
        if (path in files or len(path) > 240 or "\\" in path or ":" in path or
                any(part in ("", ".", "..") for part in path.split("/"))):
            raise ValueError(f"Invalid or duplicate player path: {path}")
        files[path] = item
    if LICENSE not in files or not files[LICENSE].file_size:
        raise ValueError(f"Missing {LICENSE}")
    return files


def manifest(files):
    def find(ext):
        names = [name for name, info in files.items()
                 if name.startswith("Build/") and info.file_size > 0
                 and name.endswith(tuple(ext + suffix for suffix in ("", ".unityweb", ".gz", ".br")))]
        if len(names) != 1:
            raise ValueError(f"Expected one non-empty {ext} file, found {names}")
        return names[0]

    return {
        "loader": find(".loader.js"),
        "config": {
            "arguments": [],
            "dataUrl": find(".data"),
            "frameworkUrl": find(".framework.js"),
            "codeUrl": find(".wasm"),
            "streamingAssetsUrl": "StreamingAssets",
            "companyName": "Scurtle",
            "productName": "Vesper: Twilight Courier",
            "productVersion": "1.0",
        },
    }


def split_downloads(raw, files, player):
    """Make interrupted downloads cheap to resume without altering Unity's bytes."""
    parts = {}
    for key in ("dataUrl", "codeUrl"):
        name = player["config"][key]
        info = files[name]
        # Only split player files that Unity can decode without HTTP encoding headers.
        if info.file_size < PART_SIZE or name.endswith((".gz", ".br")):
            continue
        group = []
        with raw.open(info) as src:
            while data := src.read(PART_SIZE):
                digest = hashlib.sha256(data).hexdigest()
                group.append([f"Build/{key}-{len(group)}-{digest[:20]}.bin", len(data), digest])
        parts[name] = group
        player.setdefault("parts", {})[key] = group
        del player["config"][key]
    return parts


def package(source, output):
    if source.resolve() == output.resolve():
        raise ValueError("Keep the original Unity archive separate from the upload")
    with ZipFile(source) as raw:
        files = player_files(raw)
        player = manifest(files)
        parts = split_downloads(raw, files, player)
        config = json.dumps(player, ensure_ascii=True).replace("<", r"\u003c")
        html = (HERE / "index.html").read_text(encoding="utf-8")
        if html.count("__UNITY_FILES__") != 1:
            raise ValueError("Expected one player manifest slot in the launcher")
        page = html.replace("__UNITY_FILES__", config).encode("utf-8")
        with PAINTING.open("rb") as art:
            if art.read(8) != b"\x89PNG\r\n\x1a\n":
                raise ValueError("Fetch NightPost.png with Git LFS before packaging")

        sizes = [item.file_size for name, item in files.items() if name not in parts]
        sizes += [length for group in parts.values() for _, length, _ in group]
        sizes += [len(page), PAINTING.stat().st_size]
        if len(sizes) > 1000 or max(sizes) > 200_000_000 or sum(sizes) > 500_000_000:
            raise ValueError("Player exceeds the itch.io HTML5 file count or size limits")
        output.parent.mkdir(parents=True, exist_ok=True)
        with NamedTemporaryFile(dir=output.parent, suffix=".tmp", delete=False) as handle:
            temp = Path(handle.name)
        try:
            with ZipFile(temp, "w", compression=ZIP_DEFLATED, compresslevel=1) as upload:
                upload.writestr("index.html", page)
                upload.write(PAINTING, "NightPost.png")
                for name, item in files.items():
                    if name in parts:
                        with raw.open(item) as src:
                            for path, length, _ in parts[name]:
                                upload.writestr(path, src.read(length))
                        continue
                    with raw.open(item) as src, upload.open(name, "w") as dst:
                        shutil.copyfileobj(src, dst, length=1024 * 1024)
            with ZipFile(temp) as result:
                if result.testzip() or result.read("index.html") != page:
                    raise ValueError("Upload ZIP failed its integrity check")
                for name, item in files.items():
                    if name in parts:
                        checksum = 0
                        for path, _, digest in parts[name]:
                            block = result.read(path)
                            if hashlib.sha256(block).hexdigest() != digest:
                                raise ValueError(f"Incorrect download part: {path}")
                            checksum = crc32(block, checksum)
                    else:
                        checksum = result.getinfo(name).CRC
                    if checksum != item.CRC:
                        raise ValueError(f"Player file changed during packaging: {name}")
            temp.replace(output)
        finally:
            temp.unlink(missing_ok=True)
    print(f"{output} ({len(sizes)} files, {sum(sizes):,} bytes extracted)")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="WebGL ZIP downloaded from Unity")
    parser.add_argument("output", nargs="?", type=Path,
                        default=PROJECT / "Builds/VesperTwilightCourier-WebGL.zip")
    args = parser.parse_args()
    package(args.source, args.output)
