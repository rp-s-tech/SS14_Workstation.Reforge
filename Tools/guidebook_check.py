#!/usr/bin/env python3
"""Compare Russian ServerInfo guide pages with local Git HEAD. Requires PyYAML.

Read-only static check, not a replacement for GuideEntryPrototypeTests. These
documents use DocumentParsingManager's pseudo-XAML, including literal '&',
backslash escapes, RichText and single tags without an XML-style closing tag.

    python Tools/guidebook_check.py --compare
    python Tools/guidebook_check.py --compare --json

The optional audit reads sibling checkouts on disk. A matching path or guide
ID is a lead, not evidence that pages are interchangeable or share an author.
Each page can have several matches if an ID moved but the old path remains.
Similarity counts consecutive triples of case-folded visible words, including
captions and link labels. It ignores punctuation, markup and whitespace. For
fewer than three words only exact matches score, empty pages have no score.
"""
import argparse
import hashlib
import io
import json
import os
import re
import subprocess
import sys
from collections import Counter, defaultdict
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[1]
INFO = ROOT / 'Resources/ServerInfo'
DONORS = ('SS14_SS220', 'SS14_Corvax')
ATTR = r'(\w+)="((?:\\.|[^"\\])*)"'
TAG = re.compile(r'<(/?)(\w+)((?:\s+' + ATTR + r')*)\s*(/?)>')
LINK = re.compile(r'\[textlink="((?:\\.|[^"\\])*)"\s+link="([^"]+)"\s*/?\]')
TOKEN = re.compile(r'<!--.*?-->|\\.|<(?:[^<">]|"(?:\\.|[^"\\])*")*>|'
                   r'\[(?:[^\[\]"\n]|"(?:\\.|[^"\\])*")*\]|[<\[]', re.S)
TARGETS = {
    'GuideEntityEmbed': ('Entity', 'entity'),
    'GuideReagentEmbed': ('Reagent', 'reagent'),
    'GuideReagentGroupEmbed': ('Group', 'reagent.group'),
    'GuideMicrowaveGroupEmbed': ('Group', 'microwaveMealRecipe.group'),
    'GuideTechDisciplineEmbed': ('Discipline', 'technology.discipline'),
}


def git(*args, data=None, cwd=ROOT):
    return subprocess.run(['git', *args], cwd=cwd, input=data, check=True,
                          env=dict(os.environ, GIT_NO_LAZY_FETCH='1', GIT_OPTIONAL_LOCKS='0'),
                          stdout=subprocess.PIPE).stdout


def originals():
    head = git('rev-parse', 'HEAD').strip().decode()
    files = git('ls-tree', '-r', '-z', '--name-only', head, '--', 'Resources/ServerInfo')
    names = [name for name in files.decode().split('\0') if name.endswith('.xml')]
    requests = ''.join(f'{head}:{name}\n' for name in names).encode()
    stream = io.BytesIO(git('cat-file', '--batch', data=requests))
    pages = {}
    for name in names:
        _, kind, size = stream.readline().split()
        if kind != b'blob':
            raise ValueError(f'Expected a file at {name}')
        pages[name] = stream.read(int(size)).decode('utf-8-sig').replace('\r\n', '\n')
        stream.read(1)
    if not pages:
        raise ValueError('HEAD contains no guide pages')
    return head, pages


