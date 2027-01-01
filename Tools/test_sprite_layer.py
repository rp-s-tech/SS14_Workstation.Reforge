"""Audit staged textures and both development mounts against the manifest and original tree."""

import argparse
import hashlib
import json
from pathlib import Path


def check(ok, problem):
    if not ok:
        raise ValueError(problem)


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_bytes())


def audit(root, stage):
    base = root / "Resources/Textures"
    prepared = stage / "Resources/Textures"
    layers = [root / f"Content.{side}/obj/SpriteMount/Layer/Textures" for side in ("Client", "Server")]
    report = read(stage / "sprite-report.json")
    hashes = {f["path"]: f["sha256"] for f in report["files"]}
    check(len(hashes) == len(report["files"]), "Repeated stage paths")
    check(hashes, "No overrides")
    for layer in layers:
        check(layer.is_dir(), f"Missing generated mount {layer}")
        paths = {f.relative_to(layer).as_posix() for f in layer.rglob("*") if f.is_file()}
        check(paths == hashes.keys(), f"Wrong mount contents {layer}: {sorted(paths ^ hashes.keys())[:5]}")
    for path, digest in hashes.items():
        for directory in [prepared, *layers]:
            file = directory / path
            check(sha(file) == digest, f"Hash mismatch: {file}")

    edits = {}
    credits = {}
    licenses = {}
    pngs = {}
    for manifest in sorted((root / "SpriteOverrides/groups").glob("*.json")):
        for sprite in read(manifest)["sprites"]:
            path = sprite["path"]
            if path.endswith(".png"):
                check(path not in pngs, f"Duplicate PNG: {path}")
                pngs[path] = sprite["sha256"]
                if "localizedFrom" in sprite:
                    source = sprite["localizedFrom"]
                    check(sha(base / source) == sha(prepared / source) == sprite["baseSha256"],
                          f"Changed fallback artwork: {source}")
                continue
            credits.setdefault(path, []).extend([sprite["source"], sprite["copyright"]])
            if "baseLicense" in sprite:
                licenses[path] = sprite["baseLicense"], sprite["license"]
            states = edits.setdefault(path, {})
            for patch in sprite["states"]:
                name = patch["name"]
                check(name not in states, f"Duplicate edit: {path}/{name}")
                states[name] = patch
                if "sha256" in patch:
                    pngs[f"{path}/{name}.png"] = patch["sha256"]

    expected = set(pngs) | {path + "/meta.json" for path in edits}
    check(expected == hashes.keys(), f"Undeclared changes: {sorted(expected ^ hashes.keys())[:5]}")
    sources = root / "SpriteOverrides/files"
    files = {f.relative_to(sources).as_posix() for f in sources.rglob("*") if f.is_file()}
    check(files == pngs.keys(), f"Orphan or missing images: {sorted(files ^ pngs.keys())[:5]}")
    for path, digest in pngs.items():
        check(hashes[path] == digest, f"Wrong replacement: {path}")

    retained = added = updated = 0
    for path, changes in edits.items():
        original = read(base / path / "meta.json")
        merged = read(prepared / path / "meta.json")
        old_states = original.pop("states")
        new_states = merged.pop("states")
        attribution = merged.pop("copyright")
        for text in [original.pop("copyright"), *credits[path]]:
            check(text in attribution, f"Missing credit in {path}")
        if path in licenses:
            before, after = licenses[path]
            check(original["license"] == before and merged["license"] == after, f"Wrong license: {path}")
            check(all("sha256" in changes.get(s["name"], {}) for s in old_states), f"Inherited art: {path}")
            original["license"] = after
        check(original == merged, f"Base header changed: {path}")
        check(len(new_states) >= len(old_states), f"Lost states: {path}")
        for old, new in zip(old_states, new_states):
            name = old["name"]
            patch = changes.get(name, {})
            check(new == patch.get("state", old), f"Wrong definition or order: {path}/{name}")
            check(not patch.get("add"), f"Unexpected addition: {path}/{name}")
            if "sha256" not in patch:
                file = f"{path}/{name}.png"
                check(sha(base / file) == sha(prepared / file), f"Modified inherited PNG: {file}")
                retained += 1
            if new != old:
                updated += 1
        additions = {s["name"]: s for s in new_states[len(old_states) :]}
        check(
            additions == {k: v["state"] for k, v in changes.items() if v.get("add")},
            f"Wrong added states: {path}",
        )
        added += len(additions)
    print(
        f"Layer OK: {len(hashes)} files, {len(edits)} RSIs, {len(pngs)} PNGs, "
        f"{retained} inherited PNGs, {added} additions, {updated} changed definitions"
    )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", required=True, type=Path)
    audit(Path(__file__).resolve().parents[1], parser.parse_args().stage)
