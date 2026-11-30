#!/usr/bin/env python3
"""Rebuild Wordys' offline definitions with Python 3.11+ (standard library only)."""

import argparse
import bz2
from collections import defaultdict
from contextlib import closing
from dataclasses import dataclass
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

from daily_audit import audit_lines, load_calendar


ROOT = Path(__file__).resolve().parents[2]
WORDS = ROOT / "Assets/Resources/Words"
DOCS = ROOT / "docs/wordlists"
CACHE = Path(__file__).resolve().parent / "cache"
OVERRIDES = {lang: CACHE.parent / f"overrides_{lang}.txt" for lang in ("tr", "en")}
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
ACCENTS = str.maketrans("âîû", "aiu")
REFERENCE_TEMPLATES = {"eş anlamlı", "eş anlamlılar", "yanlış yazım", "imla hatası",
                       "eski yazım", "alternatif yazım", "bakınız", "bkz"}
# These pointers cross senses in the source dump.
AMBIGUOUS_POINTERS = {("fener", "askı"), ("torpido", "torpido bot")}
# The target sense must explicitly name the missing word as a synonym.
REVERSE_SYNONYMS = {"drama": "dram"}
FIGURATIVE_LABEL = re.compile(r"\bmecaz\b", re.IGNORECASE)
POINTER_TEXT = re.compile(
    r"^(?:bkz\b\.?\s*:?\s*|bakınız\b\s*:?\s*)(.+)$", re.IGNORECASE
)
# Omit only reviewed spans from the cited revision of an overlong sense.
# Each span must occur exactly once; the remaining words come from the dump.
SENSE_OMISSIONS = {
    ("aceleci", "5919352"): (", farfara, fırtına gibi, içi tez, ivecen, iveğen, kıvrak, sabırsız, tez canlı, telaşlı, acul",),
    ("aktör", "5238432"): ("rejisör tarafından kendisine verilen rôlü sahnede oynayan, ",),
    ("altyazı", "5238905"): ("genellikle yabancı dildeki ", "çeviri olarak "),
    ("asansör", "5953422"): (" veya yüksek yerlere",),
    ("bakteri", "5968287"): ("Toprakta, suda, canlılarda bulunan, çürüme, mayalanma veya hastalıklara yol açan, küresel, silindirimsi, kıvrık biçimli olan, ",),
    ("bale", "5966992"): (" ve bu tür gösteri yapan sanatçı topluluğu",),
    ("barmen", "5920670"): (", alkollü içecekleri, alkolsüz sıcak ve soğuk içecekleri ve bunlarla birlikte sunulan hafif yiyecekleri hazırlama ve müşteriye sunma bilgi, becerisine sahip nitelikli kişi, bar tezgâhtarı",),
    ("bekçi", "5920672"): (", bina, depo, site vb. yapıları yangın, hırsızlık ve gayri meşru yaklaşmalara karşı koruyan kişi",),
    ("benzin", "5945042"): (", renksiz, uçucu bir sıvı, bir organik yağ çözücü türü",),
    ("bezelye", "5957837"): ("yurdumuzun her yanında yetiştirilen, ", "tazeyken kabuğuyla birlikte taneleri, kuruyunca yalnız "),
    ("biber", "5959706"): ("taze iken yeşil ve çoğu acı olan ", " ve çeşitli türleri bulunan",),
    ("bilet", "6016364"): ("konser, sinema, tiyatro, müze, spor müsabakası vb. ", " veya bir talih oyununa katılma"),
    ("bitki", "5904841"): ("Bulunduğu yere kök vb. organlarıyla tutunan, ", ", birçoğu spor veya tohum aracılığıyla döl vererek çoğalan bir veya çok yıllık, otsu, odunsu"),
    ("borsa", "5344805"): ("ve özellikle sarraflarla ", "uğraşan alım satım ve değişim amacıyla ", ", sermaye piyasasının değişimi"),
    ("bovling", "5669396"): ("arkalı önlü ",),
    ("böbrek", "6016408"): ("omurganın sağ ve sol yanında bulunan ",),
    ("buğday", "5964084"): ("karasal iklimin olduğu bölgelerde yetişen, ", " kılçıklı"),
    ("bütçe", "5953559"): ("gelecekteki belirli bir süre için ",),
    ("cezaevi", "5953593"): (" belirlenen zaman aralığında",),
    ("çetin", "5960813"): (", güç, zor, müşkül",),
    ("deprem", "4234316"): (" veya yanardağların püskürme durumuna geçmesi",),
    ("doktora", "5962233"): (", basamak",),
    ("erik", "5957794"): ("çeşitli renklerde, mayhoş veya tatlı, eti sulu, ",),
    ("eyalet", "5245165"): ("Federâl devletlerde eyalet başkanı, üniter devletlerde valilerce yönetilen ve ",),
    ("fabrika", "5953971"): ("İşlenmemiş veya yarı işlenmiş ",),
    ("fener", "5905327"): ("Saydam bir maddeden yapılmış veya böyle bir madde ile donatılmış, ",),
    ("futbol", "5954078"): (" ve on birer kişilik iki takım arasında oynanan",),
    ("garson", "5920711"): ("Servis masası hazırlama, müşterileri karşılama, ", ", alma", "nitelikli "),
    ("gelenek", "5959508"): (", bir toplulukta", "eskiden kalmış olmaları dolayısıyla saygın tutulup ", ", yaptırım gücü olan"),
    ("general", "5704606"): (" ve mareşalliğe kadar olan",),
    ("gezegen", "5966966"): ("ondan aldıkları ışığı yansıtan, ", " ve yörüngesini çekimiyle temizlemiş"),
    ("golf", "5958694"): (", açık, geniş", ", ufak", "ilerleterek "),
    ("güverte", "5953860"): ("tahtayla ve çeşitli metallerle kaplanmış, ",),
    ("halat", "5952734"): ("Pamuk, kenevir, Hindistan cevizi gibi ", "sarılmasıyla oluşan kolların bir arada "),
    ("halı", "5919112"): (" veya mobilya üstüne", " kısa ve sık tüylü,"),
    ("harita", "5960398"): ("coğrafya, tarih, dil, nüfus vb. konularla ilgili ",),
    ("havuç", "5919614"): ("maydanozgillerden, ", " iki yıllık otsu", ", yeregeçen"),
    ("heykel", "5949260"): ("Taş, tunç, bakır, kil, alçı vb. maddelerden ", ", statü"),
    ("kasaba", "5952735"): ("nüfusu iki bin ile yirmi bin arasında olan, ", ", henüz kırsal özelliklerini yitirmemiş"),
    ("kaset", "5954726"): (", gerektiğinde yeniden kullanılmasını sağlayan",),
    ("kefalet", "5954753"): ("bütün ", ", kefillik"),
    ("köpek", "5918488"): ("boy ve biçim bakımından pek çok cinsi olan, ", "sadık, "),
    ("kunduz", "5964595"): ("kuyruğu geniş ve yassı, art ayak parmaklarının arası perdeli, ", "ağaçları kemirerek beslenen, ", ", postu değerli"),
    ("kurbağa", "5919129"): ("Kurbağalardan, yumurta ile üreyen, yavruları gelişimlerini durgun sularda tamamladıktan sonra kuyruğu ve solungacı körelerek karada yaşayabilen, ",),
    ("liman", "5920038"): (", yolcu indirip bindirmelerine",),
    ("madalya", "5961317"): (", bazen de önemli bir olay dolayısıyla ilgililere hatıra",),
    ("makale", "5919919"): ("Bilim, fen konularıyla ",),
    ("mangal", "5962651"): ("bakırdan ya da pirinçten yapılan ",),
    ("marina", "5655325"): ("özel bir mendirekle çevrilen veya ",),
    ("market", "5960041"): ("Özellikle ", "ev, büro vb. yerlere ait "),
    ("masaj", "5954988"): (" el, elektrik, su aracılığıyla",),
    ("mayın", "5920078"): ("doğrudan doğruya çarpma veya basınç etkisiyle patlayarak ",),
    ("mektup", "5960132"): ("Bir şey haber vermek, sormak, istemek veya duyguları bildirmek için ",),
    ("mercan", "5964598"): ("mercanlar sınıfının örneği olan, ", "; mercan balığı, ."),
    ("metal", "5919177"): (", oksijenli birleşimiyle çoğunlukla bazik oksitler veren", ", ir"),
    ("meyve", "6016285"): (", genellikle yenebilen",),
    ("minibüs", "5921028"): (" ve insan taşımak için imal edilmiş bulunan",),
    ("motel", "5960046"): ("motorlu taşıtlarla yolculuk edenlerin barınmalarını, arabalarını park etmelerini ve başka ihtiyaçlarını karşılamak için ",),
    ("müzik", "5919792"): (", musiki ve bu şekilde düzenlenmiş seslerden oluşan eserlerin okunması veya çalınması",),
    ("oksijen", "5918533"): (", atom ağırlığı 16", " (simgesi O)", "rengi, kokusu ve tadı olmayan, ", ", müvellidülhumuza"),
    ("omlet", "5962373"): ("sade olarak yapılabilen veya içine peynir, sebze, kıyma vb. katılarak ",),
    ("palyaço", "5656180"): (", komik hikayeler anlatan",),
    ("paraşüt", "5961184"): ("Hava taşıtından, ", "atılan bir cismin veyahut "),
    ("penguen", "5918755"): ("penguengillerden, ", "sırtı kara, göğsü ak, ", ", karabat"),
    ("petrol", "5955191"): ("Yoğunluğu 0,8-0,95 arasında olabilen, ", "kendisine özgü kokusu olan, "),
    ("pizza", "5960053"): ("üzerine konulmak üzere, ", ", mantar, ançuez, çeşitli et ve sebze türleri"),
    ("salata", "5962980"): ("yağ, limon vb. maddeler konulan, ",),
    ("sanayi", "5920398"): (", enerji kaynaklarını yaratmak", ", endüstri, işleyim, uran"),
    ("savcı", "5677339"): (" ve yararına", "kamu haklarını ve hukuku yerine getirmek üzere "),
    ("sendika", "5921105"): ("çalışma ilişkilerinde, ortak ", " ve geliştirmek", "tüzel kişiliğe sahip "),
    ("sincap", "5918518"): (", değin, deyin, çekelez",),
    ("smokin", "5971309"): ("Gece ziyafetlerinde galalarda ve gece eğlencelerinde ",),
    ("sorumlu", "5920057"): (", mesul, mesuliyetli",),
    ("sosis", "4213284"): ("kürlenmiş ", "ya tam ya da yarı pişirilerek "),
    ("süreç", "4250338"): ("aralarında birlik olan veya ",),
    ("şahin", "5964930"): (" (Accipitridae) 50-55 cm uzunluğunda",),
    ("şantaj", "5956183"): (" veya açığa vurma",),
    ("şehir", "5956203"): ("genellikle tarımsal etkinliklerin olmadığı ", ", kent, site"),
    ("şemsiye", "5919961"): ("bir sapın üzerinde esnek tellere gerilmiş, ", "taşınabilir "),
    ("tahıl", "5972731"): (", hububat, takıl",),
    ("tarikat", "4868440"): ("Birtakım yorum ve uygulama farklılıklarına dayanan, ", "bazı esaslarla birbirinden ayrılan "),
    ("testere", "5959323"): ("genelde ", "üçgen biçiminde "),
    ("titan", "5960071"): ("atom ağırlığı 47,90 olan, özellikleri bakımından silisyumla kalaya yaklaşan, yoğunluğu 4,5 olan, 1675° C ye doğru eriyen, ", " Kısaltması Ti"),
    ("tuğla", "5960904"): ("güneşte kurutulduktan sonra özel ocaklarda ",),
    ("tünel", "5919487"): (", genellikle dağların içinde",),
    ("utangaç", "5970275"): (", rahat konuşamayan ve rahat davranamayan",),
    ("vicdan", "5919482"): ("kişiyi kendi davranışları hakkında bir yargıda bulunmaya iten, ", " dolaysız ve kendiliğinden"),
    ("virüs", "5972350"): (" ve ancak elektron mikroskobunda görülebilen",),
    ("vitamin", "5927430"): ("vücutta genellikle yapılmayan, yağda veya suda çözünebilme özelliği olan, ",),
    ("yarasa", "5905398"): ("Yarasalardan, ", "vücudu yumuşak sık kıllarla kaplı, iskeletleri hafif yapılı, "),
    ("yargıç", "5683256"): ("yasaya aykırı davranışlarda veya uyuşulmayan işlerde ",),
}


