"""Audit the first 365 local dates using DailyWord.cs and WordListParser.cs rules."""

from collections import defaultdict
from datetime import date, timedelta
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORDS = ROOT / "Assets/Resources/Words"
EPOCH = date(2026, 12, 1)
DAYS = 365
ALPHABETS = {"tr": "ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ", "en": "ABCDEFGHIJKLMNOPQRSTUVWXYZ"}
TR_UPPER = str.maketrans("iı", "İI")


def load_calendar(path, language):
    words = {}
    for raw in path.read_text(encoding="utf-8-sig").splitlines():
        line = raw.strip()
        if not line or line.startswith("#"):
            continue
        # C# char.ToUpper never expands a single character into multiple letters.
        line = line.translate(TR_UPPER) if language == "tr" else line
        upper = [char.upper() for char in line]
        if len(line) == 5 and all(len(char) == 1 and char in ALPHABETS[language] for char in upper):
            words["".join(upper)] = None
    if not words:
        raise ValueError(f"Günün Kelimesi listesi boş: {path}")
    return list(words)


def word_for(day_number, calendar):
    # Python's modulo already returns a nonnegative index for a positive divisor.
    return calendar[(day_number - 1) % len(calendar)]


def audit_lines(words_dir=WORDS):
    lines = [
        "## Günün Kelimesi · ilk 365 gün", "",
        "Yerel takvim 1 Aralık 2026–30 Kasım 2027. Gün 1 listenin ilk kelimesidir. "
        "Oyun dosya sırasını korur ve tekil kelimelerden oluşan listenin sonunda başa döner.", "",
        "| Dil | Takvimdeki tekil kelime | İncelenen gün | Anlamı eksik gün | Tekrarlanan kelime |",
        "| --- | ---: | ---: | ---: | ---: |",
    ]
    details = []
    for language, name in (("tr", "Türkçe"), ("en", "İngilizce")):
        folder = words_dir / language
        calendar = load_calendar(folder / "daily_5.txt", language)
        rows = (folder / "definitions.txt").read_text(encoding="utf-8-sig").splitlines()
        meanings = {key for key, _, meaning in (row.partition("\t") for row in rows) if meaning.strip()}
        missing, seen = [], defaultdict(list)
        for index in range(DAYS):
            day = EPOCH + timedelta(days=index)
            word = word_for((day - EPOCH).days + 1, calendar)
            seen[word].append(day.isoformat())
            if word not in meanings:
                missing.append((day.isoformat(), word))
        repeated = {word: dates for word, dates in seen.items() if len(dates) > 1}
        lines.append(f"| {name} | {len(calendar)} | {DAYS} | {len(missing)} | {len(repeated)} |")
        details.extend(["", f"### {name} · anlamı bulunmayan günler", ""])
        details.extend([f"- {day} · **{word}**" for day, word in missing] or ["Yok."])
        details.extend(["", f"### {name} · tekrarlanan kelimeler", ""])
        details.extend([f"- **{word}** · {', '.join(dates)}" for word, dates in repeated.items()] or ["Yok."])
    return [*lines, *details]


if __name__ == "__main__":
    print("\n".join(audit_lines()))
