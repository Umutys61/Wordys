"""Inventory Firebase Analytics calls and coin tags (Python 3.11+, stdlib)."""

from collections import Counter, defaultdict
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
# Android FirebaseAnalytics.Event and GA4 mobile reserved lists, plus the
# project's exclusions for SDK-defined app_open, screen_view and ad_impression.
RESERVED_EVENTS = frozenset("""
    ad_activeview ad_click ad_exposure ad_impression ad_query ad_reward adunit_exposure
    app_background app_clear_data app_exception app_install app_open app_remove
    app_store_refund app_store_subscription_cancel app_store_subscription_convert
    app_store_subscription_renew app_update app_upgrade dynamic_link_app_open
    dynamic_link_app_update dynamic_link_first_open error firebase_campaign
    firebase_in_app_message_action firebase_in_app_message_dismiss firebase_in_app_message_impression
    first_open first_visit notification_dismiss notification_foreground notification_open
    notification_receive notification_send os_update screen_view session_start
    session_start_with_rollout user_engagement
""".split())
RESERVED_PREFIXES = ("firebase_", "google_", "ga_")

TOKEN = re.compile(
    r'(?P<skip>\s+|//[^\n]*|/\*[\s\S]*?(?:\*/|$))'
    r'|(?P<interpolated>\$@"(?:""|[^"])*"|@\$"(?:""|[^"])*"|\$"(?:\\.|[^"\\])*")'
    r'|(?P<string>@"(?:""|[^"])*"|"(?:\\.|[^"\\])*")'
    r'|(?P<opaque>\x27(?:\\.|[^\x27\\])*\x27)'
    r'|(?P<code>[_\w]+|\?\.|.)'
)
ESCAPE = re.compile(r'\\(u[0-9a-fA-F]{4}|U[0-9a-fA-F]{8}|x[0-9a-fA-F]{1,4}|.)')
CLOSERS = {"(": ")", "[": "]", "{": "}"}
COIN_CALLS = {
    ("CoinFlow", "Earn"): ("kaynak", 2, None),
    ("CoinFlow", "Spend"): ("harcama", 2, None),
    ("CoinManager", "AddCoins"): ("kaynak", 1, "other"),
    ("CoinManager", "SpendCoins"): ("harcama", 1, "other"),
    ("JourneyProgress", "ApplyChest"): ("kaynak", 2, "chest"),
}


def arguments(tokens, start):
    """Split arguments at the caller's level and leave nested tuples intact."""
    groups, group, nested = [], [], []
    for token in tokens[start:]:
        value = token[0]
        if not nested and value == ")":
            if group:
                groups.append(group)
            return groups
        if not nested and value == ",":
            groups.append(group)
            group = []
            continue
        if value in CLOSERS:
            nested.append(CLOSERS[value])
        elif nested and value == nested[-1]:
            nested.pop()
        group.append(token)
    return []


def literal(group):
    if len(group) != 1 or group[0][1] != "string":
        return None
    text = group[0][0]
    if text.startswith('@'):
        return text[2:-1].replace('""', '"')

    def unescape(match):
        code = match[1]
        if len(code) > 1 and code[0] in "uxU":
            number = int(code[1:], 16)
            return chr(number) if number <= 0x10ffff else match[0]
        return {"n": "\n", "r": "\r", "t": "\t", "0": "\0",
                "a": "\a", "b": "\b", "f": "\f", "v": "\v"}.get(code, code)

    return ESCAPE.sub(unescape, text[1:-1])


def expression(group):
    return " ".join(token[0] for token in group)


def check_name(name, where, field, errors):
    if not 1 <= len(name) <= 40 or not name[0].isalpha() or not all(
            char.isalnum() or char == "_" for char in name):
        errors.append(f"{where} · {field} {name!r}: harfle başlamalı, 1–40 harf/rakam/alt çizgi içermeli")
    if name.casefold().startswith(RESERVED_PREFIXES):
        errors.append(f"{where} · {field} {name!r}: ayrılmış Firebase ön eki")