@dataclass(frozen=True)
class WikiPage:
    text: str
    revision: str
    redirect: str | None


@dataclass(frozen=True)
class Definition:
    meaning: str
    title: str
    revision: str
    via_title: str | None = None
    via_revision: str | None = None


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


def turkish_senses(wikitext, legacy=False, include_spelling=False, recovery=False):
    lines = wikitext.splitlines()
    # Some Turkish-only pages omit the language heading but still mark their noun explicitly.
    turkish = (recovery and "{{tr-ad}}" in wikitext
               and not any(LANG_HEADING.fullmatch(line) for line in lines))
    proper_noun = False
    for line in lines:
        heading = LANG_HEADING.fullmatch(line)
        if heading:
            if turkish:
                break
            turkish = heading[1] == "Türkçe"
        if not turkish:
            continue
        if recovery and re.match(r"^===[^=]", line):
            proper_noun = bool(re.fullmatch(r"===[ \t]*Özel ad[ \t]*===[ \t]*", line))
        if proper_noun:
            continue
        if line.startswith("# "):
            yield line[2:]
        elif not legacy and re.match(r"^#[^#*:;\s]", line):
            yield line[1:]
        elif include_spelling and re.match(r"^\s*\{\{(?:yanlış yazım|imla hatası|eski yazım)\|", line, re.I):
            yield line