def prototypes(paths, errors, guides):
    # Compose nodes only. SS14 custom tags must not execute constructors.
    ids = defaultdict(set)
    # Default [DataField] values in ReagentPrototype and MicrowaveMealRecipePrototype.
    defaults = {'reagent': 'Unknown', 'microwaveMealRecipe': 'Other'}
    children = []
    loader = getattr(yaml, 'CBaseLoader', yaml.BaseLoader)
    for path in sorted((ROOT / 'Resources/Prototypes').rglob('*.yml')):
        raw = path.read_bytes()
        for doc in yaml.compose_all(raw, Loader=loader):
            if not isinstance(doc, yaml.SequenceNode):
                continue
            for entry in doc.value:
                fields = {k.value: v for k, v in entry.value}
                kind = fields['type'].value
                ident = fields['id']
                if ident.tag == '!type:CreateVariants':
                    ids[kind].update(n.value for k, v in ident.value if k.value == 'values' for n in v.value)
                    continue
                if kind == 'guideEntry':
                    key = 'Resources' + fields['text'].value
                    guides[key].add(ident.value)
                    if 'children' in fields:
                        children.extend((path, v) for v in fields['children'].value)
                    if key not in paths or ident.value in ids[kind]:
                        errors.append(f'{path.relative_to(ROOT)}:{entry.start_mark.line + 1} '
                                      f'missing document or duplicate guide ID: {ident.value} → {key}')
                ids[kind].add(ident.value)
                if kind in defaults and 'group' not in fields:
                    ids[kind + '.group'].add(defaults[kind])
                for field in ('group', 'discipline'):
                    if field in fields and isinstance(fields[field], yaml.ScalarNode):
                        ids[f'{kind}.{field}'].add(fields[field].value)
    for path, child in children:
        if child.value not in ids['guideEntry']:
            errors.append(f'{path.relative_to(ROOT)}:{child.start_mark.line + 1} missing guide child {child.value}')
    return ids


def parse(text):
    """Keep control order, references and rich formatting separate from visible text."""
    controls, stack, refs, issues, phrases = [], [], [], [], []
    markup = Counter()
    visible = list(text)
    for match in TOKEN.finditer(text):
        token = match[0]
        line = text.count('\n', 0, match.start()) + 1
        visible[match.start():match.end()] = ['\n' if c == '\n' else ' ' for c in token]
        if token.startswith('<!--'):
            continue
        if tag := TAG.fullmatch(token):
            close, name, args, _, _, single = tag.groups()
            attrs = dict(re.findall(ATTR, args))
            if len(attrs) != len(re.findall(ATTR, args)):
                issues.append((line, f'duplicate attribute on {name}'))
            if not close and name in TARGETS:
                field, kind = TARGETS[name]
                refs.append((line, kind, attrs.get(field, '')))
            if name == 'GuideEntityEmbed' and 'Caption' in attrs:
                phrases.append((line, 'caption', attrs['Caption']))
                attrs['Caption'] = bool(attrs['Caption'].strip())
            controls.append((line, (close + name + single, tuple(sorted(attrs.items())))))
            if close:
                if not stack or stack.pop() != name:
                    issues.append((line, f'unmatched {token}'))
            elif not single:
                stack.append(name)
        elif link := LINK.fullmatch(token):
            refs.append((line, 'guideEntry', link[2]))
            phrases.append((line, 'link', link[1]))
            if not link[1].strip():
                issues.append((line, 'empty link label'))
        elif token.startswith(('<', '[textlink')) or token == '[':
            issues.append((line, f'invalid control or link {token[:100]}'))
        else:
            markup[token] += 1
            if data := re.match(r'\[protodata="([^"]+)"', token):
                refs.append((line, 'entity', data[1]))
    if stack:
        issues.append((1, f'unclosed controls: {stack}'))
    for n, line in enumerate(''.join(visible).split('\n'), 1):
        if prefix := re.match(r'^\s*(#+|-)\s+', line):
            markup[prefix[1]] += 1
        if line.strip():
            phrases.append((n, 'body', ' '.join(line.split())))
    return controls, markup, refs, issues, phrases


def english(text):
    """Review candidates, not a language guarantee. Ignore acronyms and known proper names."""
    text = re.sub(r'\b(?:Space Station 14|SS14|Nanotrasen|NanoTrasen|WizDen|Discord|GitHub|'
                  r'HoS|HoP|CentCom|kPa|MPa|MHz|kW|MW|[A-Z]{2,})\b', ' ', text)
    if not re.search(r'[А-Яа-яЁё]', text):
        return bool(re.search(r'[A-Za-z]{3,}', text))
    return bool(re.search(r'\b[A-Za-z]{2,}(?: +[A-Za-z]{2,}){2,}\b', text))


