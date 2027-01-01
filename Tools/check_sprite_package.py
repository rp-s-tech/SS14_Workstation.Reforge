#!/usr/bin/env python3
"""Verify packed SS14 textures against the effective Resources tree. Requires Pillow and PyPNG (for 16-bit source images).

python Tools/check_sprite_package.py --resources STAGE/Resources --client release/SS14.Client.zip \
    --baseline BEFORE/SS14.Client.zip --server SERVER.zip --hybrid HYBRID.zip --all-pixels
"""

import argparse
import hashlib
import io
import json
import math
import sys
import zipfile
from pathlib import Path

from PIL import Image


def require(ok, message):
    if not ok:
        raise ValueError(message)


def same_paths(expected, actual, label):
    missing = sorted(set(expected) - set(actual))
    extra = sorted(set(actual) - set(expected))
    require(not missing and not extra,
            f"{label}: missing {len(missing)} {missing[:5]}, extra {len(extra)} {extra[:5]}")


def entries(archive):
    """Inspect the central directory before any ZIP lookup can hide duplicate names."""
    seen = set()
    files = set()
    for entry in archive.infolist():
        name = entry.filename.rstrip("/")
        key = name.casefold()
        parts = key.split("/")
        require("\\" not in name and not {"", ".", ".."}.intersection(parts),
                f"Non-canonical path: {name}")
        require(key not in seen, f"Duplicate path (including case): {name}")
        seen.add(key)
        require(not {"spriteoverrides", "spritestage"}.intersection(parts),
                f"Leaked override source: {name}")
        if not entry.is_dir():
            files.add(name)
    require(files, "Empty ZIP")
    return files


def textures(archive, label):
    names = entries(archive)
    selected = {}
    raw = set()
    for name in sorted(names):
        key = name.casefold()
        require(not key.startswith("resources/textures/"), f"Unexpected texture root: {name}")
        if not key.startswith("textures/"):
            continue
        require(name.startswith("Textures/"), f"Incorrect path case: {name}")
        if ".rsi/" in key and key.endswith((".png", "/meta.json")):
            raw.add(key.split(".rsi/")[0] + ".rsic")
        selected[name] = hashlib.sha256(archive.read(name)).digest()
    require(selected, f"{label}: no textures")
    overlap = raw.intersection(name.casefold() for name in selected)
    require(not overlap, f"{label}: raw and compiled RSI coexist: {sorted(overlap)[:5]}")
    original = sum(archive.getinfo(name).file_size for name in selected)
    packed = sum(archive.getinfo(name).compress_size for name in selected)
    print(f"{label}: {len(selected)} texture files, {original} bytes, {packed} compressed")
    return selected, original, packed


def frame_count(state):
    # RsiLoading supplies one frame for each missing or empty direction list.
    directions = state.get("directions", 1)
    delays = state.get("delays")
    if delays is None:
        return directions
    require(len(delays) == directions, f"Wrong direction count: {state['name']}")
    return sum(max(1, len(row)) for row in delays)