def turkish_definition(wikitext, title, legacy=False, recovery_revision=None, synonym=None):
    headword = title.translate(TR_LOWER).lower()
    stem = headword[:-1] + {"p": "b", "ç": "c", "t": "d", "k": "ğ"}.get(
        headword[-1], headword[-1]
    )
    possessive_forms = {stem + suffix for suffix in "ıiuü"}
    for raw in turkish_senses(wikitext, legacy=legacy, recovery=recovery_revision is not None):
        labels = LABELS.match(raw)
        if labels and UNSUITABLE_LABEL.search(labels[0]):
            continue
        if recovery_revision is not None:
            # Inline example markup and a stray leading bracket occur in the source dump.
            raw = raw.split("::", 1)[0]
            start = labels.end() if labels else 0
            raw = raw[:start] + re.sub(r"^\[(?=[A-ZÇĞİÖŞÜ])", "", raw[start:])
        text = clean_markup(raw)
        if UNSUITABLE_TEXT.search(text):
            continue
        if synonym is not None:
            text, separator, alias = text.strip(" .").rpartition(", ")
            if not separator or alias != synonym:
                continue
        normalized = " ".join(text.translate(TR_LOWER).lower().split()).strip(" .")
        parts = normalized.split()
        circular_compound = len(parts) == 2 and (
            parts[0] == headword or parts[1] in possessive_forms
        )
        if (normalized == headword or DEPENDENT_DEFINITION.match(normalized)
                or (not legacy and (normalized.startswith("yoluyla ")
                                    or " bu tür malzeme" in normalized
                                    or (len(parts) <= 3 and parts and parts[-1] in possessive_forms)))
                or normalized in {"renk ismi", "renk adı"}
                or circular_compound):
            continue
        definition = format_definition(text, "tr")
        if not definition and recovery_revision is not None:
            definition = shorten_turkish_sense(text, title, recovery_revision)
        if definition:
            return definition
    return None


