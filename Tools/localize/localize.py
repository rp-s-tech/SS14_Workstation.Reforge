#!/usr/bin/env python3
"""Extract untranslated Content and Robust FTL fields for manual review.

Adapted from metalsage's Corvax Tools/localize (see LICENSE.TXT).
The workspace is input only. Output is a JSONL queue, never a resource merge.
"""

import argparse
import json
import re
import sys
from collections import Counter, defaultdict
from dataclasses import dataclass
from pathlib import Path


EN = Path("Resources/Locale/en-US")
RU = Path("Resources/Locale/ru-RU")
SOURCES = ((EN, RU), (Path("RobustToolbox") / EN, RU / "robust-toolbox"))
SS220 = "SS14_SS220"
OVERLAY = Path("Resources/Locale/ru-RU-220")
DONORS = ("SS14_Workstation", SS220, "SS14_Corvax", "SS14_CorvaxGoob")
HEADER = re.compile(r"^(-?[a-zA-Z][a-zA-Z0-9_-]*|[ \t]+\.[a-zA-Z][a-zA-Z0-9_-]*)[ \t]*=[ \t]*(.*)$")
VARIABLE = re.compile(r"\$[a-zA-Z][a-zA-Z0-9_-]*")


@dataclass(frozen=True)
class Field:
    text: str
    path: Path
    line: int

    def location(self):
        return f"{self.path.as_posix()}:{self.line}"


def fields(root: Path, path: Path):
    """Keep SS14's multiline selectors and named arguments, including column-zero braces."""
    relative = path.relative_to(root)
    message = key = None
    lines = []
    start = 0
    with path.open(encoding="utf-8-sig") as stream:
        for number, line in enumerate(stream, 1):
            line = line.rstrip("\n")
            match = HEADER.match(line)
            if not match and not line.lstrip().startswith("#"):
                if key:
                    lines.append(line)
                continue
            if key:
                yield message, key, Field("\n".join(lines).strip(), relative, start)
            if not match:
                message = key = None
                continue
            name, value = match.groups()
            name = name.strip()
            if name.startswith("."):
                if not message:
                    raise ValueError(f"{path}:{number}: атрибут без сообщения")
                key = message + name
            else:
                message = key = name
            lines = [value]
            start = number
    if key:
        yield message, key, Field("\n".join(lines).strip(), relative, start)


def index(root: Path, directory: Path, wanted=None):
    by_key = defaultdict(list)
    for path in sorted((root / directory).rglob("*.ftl")):
        if not path.is_file():
            continue
        for message, key, field in fields(root, path):
            if wanted is None or message in wanted:
                by_key[key].append(field)
    return by_key


def english(root: Path):
    entries = {}
    for directory, target in SOURCES:
        catalog = index(root, directory)
        if not catalog:
            raise ValueError(f"Нет исходных сообщений в {root / directory}")
        for key, values in catalog.items():
            if key in entries or len(values) != 1:
                raise ValueError(f"Повтор английского ключа {key} в {root}")
            field = values[0]
            entries[key] = field, target / field.path.relative_to(directory)
    return entries


def donor_catalog(root, wanted=None):
    ru = index(root, RU, wanted)
    if root.name == SS220:
        # The fork selects ru-RU-220 before ru-RU. Keep each message and its
        # attributes in a single bundle, as in LocalizationManager.TryGetMessage.
        overrides = index(root, OVERLAY, wanted)
        ru = {key: values for key, values in ru.items() if key.split(".", 1)[0] not in overrides}
        ru.update(overrides)
    en = index(root, EN, wanted)
    for key, values in index(root, Path("RobustToolbox") / EN, wanted).items():
        en[key].extend(values)
    return ru, en


def compare_style(queue, source, translations, ss220):
    if not translations:
        return
    ru, en = donor_catalog(ss220, translations)
    if not ru:
        print(f"Нет общих русских сообщений для сравнения с {ss220}", file=sys.stderr)
        return
    for key in sorted(ru.keys() & translations.keys()):
        message = key.split(".", 1)[0]
        if any(len(catalog[k]) != 1 for catalog in (ru, translations) for k in (message, key)):
            continue
        current = translations[key][0]
        reference = ru[key][0]
        if not current.text or not reference.text or current.text == reference.text:
            continue
        original = source[key][0] if key in source else None
        if original is None or len(en.get(key, ())) != 1:
            status = "unverified"
        elif en[key][0].text == original.text:
            status = "same"
        else:
            status = "changed"
        if key not in queue:
            queue[key] = {
                "key": key,
                "reason": "ss220_style",
                "english": original.text if original else None,
                "source": original.location() if original else None,
                "target": current.path.as_posix(),
                "current": current.text,
                "suggestion": None,
                "skipped": {},
            }
        queue[key]["ss220"] = {
            "location": reference.location(),
            "text": reference.text,
            "current_location": current.location(),
            "english_match": status,
            "same_variables": set(VARIABLE.findall(current.text)) == set(VARIABLE.findall(reference.text)),
        }


