#!/usr/bin/env python3
"""Rebuild Wordys' offline definitions with Python 3.11+ (standard library only)."""

import bz2
from collections import defaultdict
from contextlib import closing
import hashlib
import html
from pathlib import Path
import random
import re
import shutil
import tarfile
from tempfile import NamedTemporaryFile
from urllib.parse import quote
from urllib.request import Request, urlopen
import xml.etree.ElementTree as ET


ROOT = Path(__file__).resolve().parents[2]
WORDS = ROOT / "Assets/Resources/Words"
DOCS = ROOT / "docs/wordlists"
CACHE = Path(__file__).resolve().parent / "cache"
TR_UPPER = str.maketrans("iı", "İI")
TR_LOWER = str.maketrans("İI", "iı")
TR_ALPHABET = {letter: index for index, letter in enumerate("ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ")}
DUMP_URL = (
    "https://dumps.wikimedia.org/trwiktionary/latest/"
    "trwiktionary-latest-pages-articles.xml.bz2"
)
WORDNET_URL = "https://wordnetcode.princeton.edu/3.0/WordNet-3.0.tar.gz"
WORDNET_POS = {"1": "noun", "2": "verb", "3": "adj", "4": "adv", "5": "adj"}
MORPH_ENDINGS = {
    "noun": (("s", ""), ("ses", "s"), ("ves", "f"), ("xes", "x"),
             ("zes", "z"), ("ches", "ch"), ("shes", "sh"), ("men", "man"), ("ies", "y")),
    "verb": (("s", ""), ("ies", "y"), ("es", "e"), ("es", ""), ("ed", "e"),
             ("ed", ""), ("ing", "e"), ("ing", "")),
    "adj": (("er", ""), ("est", ""), ("er", "e"), ("est", "e")),
    "adv": (),
}
LANG_HEADING = re.compile(r"^==\s*([^=]+?)\s*==\s*$")
TURKISH_HEADING = re.compile(r"^==[ \t]*Türkçe[ \t]*==[ \t]*$", re.MULTILINE)
UNSUITABLE_LABEL = re.compile(
    r"\b(?:argo|kaba|müstehcen|hakaret|küfür|aşağılayıcı|vulgar|obscene|"
    r"profanity|offensive|derogatory|slang|insult(?:ing)?|disparaging)\b",
    re.IGNORECASE,
)
LABELS = re.compile(
    r"^\s*(?:(?:</?(?:small|i)>|'{2,3}|\([^()]*\)|\{\{(?:[^{}]|\{\{[^{}]*\}\})*\}\})\s*)+"
)
TEMPLATE = re.compile(r"\{\{[^{}]*\}\}")
WIKI_LINK = re.compile(r"\[\[([^\[\]]+)\]\]")
REFERENCE = re.compile(
    r"^(?:(?:bkz\.?|bakınız|see(?: also)?)\s*[:.]?\s+.+|"
    r"(?:the )?(?:(?:plural|singular|form|inflection|spelling|case) of|"
    r"(?:alternative|obsolete|archaic) (?:form|spelling) of)\s+.+|"
    r"(?:.+['’](?:n?[ıiuü]n)|\S+) (?:(?:[\wçğıöşü]+ ){0,2}"
    r"(?:çoğulu|tekili|h[âa]li|biçimi|yazımı|yazılışı|söylenişi|çekimi|ortacı|şekli)))$",
    re.IGNORECASE,
)
SENTENCE_END = re.compile(r"(?<!\bvb\.)(?<!\bvs\.)(?<!\b[A-ZÇĞİÖŞÜ]\.)(?<=[.!?])\s+(?=[A-ZÇĞİÖŞÜ])")
QUOTED_EXAMPLE = re.compile(r'^["“].*?["”]\s*[-–—]')
DEPENDENT_DEFINITION = re.compile(
    r"^bu\s+(?:bitki|süre|araç|hayvan|kimse|iş|madde|yer|söz|tohum|organ|eylem|hareket|durum)",
    re.I,
)
# A word game for all ages: skip senses whose text itself is sexual, even without a label.
UNSUITABLE_TEXT = re.compile(r"\b(?:cinsel|sexual)", re.IGNORECASE)
SAMPLE_SEED = 61


