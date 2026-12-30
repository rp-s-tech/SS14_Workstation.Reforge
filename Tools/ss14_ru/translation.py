"""Offline SS14 locale audit and export. Never edit project resources."""
import argparse
from collections import Counter, defaultdict
import csv
from pathlib import Path
import sys

import yaml

from keyfinder import Entry, catalog, merge, parse, render
from yamlextractor import read_entities, templates

PROJECT = Path(__file__).resolve().parents[2]


def write_locale(root, entries):
    files = defaultdict(list)
    for key, entry in entries.items():
        files[entry.path].append(render(key, entry.fields))
    for relative, messages in files.items():
        text = "\n\n".join(messages) + "\n"
        # Ensure lexical boundaries/attributes survive a round trip.
        parsed = list(parse(text, relative))
        if (len(parsed) != len(messages)
                or any(entries[k].fields != entry.fields for k, entry in parsed)):
            raise ValueError(f"Round trip failed for {relative}")
        path = root / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        with path.open("x", encoding="utf-8", newline="\n") as out:
            out.write(text)


def write_missing(path, draft, rows):
    """SS220-style review file with whole messages, including translated attributes."""
    pending = {"missing", "donor-review", "donor-rejected", "current-review", "broken-reference",
               "reference-cycle"}
    tasks = defaultdict(list)
    for key, attr, status, _, _ in rows:
        if status in pending:
            tasks[key].append(f"{attr or 'value'}: {status}")
    with path.open("x", encoding="utf-8", newline="\n") as out:
        for key, reasons in tasks.items():
            entry = draft[key]
            out.write(f"## --- FILE: {entry.path.as_posix()} ---\n")
            out.write("# " + ", ".join(reasons) + "\n")
            out.write(render(key, entry.fields) + "\n\n")


def donor_locale(path):
    if path.is_file() and path.suffix.lower() == ".ftl":
        return path, path.name
    if (path / "Resources").is_dir():
        return path / "Resources/Locale/ru-RU", path.name
    if path.name == "ru-RU" and path.parent.name == "Locale":
        return path, path.parents[2].name
    return path, path.name


def run(project, donor=None, output=None, *, entities_only=False):
    project = project.resolve()
    resources = project / "Resources"
    donors = [donor] if isinstance(donor, Path) else (donor or [])
    if not (project / "SpaceStation14.slnx").is_file() or not (resources / "Prototypes").is_dir():
        raise ValueError("Expected SpaceStation14.slnx and Resources/Prototypes in --project")
    if output:
        output = output.resolve()
        protected = [project, PROJECT, resources.resolve()]
        for path in donors:
            locale, _ = donor_locale(path)
            protected.extend((path.resolve(), locale.resolve()))
        if output.exists() or any(output.is_relative_to(path) for path in protected):
            raise ValueError("--output must be a new directory outside the project and donor")

    reference = catalog(resources / "Locale/en-US")
    current = catalog(resources / "Locale/ru-RU", optional=True)
    rejected = []
    imported = []
    for donor_path in donors:
        directory, label = donor_locale(donor_path.resolve())
        entries = catalog(directory, rejected=rejected, label=label + "/")
        overlay = directory.with_name("ru-RU-220")
        if label == "SS14_SS220" and overlay.is_dir():
            entries.update(catalog(overlay, rejected=rejected, label=label + "/ru-RU-220/"))
        imported.append(entries)
    entities = read_entities(resources / "Prototypes")
    generated = {}
    for key, fields, path, source in templates(entities):
        entry = generated.get(key)
        if entry and entry.fields != fields:
            raise ValueError(f"Conflicting localizationId {key}: {entry.source}, {source}")
        generated[key] = Entry(path, fields, source)
        if key in reference:
            for attr, value in fields.items():
                reference[key].fields.setdefault(attr, value)
        else:
            reference[key] = generated[key]

    if entities_only:
        def restrict(index):
            return {k: v for k, v in index.items() if k.startswith("ent-") or k in generated}
        reference, current = restrict(reference), restrict(current)
        rejected = [row for row in rejected if not row[0] or row[0] in reference]
    for row in rejected:
        print(f"{row[2]}: {row[3]}, {row[4]}", file=sys.stderr)
    if not reference or not entities:
        raise ValueError("Empty input, check Resources")
    draft, rows = merge(reference, current, imported)
    rows.extend(rejected)
    counts = Counter(row[2] for row in rows)
    print(f"entities={len(entities)} templates={len(generated)} reference={len(reference)} ru={len(current)}")
    print(" ".join(f"{status}={count}" for status, count in sorted(counts.items())))
    if output:
        output.mkdir(parents=True, exist_ok=False)
        write_locale(output / "en-US", reference)
        write_locale(output / "ru-RU", draft)
        write_missing(output / "missing.ftl", draft, rows)
        with (output / "review.tsv").open("x", encoding="utf-8", newline="") as stream:
            writer = csv.writer(stream, delimiter="\t", lineterminator="\n")
            writer.writerow(("key", "attribute", "status", "reference", "source"))
            writer.writerows(rows)
        print(f"Draft for review: {output}")
    return counts


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=PROJECT, help="SS14 checkout, defaults to this script's tree")
    parser.add_argument("--donor", type=Path, action="append",
                        help="Checkout, ru-RU directory or FTL file. Repeat in order of preference.")
    parser.add_argument("--workspace-donors", action="store_true",
                        help="Use nearby Workstation, SS220, Corvax and CorvaxGoob checkouts in that order.")
    parser.add_argument("--entities-only", action="store_true", help="Limit output and checks to entity keys")
    parser.add_argument("--output", type=Path, help="New external directory for drafts and review.tsv")
    parser.add_argument("--check", action="store_true", help="Exit 1 if any reference field requires review")
    args = parser.parse_args()
    if args.workspace_donors:
        if args.donor:
            parser.error("Choose either --workspace-donors or an explicit --donor list")
        base = args.project.resolve().parent
        names = ("SS14_Workstation", "SS14_SS220", "SS14_Corvax", "SS14_CorvaxGoob")
        args.donor = [base / name for name in names if (base / name / "Resources/Locale/ru-RU").is_dir()]
        if not args.donor:
            parser.error("No workspace donors found")
    try:
        counts = run(args.project, args.donor, args.output, entities_only=args.entities_only)
    except (ValueError, OSError, yaml.YAMLError, KeyError, IndexError) as error:
        print(f"ss14_ru: {error}", file=sys.stderr)
        return 2
    return int(args.check and any(status not in {"current", "ru-only"} for status in counts))


if __name__ == "__main__":
    sys.exit(main())