def shorten_turkish_sense(text, title, revision):
    omissions = SENSE_OMISSIONS.get((title, revision))
    if not omissions:
        return None
    text = " ".join(text.split())
    for span in omissions:
        if text.count(span) != 1:
            return None
        text = text.replace(span, "", 1)
    return format_definition(text, "tr")


def wiki_pages(path, wanted):
    with bz2.open(path) as stream:
        events = ET.iterparse(stream, ("start", "end"))
        _, root = next(events)
        namespace = root.tag.split("}")[0] + "}"
        for event, page in events:
            if event != "end" or page.tag != namespace + "page":
                continue
            title = page.findtext(namespace + "title")
            if wanted(title) and page.findtext(namespace + "ns") == "0":
                revision = page.find(namespace + "revision")
                redirect = page.find(namespace + "redirect")
                yield title, WikiPage(
                    revision.findtext(namespace + "text", default=""),
                    revision.findtext(namespace + "id"),
                    redirect.get("title") if redirect is not None else None,
                )
            root.remove(page)


def fold_accents(title):
    return title.translate(TR_LOWER).lower().translate(ACCENTS)


def reference_titles(page):
    if page.redirect:
        yield page.redirect.split("#", 1)[0]
        return

    def title_from(value):
        value = clean_markup(value).strip(" .:;–—")
        return value.split("#", 1)[0].replace("_", " ").strip()

    for raw in turkish_senses(page.text, include_spelling=True):
        labels = LABELS.match(raw)
        if (labels and (UNSUITABLE_LABEL.search(labels[0]) or FIGURATIVE_LABEL.search(labels[0]))
                or UNSUITABLE_TEXT.search(clean_markup(raw))):
            continue
        for template in TEMPLATE.finditer(raw):
            name, *params = (part.strip() for part in template[0][2:-2].split("|"))
            if name.casefold() not in REFERENCE_TEMPLATES:
                continue
            values = [value for value in params if value and value != "tr" and "=" not in value]
            if values:
                yield from filter(None, map(title_from, values))
        text = " ".join(clean_markup(raw).split()).strip(" .;:!?–—,")
        pointer = POINTER_TEXT.match(text)
        link_only = WIKI_LINK.fullmatch(raw[(labels.end() if labels else 0):].strip(" ."))
        if pointer or REFERENCE.fullmatch(text) or link_only:
            link = WIKI_LINK.search(raw)
            if link:
                yield link[1].split("|", 1)[0].split("#", 1)[0]
            elif pointer:
                yield from filter(None, [title_from(pointer[1])])