def download(url):
    CACHE.mkdir(parents=True, exist_ok=True)
    destination = CACHE / url.rsplit("/", 1)[-1]
    if destination.is_file():
        return destination

    print(f"İndiriliyor: {url}", flush=True)
    request = Request(url, headers={"User-Agent": "Wordys/1.0 (offline dictionary builder)"})
    with NamedTemporaryFile(dir=CACHE, suffix=".part", delete=False) as temp:
        temporary = Path(temp.name)
        try:
            with urlopen(request, timeout=60) as response:
                shutil.copyfileobj(response, temp)
            temp.close()
            temporary.replace(destination)
        finally:
            temp.close()
            temporary.unlink(missing_ok=True)
    return destination


def write_text(path, content):
    path.write_text(content, encoding="utf-8", newline="\n")


def target_words(language):
    directory = WORDS / language
    filenames = [f"answers_{length}.txt" for length in range(4, 8)] + ["daily_5.txt"]
    words = set()
    for filename in filenames:
        words.update(line.strip() for line in (directory / filename).read_text(
            encoding="utf-8-sig"
        ).splitlines() if line.strip())
    return {word.translate(TR_UPPER).upper() if language == "tr" else word.upper()
            for word in words}


def sort_words(words, language):
    if language == "tr":
        return sorted(words, key=lambda word: tuple(
            TR_ALPHABET.get(letter, len(TR_ALPHABET) + ord(letter)) for letter in word
        ))
    return sorted(words)


def clean_markup(text):
    text = html.unescape(text)
    text = re.sub(r"<!--.*?-->|<ref\b[^>]*>.*?</ref\s*>", "", text, flags=re.I)
    while TEMPLATE.search(text):
        text = TEMPLATE.sub("", text)
    text = WIKI_LINK.sub(
        lambda match: match[1].partition("|")[2] or match[1].split("#", 1)[0], text
    )
    text = re.sub(r"<[^>]+>|'{2,3}", "", text)
    if any(marker in text for marker in "{}[]"):
        return ""
    return text


def format_definition(text, language):
    text = " ".join(text.split()).strip(" .;:!?–—,")
    if not text or REFERENCE.fullmatch(text) or QUOTED_EXAMPLE.match(text):
        return None
    if len(text) >= 110:
        # Keep complete clauses or the first sentence. Skip an overlong first clause.
        text = SENTENCE_END.split(text, maxsplit=1)[0]
        if len(text) >= 110:
            text = text.split(";", 1)[0]
        text = text.rstrip(" .;:!?")
    if not text or len(text) >= 110 or REFERENCE.fullmatch(text):
        return None
    index = next((index for index, char in enumerate(text) if char.isalpha()), None)
    if index is None:
        return None
    initial = text[index].translate(TR_UPPER) if language == "tr" else text[index]
    definition = text[:index] + initial.upper() + text[index + 1:] + "."
    return definition if len(definition) <= 110 else None


def turkish_definition(wikitext, title):
    turkish = False
    headword = title.translate(TR_LOWER).lower()
    stem = headword[:-1] + {"p": "b", "ç": "c", "t": "d", "k": "ğ"}.get(
        headword[-1], headword[-1]
    )
    possessive_forms = {stem + suffix for suffix in "ıiuü"}
    for line in wikitext.splitlines():
        heading = LANG_HEADING.fullmatch(line)
        if heading:
            if turkish:
                break
            turkish = heading[1] == "Türkçe"
        if not turkish or not line.startswith("# "):
            continue
        raw = line[2:]
        labels = LABELS.match(raw)
        if labels and UNSUITABLE_LABEL.search(labels[0]):
            continue
        text = clean_markup(raw)
        if UNSUITABLE_TEXT.search(text):
            continue
        normalized = " ".join(text.translate(TR_LOWER).lower().split()).strip(" .")
        parts = normalized.split()
        circular_compound = len(parts) == 2 and (
            parts[0] == headword or parts[1] in possessive_forms
        )
        if (normalized == headword or DEPENDENT_DEFINITION.match(normalized)
                or normalized in {"renk ismi", "renk adı"}
                or circular_compound):
            continue
        definition = format_definition(text, "tr")
        if definition:
            return definition
    return None