def extract(root: Path, previous: Path | None, copies: bool, compare_ss220: Path | None = None):
    source = english(root)
    old = english(previous) if previous else {}
    translations = index(root, RU, None if compare_ss220 else source)
    queue = {}
    for key, (field, destination) in sorted(source.items()):
        if not field.text:
            continue  # An FTL message can consist exclusively of attributes.
        message = key.split(".", 1)[0]
        existing = translations.get(key, [])
        owner = translations.get(message, [])
        if len(owner) > 1 or len(existing) > 1:
            raise ValueError(f"Неоднозначный перевод {key} в {root / RU}")
        current = existing[0].text if existing else None
        if not current:
            reason = "missing"
        elif key in old and old[key][0].text != field.text:
            reason = "source_changed"
        elif existing[0].path.as_posix() != destination.as_posix():
            reason = "wrong_path"
        elif copies and field.text == current:
            reason = "same_as_english"
        else:
            continue
        queue[key] = {
            "key": key,
            "reason": reason,
            "english": field.text,
            "source": field.location(),
            "target": destination.as_posix(),
            "current": current,
            "suggestion": None,
            "skipped": {},
        }
        if owner:
            queue[key]["current_location"] = owner[0].location()
        if reason == "source_changed":
            queue[key]["previous_english"] = old[key][0].text
    if compare_ss220:
        compare_style(queue, source, translations, compare_ss220)
    return queue


def suggest(queue, donors):
    pending = {key for key, row in queue.items() if row["reason"] not in {"ss220_style", "wrong_path"}}
    for root in donors:
        if not pending:
            return
        wanted = {key.split(".", 1)[0] for key in pending}
        ru, en = donor_catalog(root, wanted)
        for key in sorted(pending):
            if key not in ru:
                continue
            row = queue[key]
            message = key.split(".", 1)[0]
            original = en.get(key, [])
            if len(ru[message]) != 1 or len(ru[key]) != 1 or len(original) > 1:
                row["skipped"][root.name] = "duplicate"
            elif not original or original[0].text != row["english"]:
                row["skipped"][root.name] = "different_or_missing_source"
            else:
                candidate = ru[key][0]
                if not candidate.text or candidate.text == row["english"]:
                    row["skipped"][root.name] = "empty_or_english"
                elif set(VARIABLE.findall(candidate.text)) != set(VARIABLE.findall(row["english"])):
                    row["skipped"][root.name] = "variables"
                else:
                    row["suggestion"] = {
                        "donor": root.name,
                        "location": candidate.location(),
                        "text": candidate.text,
                    }
                    pending.remove(key)


def main(argv=None):
    parser = argparse.ArgumentParser(description="Собрать очередь полей FTL без изменения переводов.")
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--previous", type=Path, help="Старая копия проекта для сравнения английских полей")
    parser.add_argument("--donors", type=Path, help="Общая папка репозиториев перевода, по умолчанию соседние с проектом")
    parser.add_argument("--compare-ss220", action="store_true", help="Сопоставить существующие формулировки с SS220")
    parser.add_argument("--include-source-copies", action="store_true", help="Также вывести поля, совпадающие с en-US")
    parser.add_argument("--output", type=Path, help="Новый файл .jsonl, по умолчанию stdout")
    parser.add_argument("--check", action="store_true", help="Вернуть код 1 при непустой очереди")
    args = parser.parse_args(argv)
    root = args.root.resolve()
    donor_dir = args.donors or root.parent
    donors = []
    for name in DONORS:
        donor = donor_dir / name
        if (donor / RU).is_dir() or (name == SS220 and (donor / OVERLAY).is_dir()):
            donors.append(donor)
        elif name == SS220 and args.compare_ss220:
            parser.error(f"Для сравнения нужна локализация {donor}")
        else:
            print(f"Пропущен отсутствующий источник {name}", file=sys.stderr)
    try:
        queue = extract(root, args.previous, args.include_source_copies,
                        donor_dir / SS220 if args.compare_ss220 else None)
        suggest(queue, donors)
        if args.output:
            path = args.output.resolve()
            if path.suffix.lower() != ".jsonl" or any(p.lower() == "resources" for p in path.parts):
                raise ValueError("Для отчёта нужен новый файл .jsonl вне Resources")
            with path.open("x", encoding="utf-8", newline="\n") as stream:
                for row in queue.values():
                    print(json.dumps(row, ensure_ascii=False), file=stream)
        else:
            for row in queue.values():
                print(json.dumps(row, ensure_ascii=True))
    except (OSError, ValueError) as error:
        parser.error(str(error))
    counts = Counter(row["reason"] for row in queue.values())
    matched = sum(row["suggestion"] is not None for row in queue.values())
    print(f"Полей: {len(queue)}, с вариантом: {matched}. {dict(counts)}", file=sys.stderr)
    return int(args.check and bool(queue))


if __name__ == "__main__":
    sys.exit(main())