def turkish_definitions(path, words):
    lower_titles = {word: word.translate(TR_LOWER).lower() for word in words}
    folded_titles = set(lower_titles.values())
    synonym_sources = set(REVERSE_SYNONYMS.values())
    pages = dict(wiki_pages(path, lambda title: fold_accents(title) in folded_titles or title in synonym_sources))
    accent_matches = defaultdict(list)
    for title in pages:
        accent_matches[fold_accents(title)].append(title)

    found, new, unresolved, references = {}, {}, {}, {}
    for word in sorted(words):
        title = lower_titles[word]
        capitalizations = [title, word[0] + title[1:], word]
        exact = list(dict.fromkeys(t for t in capitalizations if t in pages))
        common = pages.get(title)
        if common and TURKISH_HEADING.search(common.text):
            exact = [title]
        accented = sorted(
            (alias for alias in accent_matches[title] if alias not in capitalizations),
            key=lambda alias: (alias != alias.translate(TR_LOWER).lower(), alias),
        )

        def select(titles, legacy=False):
            for source in titles:
                page = pages[source]
                meaning = turkish_definition(page.text, source, legacy=legacy)
                if meaning:
                    return Definition(meaning, source, page.revision)

        # Keep production definitions already suitable in the exact heading.
        previous = select(exact, legacy=True)
        if previous:
            found[word] = previous
            continue
        direct = select(exact)
        if direct:
            found[word] = direct
            new[word] = "boşluksuz Viki anlam satırı"
            continue
        variant = select(accented)
        pointers = [(source, pointer) for source in (exact if variant else [*exact, *accented])
                    for pointer in reference_titles(pages[source])
                    if pointer != source and (source, pointer) not in AMBIGUOUS_POINTERS]
        if pointers:
            references[word] = list(dict.fromkeys(pointers))
        if variant:
            found[word] = variant
            new[word] = "şapka farkı"
        elif pointers:
            unresolved[word] = "Gönderme var, hedefte uygun doğrudan anlam yok"
        elif common and TURKISH_HEADING.search(common.text) and set(capitalizations[1:]) & pages.keys():
            unresolved[word] = "Küçük harfli anlam uzun veya yetersiz; büyük harfli eşsesli ayrı"
        elif accented:
            unresolved[word] = "Şapkalı başlık var, uygun anlam yok"
        elif not exact:
            unresolved[word] = "Vikisözlük maddesi yok"
        elif all(not TURKISH_HEADING.search(pages[source].text) for source in exact):
            unresolved[word] = "Türkçe dil bölümü yok"
        else:
            unresolved[word] = "Türkçe anlam 110 karakter, biçim veya içerik filtresini geçmedi"

    wanted = {target for pointers in references.values() for _, target in pointers} - pages.keys()
    if wanted:
        print("Vikisözlük göndermeleri işleniyor…", flush=True)
        pages.update(wiki_pages(path, wanted.__contains__))
    for word, pointers in references.items():
        for via, title in pointers:
            if word in found and fold_accents(title) == lower_titles[word]:
                # This spelling is already covered by the direct variant.
                continue
            page = pages.get(title)
            meaning = turkish_definition(page.text, title) if page else None
            if meaning:
                found[word] = Definition(meaning, title, page.revision, via, pages[via].revision)
                new[word] = "tek adımlı Vikisözlük göndermesi"
                unresolved.pop(word, None)
                break

    for word in list(unresolved):
        title = lower_titles[word]
        page = pages.get(title)
        if not page:
            continue
        meaning = turkish_definition(page.text, title, recovery_revision=page.revision)
        if meaning:
            found[word] = Definition(meaning, title, page.revision)
            new[word] = "Türkçe madde onarımı veya kısaltması"
            unresolved.pop(word)
            continue
        source_title = REVERSE_SYNONYMS.get(title)
        source = pages.get(source_title)
        if source:
            meaning = turkish_definition(source.text, source_title, synonym=title)
            if meaning:
                found[word] = Definition(meaning, source_title, source.revision, title, page.revision)
                new[word] = "Vikisözlük maddesindeki açık eş anlam"
                unresolved.pop(word)

    return found, new, unresolved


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
                            offset = line[:8].decode("ascii")
                            # COMET's only WordNet 3.0 sense exceeds the UI limit.
                            if (pos, offset) == ("noun", "09251407"):
                                gloss = gloss.removeprefix("(astronomy) ").replace("relatively ", "", 1)
                                gloss = gloss.replace("extraterrestrial ", "", 1)
                            glosses[pos, offset] = format_definition(gloss, "en")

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


