"""Black-box conflict tests against the actual packaging command, with disposable inputs."""
import copy
import hashlib
import json
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path


def main(packager):
    repo = Path(__file__).resolve().parents[1]
    fixture = json.loads((repo / "SpriteOverrides/groups/medical-caps.json").read_bytes())
    entry = fixture["sprites"][0]
    fixture["sprites"] = [entry]
    path = entry["path"]

    with tempfile.TemporaryDirectory() as work:
        root = Path(work)
        source = root / "Resources/Textures" / path
        shutil.copytree(repo / "Resources/Textures" / path, source)
        meta = source / "meta.json"
        original = json.loads(meta.read_bytes())
        overlay = root / "SpriteOverrides"
        target = overlay / "groups/medical-caps.json"
        target.parent.mkdir(parents=True)
        shutil.copytree(repo / "SpriteOverrides/files" / path, overlay / "files" / path)

        def run(name, change=None, expected=None, upstream=None, duplicate=False):
            spec = copy.deepcopy(fixture)
            if change:
                change(spec["sprites"][0])
            data = json.dumps(spec)
            if duplicate:
                data = data.replace('"version": 1', '"version": 1, "version": 1')
            target.write_text(data, encoding="utf-8")
            meta.write_text(json.dumps(upstream or original), encoding="utf-8")
            before = meta.read_bytes()
            result = subprocess.run(["dotnet", packager, "sprites", "stage", name], cwd=root,
                                    stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            output = result.stdout.decode("utf-8", "replace")
            dest = root / name
            if meta.read_bytes() != before:
                raise RuntimeError("Input file modified")
            if expected:
                if not result.returncode or dest.exists() or expected.lower() not in output.lower():
                    raise RuntimeError(f"{name} did not fail as expected ({expected}): {output}")
            elif result.returncode:
                raise RuntimeError(f"{name}: {output}")
            print(f"OK {name}")
            return dest / "Resources/Textures" / path

        one = run("first")
        two = run("second")
        if {p.name: p.read_bytes() for p in one.iterdir()} != {p.name: p.read_bytes() for p in two.iterdir()}:
            raise RuntimeError("Not reproducible")
        run("bad-base", lambda a: a["states"][0].update(baseSha256="0" * 64), "expected SHA256")
        run("bad-patch", lambda a: a["states"][0].update(sha256="0" * 64), "expected SHA256")
        run("duplicate", lambda a: a["states"].append(a["states"][0]), "Duplicate override")
        run("case", lambda a: a.update(path=path.lower()), "incorrectly cased")
        run("traversal", lambda a: a.update(path="../" + path), "Invalid path")
        run("license", lambda a: a.update(license="other"), "license changed")
        run("partial-license", lambda a: a.update(baseLicense=a["license"], license="other"),
            "requires replacing the entire RSI")
        run("unknown", lambda a: a.update(statez=[]), "unknown field")
        run("duplicate-json", expected="Json", duplicate=True)
        run("geometry", lambda a: a["states"][0].update(state={"name": "icon", "directions": 8}),
            "frame")
        changed = copy.deepcopy(original)
        next(s for s in changed["states"] if s["name"] == "icon")["directions"] = 4
        run("conflict", expected="Upstream state changed", upstream=changed)
        other = copy.deepcopy(original)
        other["states"].append({"name": "future"})
        shutil.copyfile(source / "icon.png", source / "future.png")
        updated = run("independent", upstream=other)
        if json.loads((updated / "meta.json").read_bytes())["states"] != other["states"]:
            raise RuntimeError("Unrelated state lost")
        (source / "future.png").unlink()

        def add_state(a):
            image = overlay / "files" / path / "added.png"
            shutil.copyfile(source / "icon.png", image)
            a["states"].append({"name": "added", "state": {"name": "added"}, "add": True,
                                "sha256": hashlib.sha256(image.read_bytes()).hexdigest()})
        added = run("addition", add_state)
        if not (added / "added.png").is_file() or json.loads((added / "meta.json").read_bytes())["states"][-1] != {"name": "added"}:
            raise RuntimeError("Added state missing")

        def metadata(a):
            icon = next(p for p in a["states"] if p["name"] == "icon")
            icon.pop("sha256")
            icon["state"] = {"name": "icon", "delays": [[0.2]]}

        edited = run("metadata", metadata)
        if (edited / "icon.png").read_bytes() != (source / "icon.png").read_bytes():
            raise RuntimeError("Metadata-only change altered PNG")
        target.write_text(json.dumps({**fixture, "dependsOn": ["missing"]}), encoding="utf-8")
        blocked = subprocess.run(["dotnet", packager, "sprites", "stage", "missing-dependency"],
                                 cwd=root, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        if not blocked.returncode or (root / "missing-dependency").exists() or b"cyclic sprite group" not in blocked.stdout:
            raise RuntimeError("Missing dependency did not block the build")
        print("OK missing dependency")

        flat = root / "Resources/Textures/static.png"
        replacement = overlay / "files/static.png"
        shutil.copyfile(source / "icon.png", flat)
        shutil.copyfile(overlay / "files" / path / "icon.png", replacement)
        standalone = {key: entry[key] for key in ("source", "consumers", "copyright", "license")}
        standalone.update(path="static.png", baseSha256=hashlib.sha256(flat.read_bytes()).hexdigest(),
                          sha256=hashlib.sha256(replacement.read_bytes()).hexdigest())
        target.write_text(json.dumps({**fixture, "sprites": [standalone]}), encoding="utf-8")
        subprocess.run(["dotnet", packager, "sprites", "stage", "standalone"], cwd=root, check=True)
        if (root / "standalone/Resources/Textures/static.png").read_bytes() != replacement.read_bytes():
            raise RuntimeError("Standalone PNG did not reach the stage")
        print("OK standalone")

        localized = dict(standalone, path="static-ru.png", localizedFrom="static.png")
        variant = replacement.with_name(localized["path"])
        shutil.copyfile(replacement, variant)
        target.write_text(json.dumps({**fixture, "sprites": [localized]}), encoding="utf-8")
        subprocess.run(["dotnet", packager, "sprites", "stage", "localized"], cwd=root, check=True)
        textures = root / "localized/Resources/Textures"
        if (textures / "static.png").read_bytes() != flat.read_bytes() or (textures / "static-ru.png").read_bytes() != variant.read_bytes():
            raise RuntimeError("Localized variant must preserve the original")
        print("OK localized")
        shutil.copyfile(flat, flat.with_name("static-ru.png"))
        result = subprocess.run(["dotnet", packager, "sprites", "stage", "collision"], cwd=root, capture_output=True)
        if not result.returncode or b"colliding localized texture" not in result.stderr:
            raise RuntimeError("Overwrote an upstream localized texture")
        print("OK locale collision")
        target.unlink()
        dest = root / "empty"
        subprocess.run(["dotnet", packager, "sprites", "stage", dest], cwd=root, check=True)
        if (dest / "Resources/Textures" / path / "meta.json").read_bytes() != meta.read_bytes():
            raise RuntimeError("Empty group set changed metadata")
        print("OK empty")


if __name__ == "__main__":
    main(Path(sys.argv[1]).resolve(strict=True))
