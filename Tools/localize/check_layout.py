"""Verify 1:1 Content and engine FTL paths plus separate entity translations."""
from collections import defaultdict
from pathlib import Path
import sys

from localize import RU, SOURCES, fields

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS / "ss14_ru"))
from yamlextractor import prototype_path, read_entities


def inventory(root, folder):
    result = {}
    for path in sorted((root / folder).rglob("*.ftl")):
        relative = path.relative_to(root / folder).as_posix()
        result[relative] = [key for _, key, _ in fields(root, path)]
    return result


def check(root):
    errors = []
    originals = {}
    for folder, target in SOURCES:
        files = inventory(root, folder)
        if not files:
            errors.append(f"No files under {folder}")
        for path, keys in files.items():
            path = (target.relative_to(RU) / path).as_posix()
            if path in originals:
                errors.append(f"Conflicting English paths: {path}")
            originals[path] = keys
    actual = inventory(root, RU)
    original_ids = {k.partition(".")[0] for keys in originals.values() for k in keys}
    owners = defaultdict(set)
    for entity in read_entities(root / "Resources/Prototypes").values():
        owners[entity.key].add(prototype_path(entity.path).as_posix())
    for path, keys in originals.items():
        if path not in actual:
            errors.append(f"Missing file: {path}")
        elif sorted(keys) != sorted(actual[path]):
            errors.append(f"Key or attribute mismatch: {path} {sorted(set(keys) ^ set(actual[path]))[:8]}")
    for path in sorted(actual.keys() - originals.keys()):
        for message in sorted({k.partition(".")[0] for k in actual[path]}):
            if message in original_ids or path not in owners[message]:
                errors.append(f"{path}: {message}, expected {sorted(owners[message])}")
    print(f"Original files: {len(originals)}, entity files: {len(actual.keys()-originals.keys())}, errors: {len(errors)}")
    for error in errors[:20]:
        print(error)
    return int(bool(errors))


if __name__ == "__main__":
    sys.exit(check(TOOLS.parent))
