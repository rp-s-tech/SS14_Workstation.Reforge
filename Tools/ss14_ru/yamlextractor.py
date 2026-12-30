"""Local port of SS14_Workstation/Tools/ss14_ru/yamlextractor.py."""
from collections import deque
from dataclasses import dataclass
from graphlib import TopologicalSorter
from pathlib import Path
import re

import yaml


@dataclass
class Entity:
    key: str
    parents: list[str]
    fields: dict[str, str]
    path: Path
    line: int


def mapping(node):
    if not isinstance(node, yaml.MappingNode):
        raise ValueError(f"Expected YAML mapping at line {node.start_mark.line + 1}")
    return {key.value: value for key, value in node.value}


def variant(node, index):
    if node.tag != "!type:CreateVariants":
        return node
    data = mapping(node)
    return (data.get("values") or data["sequences"]).value[index]


def scalar(node):
    if not isinstance(node, yaml.ScalarNode):
        raise ValueError(f"Expected YAML scalar at line {node.start_mark.line + 1}")
    return node.value


def read_entities(root):
    entities = {}
    loader = getattr(yaml, "CBaseLoader", yaml.BaseLoader)
    for path in sorted(root.rglob("*.yml")):
        if path.name.startswith("."):
            continue
        rel = path.relative_to(root)
        for doc in yaml.compose_all(path.read_bytes(), Loader=loader):
            if not doc:
                continue
            if not isinstance(doc, yaml.SequenceNode):
                raise ValueError(f"{rel}: expected a sequence of prototypes")
            for row in doc.value:
                data = mapping(row)
                if scalar(data["type"]) != "entity":
                    continue
                line = row.start_mark.line + 1
                if data["type"].tag.startswith("!Partial"):
                    raise ValueError(f"{rel}:{line}: resolve partial entities before extracting")
                identity = data["id"]
                if identity.tag == "!type:CreateVariants":
                    ids = mapping(identity)["values"].value
                else:
                    ids = [identity]
                for i, node in enumerate(ids):
                    eid = scalar(node)
                    if eid in entities:
                        raise ValueError(f"{rel}:{line}: duplicate entity {eid} in {entities[eid].path}")
                    key = f"ent-{eid}"
                    if "localizationId" in data:
                        key = scalar(variant(data["localizationId"], i))
                    if not re.fullmatch(r"[A-Za-z][A-Za-z0-9_-]*", key):
                        raise ValueError(f"{rel}:{line}: invalid Fluent identifier {key!r}")
                    parents = []
                    parent_node = data.get("parent", data.get("parents"))
                    if parent_node is not None:
                        parent = variant(parent_node, i)
                        parents = ([scalar(variant(p, i)) for p in parent.value]
                                   if isinstance(parent, yaml.SequenceNode) else [scalar(parent)])
                    fields = {}
                    for attr, source in [("", "name"), ("desc", "description"), ("suffix", "suffix")]:
                        if source == "description" and source not in data:
                            source = "desc"
                        if source in data:
                            fields[attr] = scalar(variant(data[source], i))
                    entities[eid] = Entity(key, parents, fields, rel, line)
    return entities


def literal(value):
    """Treat YAML text as text, even when it contains Fluent delimiters."""
    lines = []
    for line in value.split("\n"):
        if (not line or line != line.strip() or line.startswith((".", "[", "*["))
                or "{" in line or "}" in line):
            line = '{ "' + line.replace("\\", "\\\\").replace('"', '\\"') + '" }'
        lines.append(line)
    return "\n        ".join(lines)


def prototype_path(path):
    """Keep translated entity files separate from the upstream FTL catalog."""
    return Path("prototypes") / path.with_suffix(".ftl").as_posix().lower()


def templates(entities):
    """Find each field separately, including multi-parent and inherited names."""
    graph = TopologicalSorter()
    for eid, entity in entities.items():
        for parent in entity.parents:
            if parent not in entities:
                raise ValueError(f"{entity.path}:{entity.line}: unknown parent {parent}")
        graph.add(eid, *entity.parents)
    graph.prepare()  # Reject cycles even if all translated fields are local.
    for eid, entity in entities.items():
        fields = {}
        queue = deque([eid])
        seen = set()
        while queue and len(fields) < 3:
            current = queue.popleft()
            if current in seen:
                continue
            seen.add(current)
            src = entities[current]
            for attr, value in src.fields.items():
                if attr in fields:
                    continue
                if src.key == entity.key:
                    fields[attr] = literal(value)
                else:
                    ref = src.key + ("." + attr if attr else "")
                    fields[attr] = "{ " + ref + " }"
            queue.extend(src.parents)
        if fields:
            target = prototype_path(entity.path)
            yield entity.key, fields, target, f"{entity.path.as_posix()}:{entity.line}"
