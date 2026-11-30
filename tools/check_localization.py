"""Check C# localization keys and format arguments with Python 3.11+."""

from collections import defaultdict
from dataclasses import dataclass
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "Assets/Scripts"
DICTIONARY = SCRIPTS / "Localization.cs"
TOKEN = re.compile(
    r'(?P<skip>\s+|//[^\n]*|/\*[\s\S]*?(?:\*/|$))'
    r'|(?P<interp>\$@"|@\$"|\$")'
    r'|(?P<opaque>"{3,}[\s\S]*?"{3,}|\x27(?:\\.|[^\x27\\])*\x27)'
    r'|(?P<string>@"(?:""|[^"])*"|"(?:\\.|[^"\\])*")'
    r'|(?P<code>[_\w]+|.)'
)
ESCAPE = re.compile(r'\\(u[0-9a-fA-F]{4}|U[0-9a-fA-F]{8}|x[0-9a-fA-F]{1,4}|.)')
FORMAT_ITEM = re.compile(r'\{\{|\}\}|\{\s*(\d+)\s*(?:,[^{}:]*)?(?::[^{}]*)?\}')
ENTRY = ("{", None, ",", "new", "[", "]", "{")
CLOSER = {"(": ")", "[": "]", "{": "}"}
# Exact dynamic producers that do not have a literal at the call site.
DYNAMIC_SOURCES = (
    ("CoinPacks.cs · Ribbon", "Assets/Scripts/Core/CoinPacks.cs", "Ribbon"),
    ("shop descriptions · premium theme IDs", "Assets/Resources/Themes", "theme_desc_"),
)


@dataclass(frozen=True)
class Token:
    kind: str
    text: str
    offset: int


def scan(source):
    """An interpolated string is opaque to its caller; scan its expressions separately."""
    interiors = []

    def tokens_at(cursor, in_hole=False):
        tokens = []
        braces = 0
        while cursor < len(source):
            match = TOKEN.match(source, cursor)
            kind, value, start = match.lastgroup, match[0], cursor
            cursor = match.end()
            if kind == "skip":
                continue
            if in_hole and value == "}" and braces == 0:
                break
            if kind == "interp":
                cursor = interpolation_at(cursor, "@" in value)
                tokens.append(Token("opaque", source[start:cursor], start))
                continue
            if kind == "code" and value in ("{", "}"):
                braces += 1 if value == "{" else -1
            tokens.append(Token(kind, value, start))
        return tokens, cursor

    def interpolation_at(cursor, verbatim):
        while cursor < len(source):
            pair = source[cursor:cursor + 2]
            char = source[cursor]
            if pair in ("{{", "}}") or (verbatim and pair == '""') or (not verbatim and char == "\\"):
                cursor += 2
                continue
            if char == '"':
                return cursor + 1
            if char == "{":
                inner, cursor = tokens_at(cursor + 1, in_hole=True)
                interiors.append(inner)
            else:
                cursor += 1
        return cursor

    outer, _ = tokens_at(0)
    return [outer, *interiors]


def literal(token):
    if token.text.startswith('@'):
        return token.text[2:-1].replace('""', '"')

    def unescape(match):
        code = match[1]
        if len(code) > 1 and code[0] in "uxU":
            value = int(code[1:], 16)
            return chr(value) if value <= 0x10ffff else match[0]
        return {"n": "\n", "r": "\r", "t": "\t", "0": "\0",
                "a": "\a", "b": "\b", "f": "\f", "v": "\v"}.get(code, code)

    return ESCAPE.sub(unescape, token.text[1:-1])


def arguments(tokens, start, end):
    """Split an argument list or initializer while respecting nested delimiters."""
    groups, group, nested = [], [], []
    for token in tokens[start:]:
        value = token.text
        if not nested and value == end:
            if group:
                groups.append(group)
            return groups
        if not nested and value == ",":
            groups.append(group)
            group = []
            continue
        if value in CLOSER:
            nested.append(CLOSER[value])
        elif nested and value == nested[-1]:
            nested.pop()
        group.append(token)
    return []


def location(path, source, token):
    return f"{path.relative_to(ROOT).as_posix()}:{source.count(chr(10), 0, token.offset) + 1}"


def entries(path):
    source = path.read_text(encoding="utf-8-sig")
    tokens = scan(source)[0]
    result = defaultdict(list)
    for i, token in enumerate(tokens[:-len(ENTRY)]):
        sample = tokens[i:i + len(ENTRY)]
        if sample[1].kind != "string" or any(
                expected is not None and item.text != expected for expected, item in zip(ENTRY, sample)):
            continue
        values = arguments(tokens, i + len(ENTRY), "}")
        texts = [literal(value[0]) if len(value) == 1 and value[0].kind == "string" else ""
                 for value in values[:2]]
        texts.extend([""] * (2 - len(texts)))
        result[literal(sample[1])].append((location(path, source, token), texts))
    return result