def read_event(groups, where, errors, dynamic):
    event = literal(groups[0])
    if event is None:
        dynamic.append(f"{where} · olay adı: {expression(groups[0])}")
    else:
        check_name(event, where, "olay", errors)
        if event in RESERVED_EVENTS:
            errors.append(f"{where} · {event!r}: ayrılmış olay adı")

    params = groups[1:]
    if len(params) > 25:
        errors.append(f"{where} · {len(params)} parametre var, sınır 25")
    names, values = [], []
    for group in params:
        if not group or group[0][0] != "(":
            dynamic.append(f"{where} · parametre grubu: {expression(group)}")
            continue
        pair = arguments(group, 1)
        if len(pair) != 2:
            dynamic.append(f"{where} · parametre grubu: {expression(group)}")
            continue
        name, value = map(literal, pair)
        if name is None:
            dynamic.append(f"{where} · parametre adı: {expression(pair[0])}")
            continue
        check_name(name, where, "parametre", errors)
        if value is not None and len(value) > 100:
            errors.append(f"{where} · {name!r} metin değeri {len(value)} karakter, sınır 100")
        names.append(name)
        values.append(f"{name}={expression(pair[1])}")
    for name, count in Counter(names).items():
        if count > 1:
            errors.append(f"{where} · {name!r} parametresi {count} kez verilmiş")
    return event, values


def coin_call(tokens, index, path):
    words = [token[0] for token in tokens[index:index + 6]]
    if len(words) >= 4 and words[1] in (".", "?.") and words[3] == "(":
        rule = COIN_CALLS.get((words[0], words[2]))
        if rule:
            return index + 4, rule
    if len(words) >= 6 and words[0:3] == ["CoinManager", ".", "Instance"] and words[3] == "." and words[5] == "(":
        rule = COIN_CALLS.get(("CoinManager", words[4]))
        if rule:
            return index + 6, rule
    if (words[:2] == ["ApplyChest", "("] and path.name == "JourneyProgress.cs"
            and index > 0 and tokens[index - 1][0] not in ("void", ".")):
        return index + 2, COIN_CALLS["JourneyProgress", "ApplyChest"]
    if words[:2] == ["Pay", "("] and path.name == "HintManager.cs" and (index == 0 or tokens[index - 1][0] != "void"):
        return index + 2, ("harcama", 1, None)
    return None


def print_section(title, values):
    print(f"\n{title} ({len(values)})")
    for value in values:
        print(f"  {value}")


def main():
    events, coins = defaultdict(list), defaultdict(list)
    unknown_events, unknown_coins, errors = [], [], []
    for path in sorted((ROOT / "Assets/Scripts").rglob("*.cs")):
        source = path.read_text(encoding="utf-8-sig")
        tokens = [(match[0], match.lastgroup, match.start()) for match in TOKEN.finditer(source)
                  if match.lastgroup != "skip"]
        for i in range(len(tokens) - 3):
            word, _, offset = tokens[i]
            if word == "Analytics" and tokens[i + 1][0] in (".", "?.") and [
                    token[0] for token in tokens[i + 2:i + 4]] == ["Log", "("]:
                groups = arguments(tokens, i + 4)
                if groups:
                    where = f"{path.relative_to(ROOT).as_posix()}:{source.count(chr(10), 0, offset) + 1}"
                    name, params = read_event(groups, where, errors, unknown_events)
                    if name is not None:
                        events[name].append(f"{where} · {', '.join(params) or 'parametresiz'}")
            coin = coin_call(tokens, i, path)
            if coin:
                start, (direction, label_index, default) = coin
                groups = arguments(tokens, start)
                if not groups:
                    continue
                where = f"{path.relative_to(ROOT).as_posix()}:{source.count(chr(10), 0, offset) + 1}"
                label = groups[label_index] if len(groups) > label_index else []
                if label and len(label) >= 3 and label[1][0] == ":":
                    label = label[2:]
                tag = literal(label) if label else default
                if tag is None:
                    unknown_coins.append(f"{where} · {direction}: {expression(label) or 'eksik'}")
                elif not tag.strip() or len(tag) > 100:
                    errors.append(f"{where} · {direction} etiketi boş olamaz ve en fazla 100 karakter olabilir")
                else:
                    coins[direction, tag].append(where)

    if len(events) > 500:
        errors.append(f"{len(events)} farklı sabit olay adı var, sınır 500")
    event_lines = [f"{name} · {call}" for name, calls in sorted(events.items()) for call in calls]
    coin_lines = [f"{direction} · {tag} · {', '.join(locations)}"
                  for (direction, tag), locations in sorted(coins.items())]
    print_section(f"Sabit olay çağrıları · {len(events)} farklı olay", event_lines)
    print_section("Dinamik olay ve parametre ifadeleri", unknown_events)
    print_section("Altın etiketleri", coin_lines)
    print_section("Dinamik altın etiketleri", unknown_coins)
    print_section("Hatalar", errors)
    return int(bool(errors))


if __name__ == "__main__":
    raise SystemExit(main())
