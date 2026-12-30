#!/usr/bin/env python3
"""Verify the six pilot RSIs in a composed resource tree. Requires Pillow.

    python Tools/test_sprite_pilot.py --resources <stage>/Resources

The six pilot paths are pinned independently of the manifest. Groups can add
unrelated sprites without changing these expectations.
"""
import argparse
import hashlib
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / "Resources" / "Textures"
OVERRIDES = ROOT / "SpriteOverrides"
PILOT = {
    "medical-caps": {
        f"Clothing/Head/Hats/surgcap_{color}.rsi": {"icon", "equipped-HELMET"}
        for color in ("blue", "green", "purple")
    },
    "tools": {
        "Objects/Tools/drill.rsi": {"drill_bolt", "drill_screw", "inhand-left", "inhand-right"},
        "Objects/Tools/screwdriver.rsi": {"screwdriver", "screwdriver-map", "screwdriver-screwybits"},
        "Objects/Tools/wirecutters.rsi": {"cutters", "cutters-map", "cutters-cutty-thingy"},
    },
}


def require(condition, path, message):
    if not condition:
        raise ValueError(f"{path}: {message}")


def load(path):
    def unique(pairs):
        obj = dict(pairs)
        require(len(pairs) == len(obj), path, "duplicate JSON key")
        return obj

    return json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique)


def check_sprite(textures, entry, expected):
    path = entry["path"]
    base = BASE / path
    stage = textures / path
    meta = base / "meta.json"
    digest = hashlib.sha256(meta.read_bytes().replace(b"\r\n", b"\n")).hexdigest()
    if digest != entry["baseMetaSha256"]:
        # An unrelated upstream state is allowed by the resolver. Compare every
        # inherited field and file with the current source below.
        print(f"Review upstream changes: {path} (base metadata differs)")
    before = load(meta)
    after = load(stage / "meta.json")
    original = before.pop("copyright")
    credits = after.pop("copyright")
    require(before == after, stage, "header, state definitions or state order changed")
    require(entry["source"].strip() and entry["consumers"], path, "missing source or consumers")
    require(entry["license"] == before["license"] == "CC-BY-SA-3.0", path, "license changed")
    for attribution in (original, entry["copyright"]):
        require(attribution.strip() and attribution in credits, stage, "missing credit: " + attribution)

    states = {state["name"]: state for state in entry["states"]}
    require(len(states) == len(entry["states"]) and states.keys() == expected, path, "wrong replacement states")
    require(expected <= {s["name"] for s in before["states"]}, path, "missing upstream state")
    files = {f.name for f in base.iterdir()}
    require(files == {f.name for f in stage.iterdir()}, stage, "changed file list or casing")
    overrides = OVERRIDES / "files" / path
    replaced = {name + ".png" for name in expected}
    require(replaced <= files, path, "missing upstream PNG")
    require(replaced == {f.name for f in overrides.iterdir()}, overrides, "wrong pilot input files")
    untouched = files - replaced - {"meta.json"}
    for name in untouched:
        require((base / name).read_bytes() == (stage / name).read_bytes(), stage / name, "unexpected edit")
    for name, state in states.items():
        file = name + ".png"
        source = (overrides / file).read_bytes()
        require(hashlib.sha256(source).hexdigest() == state["sha256"], overrides / file, "bad donor hash")
        upstream = hashlib.sha256((base / file).read_bytes()).hexdigest()
        require(upstream == state["baseSha256"], base / file, "bad upstream hash")
        require((stage / file).read_bytes() == source, stage / file, "wrong replacement bytes")
        with Image.open(base / file) as old, Image.open(stage / file) as new:
            require(new.size == old.size, stage / file, "sheet dimensions changed")
            require(new.convert("RGBA").tobytes() != old.convert("RGBA").tobytes(),
                    stage / file, "no pixel change")
    return len(untouched)


def verify(resources):
    unchanged = 0
    for group, sprites in PILOT.items():
        manifest = OVERRIDES / "groups" / (group + ".json")
        data = load(manifest)
        require(data["version"] == 1 and data["id"] == group, manifest, "wrong group or version")
        entries = {entry["path"]: entry for entry in data["sprites"]}
        require(len(entries) == len(data["sprites"]) and sprites.keys() <= entries.keys(),
                manifest, "wrong pilot RSI membership")
        for path, expected in sprites.items():
            unchanged += check_sprite(resources / "Textures", entries[path], expected)
    print(f"Pilot OK: 6 RSIs, 16 replacements, {unchanged} unchanged files, both credits retained")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--resources", required=True, type=Path)
    try:
        verify(parser.parse_args().resources)
    except (ValueError, KeyError, OSError, TypeError) as error:
        raise SystemExit(f"Pilot check failed: {error}") from error