def frame(image, index, width, height):
    row, col = divmod(index, image.width // width)
    return image.crop((col * width, row * height, (col + 1) * width, (row + 1) * height)).tobytes()


def decode_sheet(source):
    # Pillow truncates multichannel 16-bit PNGs to the high byte, whereas
    # ImageSharp rounds to the nearest 8-bit channel value.
    with source.open("rb") as file:
        depth = file.read(25)[24]
    if depth == 16:
        import png
        width, height, rows, info = png.Reader(bytes=source.read_bytes()).asRGBA()
        require(info["bitdepth"] == 16, f"Unexpected channel depth: {source}")
        data = bytes((channel + 128) // 257 for row in rows for channel in row)
        return Image.frombytes("RGBA", (width, height), data)
    with Image.open(source) as image:
        return image.convert("RGBA")


def check_atlas(data, path, meta, compare_pixels):
    # AssetPassPackRsis embeds the JSON in a PNG text chunk. GenerateAtlas lays
    # out the used frames in metadata order, skipping each source's padding.
    with Image.open(io.BytesIO(data)) as png:
        require(png.format == "PNG", f"Not a PNG atlas: {path}")
        embedded = png.text.get("robusttoolbox_rsic_meta")
        require(embedded and json.loads(embedded) == meta, f"Incorrect embedded metadata: {path}")
        width, height = meta["size"]["x"], meta["size"]["y"]
        counts = [frame_count(state) for state in meta["states"]]
        total = sum(counts)
        require(total > 0 and min(width, height) > 0, f"Invalid frame layout: {path}")
        columns = math.ceil(math.sqrt(total))
        require(png.size == (columns * width, math.ceil(total / columns) * height),
                f"Wrong atlas dimensions: {path} {png.size}")
        if not compare_pixels:
            return 0
        atlas = png.convert("RGBA")

    start = 0
    for state, count in zip(meta["states"], counts):
        source = path / (state["name"] + ".png")
        sheet = decode_sheet(source)
        require(sheet.width % width == sheet.height % height == 0
                and (sheet.width // width) * (sheet.height // height) >= count,
                f"Invalid source sheet: {source}")
        for i in range(count):
            require(frame(sheet, i, width, height) == frame(atlas, start + i, width, height),
                    f"Wrong pixels: {source}, frame {i}")
        start += count
    return start


def check_stage(root, archive, actual, changed, all_pixels):
    folder = root / "Textures"
    require(folder.is_dir(), f"Missing texture directory: {folder}")
    expected = set()
    compiled = set()
    frames = 0
    for manifest in folder.rglob("*.rsi/meta.json"):
        manifest_name = manifest.relative_to(root).as_posix()
        meta = json.loads(manifest.read_bytes())
        if not meta.get("rsic", True):
            continue
        name = manifest_name.removesuffix("/meta.json") + "c"
        require(name in actual, f"Missing atlas: {name}")
        compiled.add(manifest.parent)
        expected.add(name)
        frames += check_atlas(archive.read(name), manifest.parent, meta, all_pixels or name in changed)

    for path in folder.rglob("*"):
        if not path.is_file() or path.suffix == ".svg":
            continue
        if path.parent in compiled and (path.name == "meta.json" or path.suffix == ".png"):
            continue
        name = path.relative_to(root).as_posix()
        expected.add(name)
        if name not in actual:
            continue
        if path.suffix == ".json":
            require(json.loads(path.read_bytes()) == json.loads(archive.read(name)),
                    f"Incorrect JSON: {name}")
        elif path.suffix in {".png", ".webp", ".ico"}:
            require(hashlib.sha256(path.read_bytes()).digest() == actual[name],
                    f"Incorrect raw texture: {name}")
    same_paths(expected, actual, "Prepared tree")
    print(f"Verified {len(compiled)} compiled RSI manifests, {frames} frames compared pixel by pixel")


def check_server(path, hybrid, client):
    with zipfile.ZipFile(path) as server:
        names = entries(server)
        for name in names:
            require(not name.casefold().startswith(("textures/", "resources/textures/")),
                    f"Server contains client texture: {name}")
        nested = {name for name in names if name.casefold().endswith("client.zip")}
        same_paths({"Content.Client.zip"} if hybrid else set(), nested, "Nested clients")
        if hybrid:
            with zipfile.ZipFile(io.BytesIO(server.read("Content.Client.zip"))) as inner:
                actual, _, _ = textures(inner, "Hybrid client")
                same_paths(client, actual, "Hybrid client")
                for name in client:
                    require(client[name] == actual[name], f"Hybrid texture differs: {name}")
    print(f"Verified server: {path.name} (hybrid={hybrid})")


def check_groups(groups, resources, archive):
    """Pin acceptance to the selected changes, even if the staged tree itself is stale."""
    expected = set()
    credits = {}
    for path in groups:
        group = json.loads(path.read_bytes())
        for sprite in group["sprites"]:
            name = "Textures/" + sprite["path"]
            folder = resources / name
            if name.endswith(".png"):
                credits[sprite["path"]] = {key: sprite[key] for key in ("path", "license", "copyright", "source")}
                require(hashlib.sha256(folder.read_bytes()).hexdigest() == sprite["sha256"],
                        f"Stale staged texture: {name}")
                expected.add(name)
                continue
            meta = json.loads((folder / "meta.json").read_bytes())
            require(meta["license"] == sprite["license"], f"Wrong license: {name}")
            for field in ("copyright", "source"):
                require(sprite[field] in meta["copyright"], f"Missing {field}: {name}")
            definitions = {s["name"]: s for s in meta["states"]}
            require(len(definitions) == len(meta["states"]), f"Duplicate state: {name}")
            compiled = meta.get("rsic", True)
            expected.add(name + ("c" if compiled else "/meta.json"))
            for state in sprite["states"]:
                definition = state["state"] if "state" in state else state["baseState"]
                require(definitions.get(state["name"]) == definition,
                        f"Unexpected state metadata: {name}/{state['name']}")
                filename = state["name"] + ".png"
                if "sha256" in state:
                    digest = hashlib.sha256((folder / filename).read_bytes()).hexdigest()
                    require(digest == state["sha256"].lower(), f"Stale staged texture: {name}/{filename}")
                    if not compiled:
                        expected.add(f"{name}/{filename}")
    if credits:
        rows = json.loads(archive.read("Credits/TextureSources.json"))
        index = {row["path"]: row for row in rows}
        require(len(index) == len(rows), "Repeated standalone PNG credit")
        for key, entry in credits.items():
            require(index.get(key) == entry, f"Missing or incorrect standalone credit: {key}")
    require(expected, "No selected texture changes")
    return expected


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--resources", type=Path, required=True, help="Prepared Resources directory")
    parser.add_argument("--client", type=Path, required=True, help="Client ZIP")
    parser.add_argument("--server", type=Path, help="Standalone server ZIP")
    parser.add_argument("--hybrid", type=Path, help="Server ZIP containing Content.Client.zip")
    parser.add_argument("--baseline", type=Path, help="Unmodified client ZIP for comparison")
    parser.add_argument("--group", type=Path, action="append", default=[],
                        help="Expected RSI override group JSON. Repeat for each active group")
    parser.add_argument("--all-pixels", action="store_true",
                        help="Check all atlas pixels instead of only changed atlases")
    args = parser.parse_args()

    with zipfile.ZipFile(args.client) as archive:
        actual, original, packed = textures(archive, "Client")
        declared = check_groups(args.group, args.resources, archive) if args.group else set()
        changed = declared
        if args.baseline:
            with zipfile.ZipFile(args.baseline) as baseline:
                previous, old_original, old_packed = textures(baseline, "Baseline")
            changed = {name for name in actual.keys() | previous.keys() if actual.get(name) != previous.get(name)}
            delta = args.client.stat().st_size - args.baseline.stat().st_size
            print(f"Delta: {original - old_original:+} texture bytes, {packed - old_packed:+} compressed, "
                  f"{delta:+} whole ZIP, {len(changed)} changed textures")
            for name in sorted(changed):
                print(f"  {name}")
            if declared:
                # New Workstation art has no upstream file to override. Require each
                # source sheet once in the package, then check its frames below.
                new_sheets = {
                    manifest.parent.relative_to(args.resources).as_posix() + "c"
                    for manifest in (args.resources / "Textures/Workstation").rglob("*.rsi/meta.json")
                }
                same_paths(declared | (new_sheets - previous.keys()), changed, "Changes vs. groups and new RSIs")
        check_stage(args.resources, archive, actual, changed, args.all_pixels)
    if args.server:
        check_server(args.server, False, actual)
    if args.hybrid:
        check_server(args.hybrid, True, actual)
    print("Sprite package OK")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError, zipfile.BadZipFile) as error:
        sys.exit(f"Sprite package check failed: {error}")
