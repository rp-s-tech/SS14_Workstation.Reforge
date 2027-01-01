#!/usr/bin/env python3
"""Check Workstation CentComm and its shuttle clearances. Run with Python 3 and PyYAML.

This checks occupied tiles, not runtime fixtures, power or the docking handshake.
"""
import base64
import math
import struct
import sys
from collections import Counter
from functools import lru_cache
from pathlib import Path

import yaml


ROOT = Path(__file__).resolve().parents[2]
RESOURCES = ROOT / "Resources"
CENTCOMM = "/Maps/Workstation/centcomm.yml"
POD = "/Maps/Shuttles/escape_pod_small.yml"  # GridFillComponent.Path
EMERGENCY = "/Maps/Shuttles/emergency.yml"  # StationEmergencyShuttleComponent
REQUIRED = {
    "FaxMachineCentcom", "WorkstationCentComConsole", "SpawnPointWorkstationCentComOperator",
    "WorkstationArtifactIntake", "ERTSpawnerCBURN", "ERTSpawnerEngineering", "ERTSpawnerJanitor",
    "ERTSpawnerLeader", "ERTSpawnerMedical", "ERTSpawnerSrcurity",  # Historical spelling in map.
}
EXPECTED_FILLS = Counter({
    POD: 2,
    "/Maps/Shuttles/arrivals.yml": 1,
    "/Maps/Shuttles/AdminSpawn/ERT-Small-Base.yml": 1,
})


def require(condition, message):
    if not condition:
        raise ValueError(message)


class PrototypeLoader(getattr(yaml, "CBaseLoader", yaml.BaseLoader)):
    def construct_mapping(self, node, deep=False):
        # Robust prototypes have tagged values and structured keys in unrelated fields.
        return {key.value: self.construct_object(value, deep=deep)
                for key, value in node.value if isinstance(key, yaml.ScalarNode)}


class MapLoader(getattr(yaml, "CSafeLoader", yaml.SafeLoader)):
    pass


def tagged_value(loader, suffix, node):
    if isinstance(node, yaml.MappingNode):
        return loader.construct_mapping(node)
    if isinstance(node, yaml.SequenceNode):
        return loader.construct_sequence(node)
    return loader.construct_scalar(node)


MapLoader.add_multi_constructor("!", tagged_value)


def catalog():
    kinds = {kind: {} for kind in ("entity", "tile", "tileAlias", "decal")}
    for root in (RESOURCES / "Prototypes", ROOT / "RobustToolbox/Resources/EnginePrototypes"):
        for path in root.rglob("*.yml"):
            for doc in yaml.load_all(path.read_bytes(), Loader=PrototypeLoader):
                if not isinstance(doc, list):
                    continue
                for row in doc:
                    if row.get("type") not in kinds or "id" not in row:
                        continue
                    key = row["id"]
                    # !type:CreateVariants IDs are stored as a list of values.
                    for name in [key] if isinstance(key, str) else key["values"]:
                        kinds[row["type"]][name] = row
    return kinds


def check_references(entities, grid):
    parents = {uid: c["Transform"]["parent"] for uid, (_, c) in entities.items()}
    for uid, (_, components) in entities.items():
        seen = set()
        parent = uid
        while parent != grid:
            require(parent not in seen and parent in parents, f"UID {uid}: invalid parent chain at {parent}")
            seen.add(parent)
            parent = parents[parent]

        for slot in components.get("ContainerContainer", {}).get("containers", {}).values():
            for child in slot.get("ents") or [slot.get("ent")]:
                if child is not None:
                    require(parents.get(child) == uid, f"UID {uid}: inconsistent container child {child}")
        for kind, field in (("DeviceLinkSource", "linkedPorts"), ("DeviceList", "devices"),
                            ("Storage", "storedItems"), ("ContainedSolution", "container"),
                            ("GasTank", "toggleActionEntity")):
            value = components.get(kind, {}).get(field)
            if value is not None:
                for ref in [value] if isinstance(value, int) else value:
                    require(ref in entities, f"UID {uid}: broken {kind}.{field} reference {ref}")


