"""Verify textures offered by a local development server using the launcher protocol.

Run with status.bind=localhost:18271 and acz.blob_compress=false.
"""
import argparse
import hashlib
import io
import json
import struct
import urllib.request
import zipfile
from pathlib import Path


def digest(data):
    return hashlib.blake2b(data, digest_size=32).hexdigest().upper()


def selected_textures(groups, names):
    """Request every changed asset once, including RSIs with edits in multiple groups."""
    selected = set()
    for file in sorted(groups.glob("*.json")):
        for sprite in json.loads(file.read_bytes())["sprites"]:
            path = "Textures/" + sprite["path"]
            if path.endswith(".png"):
                selected.add(path)
            elif path + "c" in names:
                selected.add(path + "c")
            else:
                selected.add(path + "/meta.json")
                selected.update(path + "/" + s["name"] + ".png" for s in sprite["states"] if "sha256" in s)
    if not selected or not selected <= names:
        raise ValueError(f"No overrides or missing assets for {groups}: {sorted(selected - names)}")
    selected.update(path for path in names if path.startswith("Textures/Workstation/"))
    return sorted(selected)


def check(port, archive, groups):
    def fetch(path, data=None):
        request = urllib.request.Request(f"http://localhost:{port}/{path}", data=data, headers={
            "Accept-Encoding": "identity", "Content-Type": "application/octet-stream",
            "X-Robust-Download-Protocol": "1",
        })
        with urllib.request.urlopen(request, timeout=300) as response:
            return response.read()

    raw = fetch("manifest.txt")
    info = json.loads(fetch("info"))["build"]
    if not info["acz"] or digest(raw) != info["manifest_hash"].upper():
        raise ValueError("Unexpected ACZ manifest hash")
    lines = raw.decode("utf-8-sig").splitlines()
    if lines.pop(0) != "Robust Content Manifest 1":
        raise ValueError("Unknown manifest version")
    textures = {}
    for i, line in enumerate(lines):
        checksum, path = line.split(" ", 1)
        if path in textures or "SpriteOverrides/" in path:
            raise ValueError(path)
        if path.startswith("Textures/"):
            textures[path] = (i, checksum.upper())

    with zipfile.ZipFile(archive) as client:
        names = {p for p in client.namelist() if p.startswith("Textures/")}
        if names != textures.keys():
            raise ValueError(sorted(names ^ textures.keys())[:10])
        different = [p for p in names if digest(client.read(p)) != textures[p][1]]
        if different:
            raise ValueError(f"{len(different)} texture differences: {sorted(different)[:10]}")

        paths = selected_textures(groups, names)

        stream = io.BytesIO(fetch("download", b"".join(struct.pack("<i", textures[p][0]) for p in paths)))

        def read_int():
            return struct.unpack("<i", stream.read(4))[0]

        if read_int() != 0:
            raise ValueError("Use acz.blob_compress=false for this check")
        for path in paths:
            if stream.read(read_int()) != client.read(path):
                raise ValueError(path)
        if stream.read():
            raise ValueError("Trailing bytes")
        print(f"ACZ OK: {len(names)} texture hashes, {len(paths)} downloaded override files")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=18271)
    parser.add_argument("--client", required=True)
    parser.add_argument("--groups", type=Path, default=Path(__file__).resolve().parents[1] / "SpriteOverrides/groups")
    args = parser.parse_args()
    check(args.port, args.client, args.groups)