def wiki_link(title, revision):
    return f"https://tr.wiktionary.org/wiki/{quote(title)}?oldid={revision}#Türkçe"


def write_coverage(targets, definitions, turkish, new, unresolved, dump, wordnet):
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

    previous = len(turkish) - len(new)
    required = (len(targets["tr"]) * 97 + 99) // 100
    lines.extend(["", "## Türkçe kapsamındaki artış", "",
                  f"Birebir başlıklardaki önceki üretim {previous} anlam veriyordu. {len(new)} anlam eklendi.", "",
                  "| Yöntem | Eklenen |", "| --- | ---: |"])
    for method in sorted(set(new.values())):
        lines.append(f"| {method} | {sum(value == method for value in new.values())} |")
    if len(definitions["tr"]) < required:
        lines.extend([
            "", f"%97 eşiği için {required - len(definitions['tr'])} ek anlam gerekiyor. "
            "Aşağıdaki maddelerde doğrudan veya tek adımlı başvuru ile uygun kısa anlam bulunamadı. "
            "110 karaktere sığmayan anlamlar ortadan kesilmedi. Anlamı değiştiren "
            "mecaz veya eşsesli göndermeler elendi.",
        ])

    lines.extend(["", "## Türkçe listesinde anlamı bulunamayan kelimeler", "",
                  "| Neden | Sayı | Kelimeler |", "| --- | ---: | --- |"])
    by_reason = defaultdict(list)
    for word in sort_words(unresolved, "tr"):
        by_reason[unresolved[word]].append(word)
    for reason, words in sorted(by_reason.items()):
        lines.append(f"| {reason} | {len(words)} | {', '.join(words)} |")

    lines.extend(["", "## İngilizce listesinde anlamı bulunamayan kelimeler", ""])
    missing = sort_words(targets["en"] - definitions["en"].keys(), "en")
    lines.extend(["```text", *missing, "```"] if missing else ["Yok."])

    lines.extend(["", "## Kaynak arşivlerinin SHA-256 özetleri", ""])
    for path in (dump, wordnet):
        with path.open("rb") as stream:
            digest = hashlib.file_digest(stream, "sha256").hexdigest()
        lines.append(f"- `{path.name}` · `{digest}`")

    variants = []
    for word in sort_words(turkish, "tr"):
        entry = turkish[word]
        if entry.title != word.translate(TR_LOWER).lower() or entry.via_title:
            source = f"[{entry.title}]({wiki_link(entry.title, entry.revision)})"
            if entry.via_title:
                source = f"[{entry.via_title}]({wiki_link(entry.via_title, entry.via_revision)}) → {source}"
            variants.append(f"- **{word}** — {source}")
    lines.extend(["", "## Küçük harfli biçimden farklı Vikisözlük başlıkları ve göndermeler", ""])
    lines.extend(variants or ["Yok."])

    lines.extend(["", *audit_lines(WORDS)])
    sample = random.Random(SAMPLE_SEED).sample(sorted(new), min(30, len(new)))
    lines.extend([
        "", "## Yeni Türkçe anlamlardan rastgele örneklem", "",
        f"Yalnızca bu üretimde eklenen anlamlar arasından seçim yapıldı. Rastgelelik tohumu `{SAMPLE_SEED}`.", "",
    ])
    for word in sort_words(sample, "tr"):
        entry = turkish[word]
        lines.append(f"- **{word}** — {entry.meaning} [{entry.title}]({wiki_link(entry.title, entry.revision)})")
    write_text(DOCS / "definitions-coverage.md", "\n".join(lines) + "\n")


