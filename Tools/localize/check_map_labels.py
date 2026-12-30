"""Validate map overrides against upstream entities and check effective localization keys."""
from collections import Counter
from pathlib import Path
import re

import yaml


RESOURCES = Path(__file__).resolve().parents[2] / "Resources"
FIELDS = {
    "LocalizedMapEntity": {"name", "desc"},
    "FaxMachine": {"faxNameId"},
    "Label": {"localizedLabel"},
    "WarpPoint": {"location"},
    "NavMapBeacon": {"defaultText"},
    "Paper": {"content"},
    "SignalTimer": {"localizedLabel"},
    "MapText": {"locText"},
    "HandLabeler": {"assignedLabelId"},
}
LOADER = getattr(yaml, "CBaseLoader", yaml.BaseLoader)
BLOCK = re.compile(r"^    - type: (\w+)\n((?:      .*\n)*)", re.M)
FIELD = re.compile(r"^      (\w+): (.+)$", re.M)
RAW = {"MapText.text", "SignalTimer.label", "Label.label"}


def messages(language):
    result = {}
    for path in (RESOURCES / "Locale" / language).rglob("*.ftl"):
        result.update(re.findall(r"^([\w-]+) *= *(.*)$", path.read_text("utf-8-sig"), re.M))
    return result


def unmodified_fields(text):
    for block in BLOCK.finditer(text):
        component = block[1]
        if component not in FIELDS and component not in ("SurveillanceCamera", "MailingUnit"):
            continue
        for key, raw in FIELD.findall(block[2]):
            yield f"{component}.{key}", yaml.load(raw, Loader=LOADER)


def read_overrides(path):
    rows = yaml.load(path.read_text("utf-8-sig"), Loader=LOADER)
    if not isinstance(rows, list) or not rows:
        raise ValueError("expected a non-empty list of map overrides")
    actions = {"before", "after", "duplicateOf", "replaceProto"}
    for index, row in enumerate(rows, 1):
        if not isinstance(row, dict) or not {"uid", "proto", "parent"} <= row.keys():
            raise ValueError(f"row {index}: expected uid, proto and parent")
        uid = row["uid"]
        unknown = row.keys() - actions - {"uid", "proto", "parent", "pos"}
        if unknown:
            raise ValueError(f"{uid}: unknown keys {sorted(unknown)}")
        changes = actions & row.keys()
        if not changes or ("duplicateOf" in changes and len(changes) != 1):
            raise ValueError(f"{uid}: missing or conflicting actions")
        for action in changes & {"before", "after"}:
            fields = row[action]
            if not isinstance(fields, dict) or not fields or any(
                    not re.fullmatch(r"\w+\.\w+", key) for key in fields):
                raise ValueError(f"{uid}: expected Component.field mapping in {action}")
    return rows


def effective_fields(path, rows):
    """Parse only targeted entities in full, including multiline paper text."""
    text = path.read_text("utf-8-sig")
    pending = {row["uid"]: row for row in rows}
    if len(pending) != len(rows):
        raise ValueError("duplicate override UID")
    if not rows:
        yield from unmodified_fields(text)
        return
    targets = pending.keys() | {r["duplicateOf"] for r in rows if "duplicateOf" in r}
    found = {}
    for section in text.split("\n- proto: ")[1:]:
        header, *entities = section.split("\n  - uid: ")
        proto = header.partition("\n")[0]
        for entity in entities:
            uid = entity.partition("\n")[0]
            if uid in targets:
                obj = yaml.load("  - uid: " + entity + "\n", Loader=LOADER)[0]
                found[uid] = proto, obj
            if uid not in pending:
                yield from unmodified_fields(entity + "\n")

    for uid, row in pending.items():
        if uid not in found:
            raise ValueError(f"{uid}: missing entity")
        proto, entity = found[uid]
        fields = {c["type"] + "." + k: v for c in entity.get("components", [])
                  for k, v in c.items() if k != "type"}
        if proto != row["proto"] or any(row.get(k) != fields.get("Transform." + k)
                                         for k in ("parent", "pos")):
            raise ValueError(f"{uid}: changed prototype or transform")
        if "duplicateOf" in row:
            twin = row["duplicateOf"]
            if twin == uid or found.get(twin) != (proto, dict(entity, uid=twin)) or len(entity) != 2:
                raise ValueError(f"{uid}: no longer a duplicate of {twin}")
            continue
        before, after = row.get("before", {}), row.get("after", {})
        for key in before.keys() | after.keys():
            if fields.get(key) != before.get(key):
                raise ValueError(f"{uid}: changed {key}")
            fields.pop(key, None)
        fields.update(after)
        yield from fields.items()


def main():
    en, ru = messages("en-US"), messages("ru-RU")
    files = list((RESOURCES / "Maps").rglob("*.yml"))
    overlays = {p.relative_to(RESOURCES / "MapOverrides"): p
                for p in (RESOURCES / "MapOverrides").rglob("*.yml")}
    counts = Counter()
    errors = set()
    total = 0
    for path in files:
        relative = path.relative_to(RESOURCES / "Maps")
        overlay = overlays.pop(relative, None)
        try:
            rows = read_overrides(overlay) if overlay else []
            total += len(rows)
            for field, raw in effective_fields(path, rows):
                component, key_name = field.split(".", 1)
                if field == "SurveillanceCamera.id":
                    value = str(raw).strip()
                    if not re.search("[a-zA-Z]", value):
                        continue
                    slug = re.sub("[^a-z0-9]+", "-", value.lower().replace("'", "")).strip("-")
                    key = "ws-camera-" + slug
                    if len(ru.get(key, "")) > 32:
                        errors.add(f"{relative}: camera label too long for {key}")
                elif field in ("MailingUnit.tag", "MailingUnit.target"):
                    key = "ws-mail-target-" + str(raw).lower().replace(" ", "-")
                elif key_name in FIELDS.get(component, ()):
                    key = str(raw)
                elif field in RAW and re.search("[a-zA-Z]", str(raw)):
                    errors.add(f"{relative}: raw {field} {raw}")
                    continue
                else:
                    continue
                counts[field] += 1
                if key not in ru or key not in en:
                    errors.add(f"{relative}: missing {field} {key}")
        except (ValueError, KeyError, TypeError, yaml.YAMLError) as exc:
            errors.add(f"{relative}: {exc}")
    errors.update(f"{p}: missing base map" for p in overlays)
    print(f"maps={len(files)} overrides={total} references={sum(counts.values())} errors={len(errors)}")
    for field, count in sorted(counts.items()):
        print(field, count)
    for problem in sorted(errors):
        print(problem)
    return int(bool(errors))


if __name__ == "__main__":
    raise SystemExit(main())