def branch_keys(expr):
    """Resolve literal expressions and the two branches of a top-level ternary."""
    if len(expr) == 1 and expr[0].kind == "string":
        return {literal(expr[0])}
    depth, question, ternaries = [], None, 0
    for i, token in enumerate(expr):
        value = token.text
        if value in CLOSER:
            depth.append(CLOSER[value])
        elif depth and value == depth[-1]:
            depth.pop()
        elif not depth and value == "?":
            if i + 1 < len(expr) and expr[i + 1].text in ("?", ".", "["):
                continue
            if i > 0 and expr[i - 1].text == "?":
                continue
            if question is None:
                question = i
            ternaries += 1
        elif not depth and question is not None and value == ":":
            ternaries -= 1
            if ternaries == 0:
                return branch_keys(expr[question + 1:i]) | branch_keys(expr[i + 1:])
    return set()


def known_dynamic_sources():
    resolved = {}
    for label, relative, selector in DYNAMIC_SOURCES:
        path = ROOT / relative
        if path.is_dir():
            themes = [json.loads(theme.read_text(encoding="utf-8-sig")) for theme in sorted(path.glob("*.json"))]
            resolved[label] = {selector + theme["id"] for theme in themes if theme["unlock"]["type"] == "premium"}
        else:
            tokens = scan(path.read_text(encoding="utf-8-sig"))[0]
            resolved[label] = {literal(tokens[i + 2]) for i in range(len(tokens) - 2)
                               if tokens[i].text == selector and tokens[i + 1].text == "="
                               and tokens[i + 2].kind == "string"}
    return resolved


def format_indices(text):
    return {int(match[1]) for match in FORMAT_ITEM.finditer(text) if match[1] is not None}


def section(title, items):
    print(f"\n{title} ({len(items)})")
    for item in items:
        print(f"  {item}")


def main():
    dictionary = entries(DICTIONARY)
    references, prefixes = set(), set()
    errors, dynamic, mismatches = [], [], []
    known_sources = known_dynamic_sources()
    for values in known_sources.values():
        references.update(values)
    prefixes.add("theme_desc_")

    for path in sorted(SCRIPTS.rglob("*.cs")):
        source = path.read_text(encoding="utf-8-sig")
        for tokens in scan(source):
            if path != DICTIONARY:
                references.update(literal(token) for token in tokens if token.kind == "string")
            else:
                # PurchaseMessage forwards switch-arm strings to the local Get overload.
                references.update(literal(token) for i, token in enumerate(tokens)
                                  if i >= 2 and token.kind == "string"
                                  and [item.text for item in tokens[i - 2:i]] == ["=", ">"])
            for i in range(len(tokens) - 4):
                if [token.text for token in tokens[i:i + 4]] != ["L", ".", "Get", "("]:
                    continue
                groups = arguments(tokens, i + 4, ")")
                if not groups or not groups[0]:
                    continue
                expr = groups[0]
                where = location(path, source, tokens[i])
                keys = branch_keys(expr)
                if len(expr) != 1 or expr[0].kind != "string":
                    dynamic.append(f"{where} · {' '.join(token.text for token in expr)}")
                    if len(expr) >= 3 and expr[0].kind == "string" and expr[1].text == "+":
                        prefixes.add(literal(expr[0]))
                if "".join(token.text for token in expr) == "pack.Ribbon":
                    keys = known_sources["CoinPacks.cs · Ribbon"]
                references.update(keys)
                for key in sorted(keys):
                    if key not in dictionary:
                        errors.append(f"{where} · eksik anahtar {key!r}")
                        continue
                    required = max(set().union(*(format_indices(text) for text in dictionary[key][0][1])), default=-1) + 1
                    if len(groups) - 1 < required:
                        errors.append(f"{where} · {key!r} en az {required} argüman ister, verilen {len(groups) - 1}")

    for key, definitions in sorted(dictionary.items()):
        if len(definitions) > 1:
            errors.append(f"{key!r} · yinelenen tanım ({', '.join(where for where, _ in definitions)})")
        for where, texts in definitions:
            for language, text in zip(("TR", "EN"), texts):
                if not text.strip():
                    errors.append(f"{where} · {key!r} için {language} çevirisi boş")
            tr, en = map(format_indices, texts)
            if tr != en:
                mismatches.append(f"{where} · {key!r} TR {sorted(tr)}, EN {sorted(en)}")

    unused = [f"{dictionary[key][0][0]} · {key}" for key in sorted(dictionary.keys() - references)
              if not any(key.startswith(prefix) for prefix in prefixes)]
    print(f"Yerelleştirme denetimi · {len(dictionary)} anahtar")
    section("Hatalar", errors)
    section("Yer tutucu farkları (çağrı yeterliyse uyarı)", mismatches)
    section("Kullanılmayan anahtar adayları", unused)
    section("Dinamik çağrılar", dynamic)
    section("Bilinen dinamik kaynaklar",
            [f"{label} · {', '.join(sorted(keys))}" for label, keys in known_sources.items()])
    return int(bool(errors))


if __name__ == "__main__":
    raise SystemExit(main())
