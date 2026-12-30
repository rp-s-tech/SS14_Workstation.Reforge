#!/usr/bin/env python3
"""Offline Fluent checks for one SS14 locale. Run from any working directory.

    python Tools/locale_check.py --locale ru-RU --require-complete
    python Tools/locale_check.py --json --limit 0

Requires fluent.syntax (tested with fluent 0.10.0). Reads the content and
RobustToolbox locale trees, including engine translations shipped with content.
Does not execute C#, evaluate dynamic LOC($id), or load uploaded resources.
"""

import argparse
import json
import re
import sys
from bisect import bisect_left
from collections import Counter
from dataclasses import dataclass, field
from pathlib import Path

try:
    from fluent.syntax import FluentParser, ast
except ImportError:
    sys.exit("Missing Python module fluent.syntax (tested with fluent 0.10.0)")


class RobustParser(FluentParser):
    def get_literal(self, ps):
        # Linguini accepts e.g. {-air-alarm-state-name(state: $state)}.
        # Keep the variable in the syntax tree instead of quoting the argument.
        if ps.current_char == "$":
            return self.get_inline_expression(ps)
        return super().get_literal(ps)


@dataclass
class Pattern:
    location: str
    variables: set[str] = field(default_factory=set)
    references: set[str] = field(default_factory=set)
    loc_calls: set[str] = field(default_factory=set)


def key_of(node):
    prefix = "-" if isinstance(node, (ast.Term, ast.TermReference)) else ""
    return prefix + node.id.name


def inspect_node(node, pattern, error):
    """Walk both fluent 0.10's AttributeExpression and modern reference nodes."""
    if isinstance(node, list):
        for child in node:
            inspect_node(child, pattern, error)
        return
    if not isinstance(node, ast.SyntaxNode):
        return
    if isinstance(node, ast.VariableReference):
        pattern.variables.add(node.id.name)
        return
    if isinstance(node, (ast.TextElement, ast.Identifier)):
        return
    if type(node).__name__ == "AttributeExpression":
        pattern.references.add(f"{key_of(node.ref)}.{node.name.name}")
        return
    if isinstance(node, (ast.MessageReference, ast.TermReference)):
        attr = getattr(node, "attribute", None)
        pattern.references.add(key_of(node) + ("." + attr.name if attr else ""))
    # ContentLocalizationManager.FormatLoc forwards named arguments only.
    # LOC("id") thus has a different scope from a plain { id } reference.
    callee = getattr(node, "callee", node)
    arguments = getattr(node, "arguments", node)
    if isinstance(callee, ast.FunctionReference) and hasattr(arguments, "positional"):
        arity = {"RU-PLURAL": (4, 5), "MANY": (2,), "MAKEPLURAL": (1,)}
        name = callee.id.name
        if name in arity and len(arguments.positional) not in arity[name]:
            error("function-arity", pattern.location,
                  f"{name} expects {arity[name]}, got {len(arguments.positional)}")
    if isinstance(callee, ast.FunctionReference) and callee.id.name == "LOC":
        args = getattr(getattr(node, "arguments", node), "positional", [])
        if args and isinstance(args[0], ast.StringLiteral):
            pattern.loc_calls.add(args[0].value)
    if isinstance(node, ast.SelectExpression):
        seen = set()
        for variant in node.variants:
            k = variant.key
            name = k.name if isinstance(k, ast.Identifier) else k.value
            if name in seen:
                error("duplicate-variant", pattern.location, f"[{name}]")
            seen.add(name)
    # Function identifiers (e.g. THE, ION-WHO, GENDER) are not message IDs.
    # Traverse their arguments, including nested calls and selectors.
    for child in vars(node).values():
        inspect_node(child, pattern, error)


def load_bundle(root, locale, error, *, engine=True):
    parser = RobustParser()
    folders = [root / "Resources/Locale" / locale]
    if engine:
        folders.append(root / "RobustToolbox/Resources/Locale" / locale)
    files = sorted(path for folder in folders for path in folder.rglob("*")
                   if path.suffix.lower() == ".ftl" and path.is_file())
    if not files:
        raise ValueError(f"No .ftl files found for {locale} under {root}")

    messages = {}
    patterns = {}
    for path in files:
        filename = path.relative_to(root).as_posix()
        try:
            text = path.read_text(encoding="utf-8-sig")
        except UnicodeDecodeError as exc:
            error("encoding", filename, str(exc))
            continue
        # Compact comments like '#UI' occur in SS14. Insert the separator
        # in memory only, retaining the original line numbers for diagnostics.
        text = re.sub(r"^(#{1,3})(?=[^# \n])", r"\1 ", text, flags=re.MULTILINE)
        newlines = [m.start() for m in re.finditer("\n", text)]

        def at(offset):
            return f"{filename}:{bisect_left(newlines, offset) + 1}"

        for match in re.finditer(r"^(?:<<<<<<< |=======\s*$|>>>>>>> )|[\x00\ufffd]", text, re.M):
            error("corrupt-text", at(match.start()), "conflict marker or invalid character")
        # Indented IDs are parsed as part of the preceding translation. Require
        # a hyphen to avoid treating ordinary tables ("Strength = 10") as IDs.
        for match in re.finditer(r"^[ \t]+(-?[A-Za-z][\w-]*-[\w-]+)[ \t]*=", text, re.M | re.ASCII):
            error("indented-id", at(match.start()), match.group(1))

        for entry in parser.parse(text).body:
            if isinstance(entry, ast.Junk):
                for annotation in entry.annotations:
                    error("junk", at(annotation.span.start), f"{annotation.code} {annotation.message}")
                continue
            if not isinstance(entry, (ast.Message, ast.Term)):
                continue
            key = key_of(entry)
            here = at(entry.id.span.start)
            if key in messages:
                error("duplicate-id", here, f"{key} first defined at {messages[key]}")
            else:
                messages[key] = here
            parts = [(key, entry)] if entry.value else []
            parts.extend((key + "." + a.id.name, a) for a in entry.attributes)
            for name, part in parts:
                if name in patterns:
                    if part is not entry:
                        error("duplicate-attribute", at(part.id.span.start),
                              f"{name} first defined at {patterns[name].location}")
                    continue
                pattern = Pattern(at(part.id.span.start))
                inspect_node(part.value, pattern, error)
                patterns[name] = pattern
    if not patterns:
        error("empty-locale", locale, "No translatable messages or attributes")
    return len(files), len(messages), patterns