def apply_overrides(entries, words, path):
    """Apply hand-picked definitions for words in the supplied set."""
    if not path.exists():
        return 0
    count = 0
    for line in path.read_text(encoding="utf-8").splitlines():
        if not line.strip() or line.startswith("#"):
            continue
        word, meaning = line.split("	", 1)
        if word in words:
            entries[word] = meaning.strip()
            count += 1
    return count


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--tr-only", action="store_true", help="İngilizce çıktı dosyasını yeniden yazma")
    args = parser.parse_args()
    dump = download(DUMP_URL)
    wordnet = download(WORDNET_URL)
    targets = {language: target_words(language) for language in ("tr", "en")}
    print("Vikisözlük işleniyor…", flush=True)
    turkish, new, unresolved = turkish_definitions(dump, targets["tr"])
    if args.tr_only:
        rows = (WORDS / "en/definitions.txt").read_text(encoding="utf-8-sig").splitlines()
        english = {word: meaning for word, _, meaning in (row.partition("\t") for row in rows)
                   if word and meaning}
    else:
        print("WordNet işleniyor…", flush=True)
        english = english_definitions(wordnet, targets["en"])
        daily = set(load_calendar(WORDS / "en/daily_5.txt", "en"))
        print(f"en: {apply_overrides(english, daily, OVERRIDES['en'])} elle düzeltilmiş anlam", flush=True)
    definitions = {
        "tr": {word: entry.meaning for word, entry in turkish.items()},
        "en": english,
    }
    print(f"tr: {apply_overrides(definitions['tr'], targets['tr'], OVERRIDES['tr'])} elle düzeltilmiş anlam", flush=True)
    if not all(definitions.values()):
        raise SystemExit("Kaynaklardan en az biri hiç anlam üretmedi.")
    for language, entries in definitions.items():
        if args.tr_only and language == "en":
            continue
        content = "".join(f"{word}\t{entries[word]}\n" for word in sort_words(entries, language))
        write_text(WORDS / language / "definitions.txt", content)
        print(f"{language}: {len(entries)}/{len(targets[language])}", flush=True)
    write_coverage(targets, definitions, turkish, new, unresolved, dump, wordnet)


if __name__ == "__main__":
    main()