def describe_markup(before, after):
    """Distinguish layout edits and source typos from lost commands and tags."""
    lost, added = before - after, after - before
    for typo, fix in (('[color]', '[/color]'), ('[/click]', '[/color]'), ('[italic]', '[/italic]')):
        n = min(lost[typo], added[fix])
        lost[typo] -= n
        added[fix] -= n
    # A missing closing tag can coexist with a mistyped one in the source.
    if (before['[italic]'] > before['[/italic]']
            and after['[italic]'] == after['[/italic]']
            and not lost['[italic]'] and not added['[italic]']):
        added['[/italic]'] = 0
    for token in (+lost).keys() | (+added).keys():
        if not re.fullmatch(r'#+|-', token):
            return 'errors'
    return 'format'


def donor_guides(root):
    """Include fork-specific prototypes outside the upstream Guidebook directory."""
    by_id = defaultdict(set)
    for path in sorted((root / 'Resources/Prototypes').rglob('*.yml')):
        raw = path.read_bytes()
        if b'guideEntry' not in raw:
            continue
        for doc in yaml.compose_all(raw, Loader=getattr(yaml, 'CBaseLoader', yaml.BaseLoader)):
            if not isinstance(doc, yaml.SequenceNode):
                continue
            for entry in doc.value:
                fields = {k.value: v for k, v in entry.value}
                if fields.get('type') and fields['type'].value == 'guideEntry' and 'text' in fields:
                    by_id[fields['id'].value].add('Resources/' + fields['text'].value.lstrip('/'))
    return by_id


def visible_words(text):
    # Keep captions and clickable labels in reading order. IDs, keybinds,
    # inline data lookups and all other markup must not inflate similarity.
    def replace(match):
        if link := LINK.fullmatch(match[0]):
            return ' ' + link[1] + ' '
        if tag := TAG.fullmatch(match[0]):
            return ' ' + dict(re.findall(ATTR, tag[3])).get('Caption', '') + ' '
        return ' '
    plain = TOKEN.sub(replace, text)
    return re.findall(r'[^\W_]+', plain.casefold())


def similarity(left, right):
    """Multiset Sørensen–Dice of consecutive word triples, scaled to 0–100."""
    if not left or not right:
        return None
    if min(len(left), len(right)) < 3:
        return 100.0 if left == right else 0.0
    def triples(words):
        return Counter(zip(words, words[1:], words[2:]))
    shared = sum((triples(left) & triples(right)).values())
    return round(200 * shared / (len(left) + len(right) - 4), 2)


def compare_pages(root, local_pages, guides):
    if not (root / '.git').exists() or not (root / 'Resources/ServerInfo').is_dir():
        raise SystemExit(f'Expected a local reference checkout at {root}')
    paths = {p.relative_to(root).as_posix(): p for p in (root / 'Resources/ServerInfo').rglob('*.xml')}
    by_id = donor_guides(root)
    local_ids = set().union(*guides.values())
    counts = Counter(dict.fromkeys(('path+id', 'path', 'id', 'unmatched', 'ambiguous'), 0))
    rows = []
    for key, (sha, words) in sorted(local_pages.items()):
        targets = defaultdict(list)
        if key in paths:
            targets[key] = []
        for ident in sorted(guides[key]):
            for candidate in by_id.get(ident, ()):
                if candidate in paths:
                    targets[candidate].append(ident)
        if len(targets) > 1:
            counts['ambiguous'] += 1
        row = dict(path=key, ids=sorted(guides[key]), sha256=sha, words=len(words), matches=[])
        for candidate, common_ids in sorted(targets.items()):
            method = ('path+id' if common_ids else 'path') if candidate == key else 'id'
            raw = paths[candidate].read_bytes()
            donor_sha = hashlib.sha256(raw).hexdigest()
            other = visible_words(raw.decode('utf-8-sig'))
            cyrillic = bool(re.search('[а-яё]', ' '.join(other)))
            score = similarity(words, other)
            row['matches'].append(dict(path=candidate, ids=common_ids, method=method, sha256=donor_sha,
                                       words=len(other), cyrillic=cyrillic, identical_bytes=sha == donor_sha,
                                       identical_words=bool(words) and words == other, dice_pct=score))
            counts[method] += 1
            counts['identical_bytes'] += sha == donor_sha
            counts['identical_words'] += bool(words) and words == other
            counts['with_cyrillic' if cyrillic else 'without_cyrillic'] += 1
            counts['at_least_80_pct'] += score is not None and score >= 80
        if not targets:
            counts['unmatched'] += 1
        rows.append(row)
    return dict(head=git('rev-parse', 'HEAD', cwd=root).decode().strip(), pages=len(paths),
                guide_ids=len(by_id), common_ids=len(local_ids & by_id.keys()),
                shared_paths=len(paths.keys() & local_pages.keys()), counts=dict(counts), rows=rows)