def turkish_definitions(path, words):
    # A normal headword takes precedence over a capitalized homograph.
    titles = {}
    for word in words:
        title = word.translate(TR_LOWER).lower()
        titles[title] = (word, 0)
        if title != word:
            titles.setdefault(word[0] + title[1:], (word, 1))
            titles.setdefault(word, (word, 2))

    found = {}
    lowercase_entries = set()
    with bz2.open(path) as stream:
        events = ET.iterparse(stream, ("start", "end"))
        _, root = next(events)
        namespace = root.tag.split("}")[0] + "}"
        for event, page in events:
            if event != "end" or page.tag != namespace + "page":
                continue
            title = page.findtext(namespace + "title")
            if title in titles and page.findtext(namespace + "ns") == "0":
                word, rank = titles[title]
                if word not in found or rank < found[word][0]:
                    revision = page.find(namespace + "revision")
                    text = revision.findtext(namespace + "text", default="")
                    if rank == 0 and TURKISH_HEADING.search(text):
                        lowercase_entries.add(word)
                    definition = turkish_definition(text, title)
                    if definition:
                        found[word] = (rank, definition, title, revision.findtext(namespace + "id"))
            root.remove(page)
    return {word: entry for word, entry in found.items()
            if entry[0] == 0 or word not in lowercase_entries}


def english_definitions(path, words):
    lemmas = {word.lower() for word in words}
    forms = {}
    senses = defaultdict(list)
    with tarfile.open(path, "r:gz") as archive:
        dictionary = "WordNet-3.0/dict/"
        for pos, endings in MORPH_ENDINGS.items():
            with closing(archive.extractfile(f"{dictionary}{pos}.exc")) as entries:
                exceptions = {}
                for line in entries:
                    inflection, *bases = line.decode("ascii").split()
                    exceptions[inflection] = bases
            for lemma in lemmas:
                bases = exceptions.get(lemma)
                if bases is None:
                    bases = [lemma[:-len(suffix)] + replacement for suffix, replacement in endings
                             if lemma.endswith(suffix)]
                forms[lemma, pos] = list(dict.fromkeys([lemma, *bases]))
        wanted = {base for bases in forms.values() for base in bases}
        with closing(archive.extractfile(dictionary + "index.sense")) as entries:
            for line in entries:
                key, offset, rank, frequency = line.decode("ascii").split()
                lemma, fields = key.split("%", 1)
                if lemma in wanted:
                    senses[lemma, WORDNET_POS[fields[0]]].append((int(frequency), int(rank), offset))

        glosses = {}
        for pos in MORPH_ENDINGS:
            offsets = {offset for (_, sense_pos), entries in senses.items() if sense_pos == pos
                       for _, _, offset in entries}
            with closing(archive.extractfile(f"{dictionary}data.{pos}")) as entries:
                for line in entries:
                    if line[:8].decode("ascii") in offsets:
                        # WordNet marks its usage examples with a semicolon and double quote.
                        gloss = line.decode("ascii").split("|", 1)[1].split('; "', 1)[0].strip()
                        label = LABELS.match(gloss)
                        if (not label or not UNSUITABLE_LABEL.search(label[0])) and not UNSUITABLE_TEXT.search(gloss):
                            glosses[pos, line[:8].decode("ascii")] = format_definition(gloss, "en")

    found = {}
    for word in words:
        lemma = word.lower()
        candidates = []
        for pos_order, pos in enumerate(MORPH_ENDINGS):
            for base in forms[lemma, pos]:
                for frequency, rank, offset in senses[base, pos]:
                    candidates.append((base != lemma, -frequency, rank, pos_order, pos, offset))
        # Prefer the exact lemma. Tagged frequency breaks ties across parts of speech.
        for _, _, _, _, pos, offset in sorted(candidates):
            definition = glosses.get((pos, offset))
            if definition:
                found[word] = definition
                break
    return found


