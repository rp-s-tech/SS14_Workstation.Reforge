"""Read Fluent messages globally. Keep Linguini expressions as raw patterns."""
from dataclasses import dataclass
from graphlib import CycleError, TopologicalSorter
from pathlib import Path
import re


KEY = re.compile(r"^(-?[A-Za-z][A-Za-z0-9_-]*)[ \t]*=[ \t]*(.*)$")
ATTR = re.compile(r"^[ \t]+\.([A-Za-z][A-Za-z0-9_-]*)[ \t]*=[ \t]*(.*)$")
VARIABLE = re.compile(r"\$[A-Za-z][A-Za-z0-9_-]*")
ENTITY_REF = re.compile(r"\{\s*(ent-[A-Za-z0-9_-]+)(?:\.([A-Za-z0-9_-]+))?\s*}")


@dataclass
class Entry:
    path: Path
    fields: dict[str, str]
    source: str


def parse(text, path):
    # Fluent selectors and closing braces can start in column 0.
    key = attr = None
    line_no = 0
    fields = {}
    for number, line in enumerate(text.split("\n") + ["#"], 1):
        header = KEY.match(line)
        if header or line.startswith("#"):
            if key is not None:
                values = {k: v.rstrip("\n") for k, v in fields.items() if v.strip()}
                if not values or any(k and k not in values for k in fields):
                    raise ValueError(f"{path}:{line_no}: empty pattern in {key}")
                yield key, Entry(path, values, f"{path.as_posix()}:{line_no}")
            key = None
            if header:
                key, value = header.groups()
                fields = {"": value}
                attr = ""
                line_no = number
        elif key is not None:
            if line.startswith((" ", "\t")) and line.lstrip().startswith("ent-") and KEY.match(line.lstrip()):
                raise ValueError(f"{path}:{number}: indented entity identifier inside {key}")
            attribute = ATTR.match(line)
            if attribute:
                attr, value = attribute.groups()
                if attr in fields:
                    raise ValueError(f"{path}:{number}: repeated attribute {key}.{attr}")
                fields[attr] = value
            else:
                fields[attr] += "\n" + line
        elif line.strip():
            raise ValueError(f"{path}:{number}: unrecognized Fluent entry")


def catalog(root, *, optional=False, rejected=None, label=""):
    if optional and not root.exists():
        return {}
    if root.is_file() and root.suffix.lower() == ".ftl" and rejected is not None:
        paths = [root]
        root = root.parent
    elif root.is_dir():
        paths = sorted(root.rglob("*.ftl"))
    else:
        raise ValueError(f"Missing locale {root}")
    entries = {}
    ambiguous = set()
    for path in paths:
        rel = path.relative_to(root)
        try:
            items = list(parse(path.read_text(encoding="utf-8-sig"), rel))
        except ValueError as exc:
            if rejected is None:
                raise ValueError(f"{root.name}: {exc}") from exc
            rejected.append(("", "", "donor-file-skipped", rel.as_posix(), f"{label}{exc}"))
            continue
        for key, entry in items:
            entry.source = label + entry.source
            if key in ambiguous:
                continue
            if key in entries:
                if rejected is None:
                    raise ValueError(f"{root.name}: duplicate {key}: {entries[key].source}, {entry.source}")
                ambiguous.add(key)
                rejected.append((key, "", "donor-duplicate", entries.pop(key).source, entry.source))
                continue
            entries[key] = entry
    return entries


def render(key, fields):
    value = fields.get("", "")
    lines = [f"{key} =" + (" " if value and not value.startswith("\n") else "") + value]
    for attr, value in fields.items():
        if attr:
            lines.append(f"    .{attr} =" + ("" if value.startswith("\n") else " ") + value)
    return "\n".join(lines)


def audit_references(entries):
    """Direct { ent-ID } and { ent-ID.attr } references only, not a Fluent runtime."""
    graph = TopologicalSorter()
    for key, entry in entries.items():
        for attr, text in entry.fields.items():
            links = ENTITY_REF.findall(text)
            for target, field in links:
                if target not in entries or field not in entries[target].fields:
                    missing = target + ("." + field if field else "")
                    yield key, attr, "broken-reference", entry.source, missing
            if links:
                graph.add((key, attr), *links)
    try:
        graph.prepare()
    except CycleError as exc:
        cycle = exc.args[1]
        path = " -> ".join(k + ("." + a if a else "") for k, a in cycle)
        key, attr = cycle[0]
        yield key, attr, "reference-cycle", entries[key].source, path


def merge(reference, current, donors):
    known = {(key, attr) for index in (reference, current)
             for key, entry in index.items() for attr in entry.fields}
    draft, rows = {}, []
    for key, original in reference.items():
        existing = current.get(key)
        selected = dict(existing.fields) if existing else {}
        target = original.path
        for attr, value in original.fields.items():
            source = original.source
            if attr in selected:
                source = existing.source
                status = "current"
                if set(VARIABLE.findall(value)) != set(VARIABLE.findall(selected[attr])):
                    status = "current-review"
            else:
                selected[attr] = value
                status = "missing"
                for donor in donors:
                    entry = donor.get(key)
                    if not entry or attr not in entry.fields:
                        continue
                    candidate = entry.fields[attr]
                    source = entry.source
                    if (set(VARIABLE.findall(value)) != set(VARIABLE.findall(candidate))
                            or any(link not in known or link == (key, attr)
                                   for link in ENTITY_REF.findall(candidate))):
                        status = "donor-rejected"
                        continue
                    selected[attr] = candidate
                    status = "donor-review"
                    break
            rows.append((key, attr, status, original.source, source))
        draft[key] = Entry(target, selected, existing.source if existing else original.source)
    for key, entry in current.items():
        if key not in reference:
            draft[key] = entry
        for attr in entry.fields:
            if key not in reference or attr not in reference[key].fields:
                rows.append((key, attr, "ru-only", "", entry.source))
    rows.extend(audit_references(draft))
    return draft, rows
