<div align="center">

<img src="docs/store/icon-512.png" alt="Wordys" width="120">

# Wordys

**Guess the hidden word. Build your journey.**

**English** · [Türkçe](README.tr.md)

<img src="https://img.shields.io/badge/Unity-6000.3.8f1-000000?logo=unity&logoColor=white" alt="Unity 6000.3.8f1">
<img src="https://img.shields.io/badge/C%23-.NET-512BD4?logo=dotnet&logoColor=white" alt="C#">
<img src="https://img.shields.io/badge/Platform-Android-3DDC84?logo=android&logoColor=white" alt="Android">
<img src="https://img.shields.io/badge/Tests-360%20passing-2EA44F" alt="360 tests passing">
<img src="https://img.shields.io/badge/Languages-TR%20%7C%20EN-blue" alt="Turkish and English">

<img src="docs/store/final/feature_en.png" alt="Wordys" width="720">

[About](#about) · [Screenshots](#screenshots) · [Game modes](#game-modes) · [Architecture](#architecture) · [Get started](#get-started)

</div>

---

## About

Wordys is a Wordle-style word puzzle for Android, built with **Unity** and **C#**. Coloured tiles give a clue after every guess; a journey of thousands of levels, a daily word, themes, quests and a Word Chain mode keep it going. Fully playable offline, in Turkish and English, with no account.

| | |
|---|---|
| 🧭 **Journey** | Thousands of levels from 4 to 7 letters, a chapter chest every 25 levels, a hard level every 10. |
| 📅 **Daily Word** | One word for everyone, with streaks and a shareable result. |
| 🔗 **Word Chain** | Five modes, an on-screen keyboard, scoring and records. |
| 🎨 **11 themes** | Own tile effects, try before you buy, coins or store purchase. |
| 🏆 **Progression** | Weekly quests, achievements, daily rewards and a coin economy. |
| 📖 **My Words** | Every word you find, with its meaning. |
| 🌍 **Two languages** | Turkish and English, each with its own journey and word lists. |

---

## Screenshots

<table>
<tr><td align="center" width="25%"><img src="docs/store/final/en_01.png" width="210"><br><sub><b>Find the hidden word</b></sub></td><td align="center" width="25%"><img src="docs/store/final/en_02.png" width="210"><br><sub><b>Daily Word</b></sub></td><td align="center" width="25%"><img src="docs/store/final/en_03.png" width="210"><br><sub><b>Journey & chapter chests</b></sub></td><td align="center" width="25%"><img src="docs/store/final/en_04.png" width="210"><br><sub><b>Word meanings</b></sub></td></tr>
<tr><td align="center" width="25%"><img src="docs/store/final/en_05.png" width="210"><br><sub><b>Weekly quests</b></sub></td><td align="center" width="25%"><img src="docs/store/final/en_06.png" width="210"><br><sub><b>11 themes</b></sub></td><td align="center" width="25%"><img src="docs/store/final/en_07.png" width="210"><br><sub><b>Game Modes</b></sub></td><td align="center" width="25%"><img src="docs/store/final/en_08.png" width="210"><br><sub><b>Hints</b></sub></td></tr>
</table>

---

## Game modes

Home → **Game Modes** opens two sections.

**Free Play** · unlimited games in every word length you have unlocked (4, 5, 6 and 7 letters).

**Word Chain** · each word starts with the last letter of the previous one.

| Mode | Rules | Reward |
|---|---|---|
| **Daily Chain** | One attempt a day, same start for everyone. 90 s, +3 s per word. Shareable result. | 30 coins |
| **Classic** | Link 4 new words, no clock. | 15 coins |
| **Timed** | 90 s, +3 s per valid word. | score ÷ 10, max 40 |
| **Endless** | 3 lives; unknown or repeated words cost one. | score ÷ 10, max 40 |
| **Versus Computer** | Take turns, 15 s per move, 3 chances. | 25 coins per win |

Chain rewards are capped at 120 coins per day. A hint costs one hint token and is disabled in the Daily Chain.

---

## Architecture

```mermaid
flowchart LR
    UI["AppUI<br/>screens, popups, UIKit"] --> Core
    Game["Game managers<br/>grid, keyboard, hints"] --> Core
    UI --> Services["Services<br/>Analytics, Ads, IAP, Share"]
    Core["Wordys.Core<br/>pure C#, no Unity"] --> Save[("save.json")]
    Tests["Tests~<br/>NUnit"] -. "dotnet test" .-> Core
```

- **`Wordys.Core`** holds the rules, scoring, economy and save data as plain C# with no Unity dependency, so it is unit-tested with `dotnet test`.
- **`AppUI`** builds every screen and popup in code from a small UI kit, which keeps themes, languages and screen sizes consistent.
- **Services** (Firebase Analytics, AdMob, Unity IAP, sharing) are separate from the game rules.
- **Save** is a single JSON file, normalised on load so older saves keep working. Compatibility has its own fixtures.

```
Assets/Scripts/Core/     Rules, economy and save data (pure C#, shared with the tests)
Assets/Scripts/AppUI/    Screens, popups and the UI kit
Assets/Scripts/DevTools/ Development-only screenshot and feature tours
Assets/Resources/Words/  Word lists per language
Tests~/                  NUnit tests for the core
tools/                   Word list builder, compile and analytics checks
docs/                    Plans, task cards, analytics events, store listing
```

**Quality gates**

| Check | Command |
|---|---|
| Core rules and save compatibility | `dotnet test Tests~/Wordys.Core.Tests` |
| Every logged analytics event is documented | `python tools/check_analytics.py` |
| Compile the game scripts without opening Unity | `python tools/unity_compile_check.py` |

---

## Get started

1. Clone the repository.
2. Add the folder in **Unity Hub** and open it with **Unity 6000.3.8f1**.
3. Open `Assets/Scenes/GameScene` and press Play.

> `google-services.json` and the release keystore are not in the repository. Analytics and signed release builds need your own.

---

## Documentation

| Document | What it covers |
|---|---|
| [`docs/PROJE-PLANI.md`](docs/PROJE-PLANI.md) | Sprints, task cards and who does what |
| [`docs/NEREDE-KALDIK.md`](docs/NEREDE-KALDIK.md) | Running progress log and decisions |
| [`docs/analitik-olaylar.md`](docs/analitik-olaylar.md) | Every analytics event and coin source |
| [`docs/ekonomi-simulasyonu.md`](docs/ekonomi-simulasyonu.md) | Coin economy simulation |
| [`docs/release-checklist.md`](docs/release-checklist.md) | Steps to release |
| [`docs/store/listing.md`](docs/store/listing.md) | Store listing text (TR / EN) |

The project documents are written in Turkish.

---

## Status

Android release in preparation. Version 1.0 centres on the journey, daily word, themes and Word Chain. Next: 1.0.1 polish and device feedback, then new Word Chain content.

---

<div align="center">

**Umut Yeşilyurt** · Game Developer
[GitHub](https://github.com/Umutys61)

</div>