def write_coverage(targets, definitions, turkish, dump, wordnet):
    lines = [
        "# Kelime anlamları kapsamı", "",
        "Her dil için hedef küme, dört cevap listesi ile günlük kelime listesinin birleşimidir.",
        "Aynı kaynak arşivleriyle rapor ve veri dosyaları yeniden üretilebilir.", "",
        "| Dil | Hedef | Bulunan | Bulunamayan | Kapsama |",
        "| --- | ---: | ---: | ---: | ---: |",
    ]
    for language, name in (("tr", "Türkçe"), ("en", "İngilizce")):
        total = len(targets[language])
        found = len(definitions[language])
        coverage = f"%{100 * found / total:.2f}".replace(".", ",")
        lines.append(f"| {name} | {total} | {found} | {total - found} | {coverage} |")
    for language, name in (("tr", "Türkçe"), ("en", "İngilizce")):
        lines.extend(["", f"## {name} listesinde anlamı bulunamayan kelimeler", ""])
        missing = sort_words(targets[language] - definitions[language].keys(), language)
        lines.extend(["```text", *missing, "```"] if missing else ["Yok."])

    lines.extend(["", "## Kaynak arşivlerinin SHA-256 özetleri", ""])
    for path in (dump, wordnet):
        with path.open("rb") as stream:
            digest = hashlib.file_digest(stream, "sha256").hexdigest()
        lines.append(f"- `{path.name}` · `{digest}`")

    variants = []
    for word in sort_words(turkish, "tr"):
        rank, _, title, revision = turkish[word]
        if rank:
            url = f"https://tr.wiktionary.org/wiki/{quote(title)}?oldid={revision}#Türkçe"
            variants.append(f"- **{word}** — [{title}]({url})")
    lines.extend(["", "## Küçük harfli biçimden farklı Vikisözlük başlıkları", ""])
    lines.extend(variants or ["Yok."])

    sample = random.Random(SAMPLE_SEED).sample(sorted(turkish), min(30, len(turkish)))
    lines.extend([
        "", "## Rastgele seçilen Türkçe anlamlar", "",
        f"Kontrol örneklemi için kullanılan rastgelelik tohumu `{SAMPLE_SEED}`.", "",
    ])
    for word in sort_words(sample, "tr"):
        _, definition, title, revision = turkish[word]
        url = f"https://tr.wiktionary.org/wiki/{quote(title)}?oldid={revision}#Türkçe"
        lines.append(f"- **{word}** — {definition} [Vikisözlük]({url})")
    write_text(DOCS / "definitions-coverage.md", "\n".join(lines) + "\n")


def main():
    dump = download(DUMP_URL)
    wordnet = download(WORDNET_URL)
    targets = {language: target_words(language) for language in ("tr", "en")}
    print("Vikisözlük işleniyor…", flush=True)
    turkish = turkish_definitions(dump, targets["tr"])
    print("WordNet işleniyor…", flush=True)
    definitions = {
        "tr": {word: entry[1] for word, entry in turkish.items()},
        "en": english_definitions(wordnet, targets["en"]),
    }
    if not all(definitions.values()):
        raise SystemExit("Kaynaklardan en az biri hiç anlam üretmedi.")
    for language, entries in definitions.items():
        content = "".join(f"{word}\t{entries[word]}\n" for word in sort_words(entries, language))
        write_text(WORDS / language / "definitions.txt", content)
        print(f"{language}: {len(entries)}/{len(targets[language])}", flush=True)
    write_coverage(targets, definitions, turkish, dump, wordnet)


if __name__ == "__main__":
    main()
