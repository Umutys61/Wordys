# Word list sources

Answer and accepted-guess lists are produced by `tools/wordlists/build_wordlists.py` (run with `python -I`). Raw downloads live in
`tools/wordlists/sources/<name>/` (git-ignored except LICENSE files); the download URLs are in the script header.

Turkish extra accepted words (`TR_EXTRA_ALLOWED`) are hand-written in the script. Derived words (noun + -lI / -sIz / -lIk / -CI, vowel-harmonic, attested in the frequency ranking, minus the reviewed `TR_DERIVED_BLOCK`) are accepted as guesses only, never as answers. The frequency data only checks attestation; no word is copied from it.

Word Chain also loads `chain_extra.txt` for dictionary entries outside the 4–7 letter lists. The generator applies the same accepted-guess filters to these entries.

## Daily calendars

`Assets/Resources/Words/{tr,en}/daily_5.txt` contains the fixed 780-entry calendars for both languages. The first entry is assigned to 1 December 2026, and the existing sequence repeats after 780 days. The generator leaves these files alone. A future calendar can use a new effective date while retaining earlier date-to-word mappings.

| Source | URL | License | Used for |
|---|---|---|---|
| Zemberek-NLP Turkish dictionaries (`master-dictionary.dict`, `non-tdk.dict`, `tdk-obsolete.dict`, `abbreviations.dict`, `informal.dict`, `proper.dict`) | https://github.com/ahmetaa/zemberek-nlp (`morphology/src/main/resources/tr/`) | Apache License 2.0 (copyright Ahmet A. Akin, Mehmet D. Akin) | Turkish lemma (headword) list: Turkish allowed lists and answer candidates; part-of-speech tags; excluding obsolete, informal, abbreviation and proper-noun entries. Only the headword spellings are used. |
| FrequencyWords `tr_full.txt` / `en_full.txt` (2018, from OpenSubtitles) | https://github.com/hermitdave/FrequencyWords | Repo states: MIT for code, CC-BY-SA-4.0 for content | Ranking only (most common first) for TR and EN answers. No word list is copied from it. **Attribution required (below). See caveat.** |
| ENABLE word list (`enable1.txt`, via https://github.com/dolph/dictionary) | https://raw.githubusercontent.com/dolph/dictionary/master/enable1.txt | Public domain (ENABLE2K) | English dictionary: English allowed lists and answer candidates |
| LDNOOBW bad-words lists `en`, `tr` | https://github.com/LDNOOBW/List-of-Dirty-Naughty-Obscene-and-Otherwise-Bad-Words | CC-BY 4.0 | Blocklist: removes profanity/slurs from answers (and from allowed lists) |

## Attribution text (put in the game's credits / store listing)
- Turkish dictionary data: Zemberek-NLP, Apache License 2.0, (c) Ahmet A. Akin, Mehmet D. Akin.
- Word frequency data: FrequencyWords by Hermit Dave (derived from OpenSubtitles), CC BY-SA 4.0.
- English dictionary: ENABLE (public domain).
- Profanity filter list: LDNOOBW contributors, CC BY 4.0.
- Word meanings (`definitions.txt`): Turkish from Wiktionary (CC BY-SA 4.0), English from Princeton WordNet 3.0.
  Details and licence texts: `definitions-license.md`; the meanings file is an adaptation shared under CC BY-SA 4.0.

## Caveats
- FrequencyWords content is CC-BY-SA-4.0 and is itself derived from OpenSubtitles text. Only the *ordering* of
  words is used and the shipped lists are plain words, so share-alike obligations on the game are very likely not
  triggered, but this is not legal advice. If you want zero risk, replace the ranking source (the ranking is isolated
  in `build_turkish()` / `build_english()`).
- Rejected: no source whose license was unclear was used (e.g. TDK / Turkish Language Association dictionary data,
  Google/Wiktionary dumps, random GitHub Wordle lists were not used).
- Additional exclusion terms (profanity supplement, names, function words, irregular English forms) are hand-written
  in the script and are original to this project.