def resolve(patterns, issue):
    """Resolve references within this culture. Term arguments have local scope."""
    done = set()
    stack = []

    def visit(name):
        if name in done:
            return
        pattern = patterns[name]
        stack.append(name)
        for ref in sorted(pattern.references | pattern.loc_calls):
            if ref not in patterns:
                issue("unresolved-reference", pattern.location, f"{name} -> {ref}")
            elif ref in stack:
                cycle = stack[stack.index(ref):] + [ref]
                issue("reference-cycle", pattern.location, " -> ".join(cycle))
            else:
                visit(ref)
                if ref in pattern.references and not ref.startswith("-"):
                    pattern.variables.update(patterns[ref].variables)
        stack.pop()
        done.add(name)

    for name in patterns:
        visit(name)


def main():
    cli = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    cli.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1],
                     help="SS14 checkout containing Resources/Locale")
    cli.add_argument("--locale", default="ru-RU", help="target culture (default: ru-RU)")
    cli.add_argument("--content-only", action="store_true", help="exclude the engine on both sides")
    cli.add_argument("--require-complete", action="store_true", help="fail on missing translations")
    cli.add_argument("--strict-variables", action="store_true", help="fail also on dropped variables")
    cli.add_argument("--json", action="store_true", help="emit a JSON report to stdout")
    cli.add_argument("--limit", type=int, default=30, help="maximum diagnostics to display (0: all)")
    args = cli.parse_args()
    if args.limit < 0 or not re.fullmatch(r"[a-zA-Z0-9]+(?:-[a-zA-Z0-9]+)*", args.locale):
        cli.error("Expected a culture name and a non-negative --limit")
    if not args.content_only and not (args.root / "RobustToolbox/Resources/Locale/en-US").is_dir():
        cli.error("Missing RobustToolbox locale tree. Initialize the submodule or pass --content-only.")

    errors, warnings = [], []

    def error(code, location, detail):
        errors.append(dict(code=code, location=location, detail=detail))

    def warn(code, location, detail):
        warnings.append(dict(code=code, location=location, detail=detail))

    def read(locale):
        return load_bundle(args.root, locale, error, engine=not args.content_only)

    try:
        ref_files, ref_ids, reference = read("en-US")
        if args.locale == "en-US":
            files, ids, target = ref_files, ref_ids, reference
        else:
            files, ids, target = read(args.locale)
    except (ValueError, OSError) as exc:
        cli.error(str(exc))
    # Report inherited English defects separately. A broken reference copied
    # into the target still fails, even when it also occurs in the source.
    if target is not reference:
        resolve(reference, warn)
    resolve(target, error)
    common = reference.keys() & target.keys()
    for name in sorted(reference.keys() - common):
        report = error if args.require_complete else warn
        report("missing", reference[name].location, f"{args.locale} needs {name}")
    for name in sorted(common):
        source, translated = reference[name], target[name]
        for var in sorted(translated.variables - source.variables):
            # Some source strings use {name} where C# supplies $name.
            repaired = var in source.references and var not in reference
            report = warn if repaired else error
            report("possible-source-fix" if repaired else "extra-variable",
                   translated.location, f"{name} ${var} (see {source.location})")
        for var in sorted(source.variables - translated.variables):
            report = error if args.strict_variables else warn
            report("dropped-variable", translated.location, f"{name} ${var} (see {source.location})")

    summary = dict(locale=args.locale, files=files, ids=ids, patterns=len(target),
                   reference_files=ref_files, reference_ids=ref_ids, reference_patterns=len(reference),
                   matched=len(common), missing=len(reference) - len(common), additional=len(target) - len(common),
                   errors=len(errors), warnings=len(warnings))
    findings = [dict(level=level, **item) for level, items in (("error", errors), ("warning", warnings))
                for item in items]
    shown = findings[:args.limit] if args.limit else findings
    counts = Counter(item["code"] for item in findings)
    if args.json:
        print(json.dumps(dict(summary=summary, counts=counts, findings=shown), indent=2))
    else:
        for item in shown:
            print("{location}: {level} {code}: {detail}".format(**item))
        if len(findings) > len(shown):
            print(f"{len(findings) - len(shown)} more findings. Use --limit 0 for all.")
        if counts:
            print(" ".join(f"{key}={value}" for key, value in sorted(counts.items())))
        print(" ".join(f"{key}={value}" for key, value in summary.items()))
    return int(bool(errors))


if __name__ == "__main__":
    sys.exit(main())