def occupied_tiles(doc, grid):
    # MapChunkSerializer writes rows of little-endian tile records. The ERT grid uses v6.
    tiles = set()
    for key, chunk in grid["MapGrid"]["chunks"].items():
        x, y = map(int, key.split(","))
        size = chunk.get("size", 16)
        version = chunk["version"]
        require(version in (6, 7), f"Unsupported chunk version {version}")
        record = struct.Struct("<iBBB" if version == 7 else "<iBB")
        raw = base64.b64decode(chunk["tiles"], validate=True)
        require(len(raw) == size * size * record.size, f"Invalid tile data at {key}")
        for i, (tile, *_) in enumerate(record.iter_unpack(raw)):
            if doc["tilemap"][tile] != "Space":
                tiles.add(complex(x * size + i % size, y * size + i // size))
    return tiles


def dock(transform):
    x, y = map(float, transform["pos"].split(","))
    angle = float(str(transform.get("rot", 0)).split()[0])
    # Docking faces local south. Complex numbers encode tile coordinates and rotations.
    normal = complex(round(math.sin(angle)), -round(math.cos(angle)))
    require(abs(normal) == 1 and abs(math.sin(2 * angle)) < 1e-5, f"Non-cardinal dock {transform}")
    return complex(x - 0.5, y - 0.5), normal


def main():
    kinds = catalog()
    migration = yaml.load((RESOURCES / "migration.yml").read_bytes(), Loader=MapLoader)

    @lru_cache(None)
    def port_components(proto):
        if not proto:
            return {}
        row = kinds["entity"][proto]
        parents = row.get("parent", [])
        if isinstance(parents, dict):
            index = row["id"]["values"].index(proto)
            parents = parents.get("values", parents.get("sequences"))[index]
        result = {}
        for parent in [parents] if isinstance(parents, str) else parents:
            result.update(port_components(parent))
        for comp in row.get("components", []):
            if comp["type"] in ("Docking", "GridFill", "PriorityDock"):
                result[comp["type"]] = comp
        return result

    @lru_cache(None)
    def read_grid(path):
        doc = yaml.load((RESOURCES / path.lstrip("/")).read_bytes(), Loader=MapLoader)
        grid, = doc["grids"]
        entities = {}
        ports = {}
        for group in doc["entities"]:
            proto = group["proto"]
            seen = set()
            while proto and proto in migration:
                require(proto not in seen, f"{path}: cyclic migration for {proto}")
                seen.add(proto)
                proto = migration[proto]
                require(proto, f"{path}: deleted prototype {group['proto']}")
            require(not proto or proto in kinds["entity"], f"{path}: unknown prototype {proto}")
            require(not proto or kinds["entity"][proto].get("abstract") != "true",
                    f"{path}: abstract prototype {proto}")
            for item in group["entities"]:
                uid = item["uid"]
                require(uid not in entities, f"{path}: duplicate UID {uid}")
                records = item.get("components", [])
                components = {c["type"]: c for c in records}
                require(len(records) == len(components), f"{path}: duplicate component at UID {uid}")
                entities[uid] = proto, components
                port = {**port_components(proto), **components}
                for key in item.get("missingComponents", []):
                    port.pop(key, None)
                if "Docking" in port:
                    require(port["Transform"]["parent"] == grid, f"{path}: detached dock {uid}")
                    ports[uid] = port
                else:
                    require("GridFill" not in port, f"{path}: GridFill without dock at {uid}")

        root = entities[grid][1]
        hull = occupied_tiles(doc, root)
        if path == CENTCOMM:
            require(doc["meta"]["category"] == "Grid" and not doc["maps"] and doc["orphans"] == [grid],
                    "CentComm must be a single grid")
            require(doc["meta"]["entityCount"] == len(entities), "Incorrect CentComm entityCount")
            require(root["BecomesStation"]["id"] == "centcomm", "Invalid BecomesStation.id")
            check_references(entities, grid)
            missing = REQUIRED.copy()
            for uid, (proto, components) in entities.items():
                if proto not in REQUIRED:
                    continue
                transform = components["Transform"]
                tile = complex(*(math.floor(float(v)) for v in transform["pos"].split(",")))
                require(transform["parent"] == grid and tile in hull, f"Off-grid {proto} at UID {uid}")
                missing.discard(proto)
            require(not missing, f"Missing CentComm entities: {sorted(missing)}")
            print(f"{path}: {len(entities)} entities, {len(ports)} docking ports")

        unknown = set(doc["tilemap"].values()) - kinds["tile"].keys() - kinds["tileAlias"].keys()
        require(not unknown, f"{path}: unknown tiles {unknown}")
        decals = root.get("DecalGrid", {}).get("chunkCollection", {}).get("nodes", [])
        unknown = {d["node"]["id"] for d in decals} - kinds["decal"].keys()
        require(not unknown, f"{path}: unknown decals {unknown}")
        for uid, port in ports.items():
            pos, normal = dock(port["Transform"])
            require(pos in hull and pos + normal not in hull, f"{path}: blocked or misplaced port {uid}")
        return hull, ports

    station, ports = read_grid(CENTCOMM)
    fills = {uid: c["GridFill"].get("path", POD) for uid, c in ports.items() if "GridFill" in c}
    require(Counter(fills.values()) == EXPECTED_FILLS, f"Unexpected GridFill manifest {fills}")
    emergency = [uid for uid, c in ports.items() if c.get("PriorityDock", {}).get("tag") == "DockEmergency"]
    require(len(emergency) == 2 and not fills.keys() & set(emergency), "Expected two free emergency docks")

    # GridFill picks the first child dock. Test every ordering. The emergency shuttle
    # visits just one of its possible berths, while all GridFill hulls can coexist.
    occupied = station.copy()
    for uid in [*fills, *emergency]:
        path = fills.get(uid, EMERGENCY)
        hull, sources = read_grid(path)
        require(sources, f"No docking ports in {path}")
        target, outward = dock(ports[uid]["Transform"])
        placements = set()
        for source, port in sources.items():
            origin, facing = dock(port["Transform"])
            placed = {target + outward - (p - origin) * outward / facing for p in hull}
            overlap = occupied & placed
            require(not overlap, f"{path} dock {source} to {uid}: {len(overlap)} overlapping tiles")
            placements.update(placed)
        if uid in fills:
            occupied.update(placements)
        center = f"({target.real + 0.5}, {target.imag + 0.5})"
        print(f"  Dock {uid} at {center}: {path}, clear approaches: {len(sources)}")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError, TypeError, yaml.YAMLError) as exc:
        sys.exit(f"CentComm check failed: {exc}")
