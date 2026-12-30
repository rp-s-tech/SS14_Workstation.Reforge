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


def digest(data):
    return hashlib.blake2b(data, digest_size=32).hexdigest().upper()


def check(port, archive):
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

        paths = ["Textures/Clothing/Head/Hats/surgcap_" + c + ".rsic" for c in ("blue", "green", "purple")]
        paths.extend("Textures/Objects/Tools/" + k + ".rsic" for k in ("wirecutters", "screwdriver", "drill"))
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
        print(f"ACZ OK: {len(names)} texture hashes, {len(paths)} downloaded pilot atlases")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=18271)
    parser.add_argument("--client", required=True)
    args = parser.parse_args()
    check(args.port, args.client)