def print_audit(name, report, limit):
    counts = Counter(report['counts'])
    print(f'{name} {report["head"][:12]} on disk: {report["pages"]} XML, {report["guide_ids"]} guide IDs, '
          f'{report["shared_paths"]} shared paths, {report["common_ids"]} common IDs')
    print(f'  pairs by path+ID {counts["path+id"]}, path only {counts["path"]}, ID only {counts["id"]}, '
          f'unmatched pages {counts["unmatched"]}, ambiguous pages {counts["ambiguous"]}')
    print(f'  pairs with/without Cyrillic {counts["with_cyrillic"]}/{counts["without_cyrillic"]}, '
          f'identical bytes {counts["identical_bytes"]}, identical visible words {counts["identical_words"]}, '
          f'word-triple Dice >= 80% {counts["at_least_80_pct"]}')
    pairs = [(r, m) for r in report['rows'] for m in r['matches']]
    pairs.sort(key=lambda pair: -(pair[1]['dice_pct'] or 0))
    for row in report['rows']:
        if not row['matches']:
            print(f'  no match: {row["path"]} {row["ids"]}')
    for row, match in pairs[:limit or None]:
        score = 'n/a' if match['dice_pct'] is None else f'{match["dice_pct"]}%'
        print(f'  {score} {match["method"]} {row["path"]} → {match["path"]} '
              f'{match["ids"]} ({row["words"]}/{match["words"]} words)')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--limit', type=int, default=15, help='Examples per category, 0 for all')
    parser.add_argument('--strict', action='store_true', help='Fail also on English review candidates')
    parser.add_argument('--strict-refs', action='store_true', help='Fail also on inherited unresolved IDs')
    parser.add_argument('--strict-format', action='store_true', help='Fail also on layout edits and source typo fixes')
    parser.add_argument('--json', action='store_true', help='Print machine-readable results')
    parser.add_argument('--compare', nargs='*', choices=(*DONORS, 'SS14_CorvaxGoob'),
                        help='Audit sibling working trees, default SS14_SS220 and SS14_Corvax')
    args = parser.parse_args()
    head, baseline = originals()
    paths = {p.relative_to(ROOT).as_posix(): p for p in INFO.rglob('*.xml')}
    # Original translations must match HEAD. New Workstation pages have no
    # upstream counterpart, but must be registered and pass the same parser.
    additions = {p for p in paths.keys() - baseline.keys()
                 if p.startswith('Resources/ServerInfo/Guidebook/Workstation/')}
    errors = [f'missing from disk or HEAD: {p}' for p in sorted((paths.keys() ^ baseline.keys()) - additions)]
    guides = defaultdict(set)
    ids = prototypes(paths, errors, guides)
    local_pages = {}
    inherited, review, formatting = [], [], []
    counts = Counter()
    pending = set()
    for key in sorted((paths.keys() & baseline.keys()) | additions):
        raw = paths[key].read_bytes()
        page = raw.decode('utf-8-sig').replace('\r\n', '\n')
        if args.compare is not None:
            local_pages[key] = hashlib.sha256(raw).hexdigest(), visible_words(page)
        short = key.removeprefix('Resources/ServerInfo/')
        counts['changed'] += page != baseline.get(key)
        old, before, previous, _, original = parse(baseline.get(key, ''))
        controls, after, refs, issues, phrases = parse(page)
        if key in additions:
            if not guides.get(key):
                errors.append(f'{short} missing guide entry')
            if not any(kind == 'body' and re.search(r'[А-Яа-яЁё]', s) for _, kind, s in phrases):
                errors.append(f'{short} missing Russian body text')
        if re.search(r'[\0\ufffd]|^(?:<<<<<<< |=======\s*$|>>>>>>> )', page, re.M):
            errors.append(f'{short} damaged text or conflict marker')
        if any(kind == 'body' and english(s) for _, kind, s in original):
            if not any(kind == 'body' and re.search(r'[a-zA-ZА-Яа-яЁё]', s) for _, kind, s in phrases):
                errors.append(f'{short} missing all body text')
        errors.extend(f'{short}:{line} {message}' for line, message in issues)
        if key not in additions and [v for _, v in old] != [v for _, v in controls]:
            for i, (n, actual) in enumerate(controls + [(1, None)]):
                expected = old[i][1] if i < len(old) else None
                if actual != expected:
                    errors.append(f'{short}:{n} controls: {expected} → {actual}')
                    break
        if key not in additions and before != after:
            bucket = errors if describe_markup(before, after) == 'errors' else formatting
            bucket.append(f'{short} rich text or headings: lost {dict(before-after)}, added {dict(after-before)}')
        if key not in additions and len(previous) != len(refs):
            errors.append(f'{short} references: {len(previous)} → {len(refs)}')
        for i, (line, kind, target) in enumerate(refs):
            counts['links' if kind == 'guideEntry' else 'prototype references'] += 1
            prev = previous[i][1:] if i < len(previous) else None
            if key in additions:
                if target not in ids[kind]:
                    errors.append(f'{short}:{line} unknown {kind} {target!r}')
            elif prev != (kind, target):
                if prev and prev[0] == kind and prev[1] not in ids[kind] and target in ids[kind]:
                    counts['repaired IDs'] += 1
                else:
                    errors.append(f'{short}:{line} changed reference: {prev} → {(kind, target)}')
            elif target not in ids[kind]:
                inherited.append(f'{short}:{line} {kind} {target!r}')
        counts['embeds'] += sum(tag.endswith('Embed/') for _, (tag, _) in controls)
        old_phrases = {(kind, value) for _, kind, value in original}
        for line, kind, value in phrases:
            if english(value):
                pending.add(short)
                status = 'same as HEAD' if (kind, value) in old_phrases else 'review'
                review.append(f'{short}:{line} {kind}, {status}: {value[:125]}')
    categories = {'errors': errors, 'inherited': inherited, 'format': formatting, 'english': review}
    comparison = {}
    if args.compare is not None:
        for key in sorted(paths.keys() - baseline.keys()):
            raw = paths[key].read_bytes()
            local_pages[key] = hashlib.sha256(raw).hexdigest(), visible_words(raw.decode('utf-8-sig'))
        comparison = {name: compare_pages(ROOT.parent / name, local_pages, guides)
                      for name in (args.compare or DONORS)}
    if args.json:
        if comparison:
            categories['comparison'] = comparison
        print(json.dumps(dict(head=head, pages=len(paths), guide_ids=len(ids['guideEntry']),
                              counts=dict(counts), pending=sorted(pending), **categories), ensure_ascii=False))
    else:
        print(f'HEAD {head[:12]}, {len(paths)} XML, {len(ids["guideEntry"])} guide IDs, '
              f'{counts["changed"]} changed, {counts["links"]} links, {counts["embeds"]} embeds, '
              f'{counts["repaired IDs"]} repaired IDs')
        labels = ('Errors', 'Unresolved IDs also in HEAD pages', 'Layout or source typo fixes',
                  f'English candidates in {len(pending)} pages')
        for label, rows in zip(labels, categories.values()):
            print(f'{label}: {len(rows)}')
            for row in rows[:args.limit or None]:
                print('  ' + row)
        for name, report in comparison.items():
            print_audit(name, report, args.limit)
    return int(bool(errors or (args.strict and review) or (args.strict_refs and inherited)
                    or (args.strict_format and formatting)))


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    sys.exit(main())
