# 🧩 Wordys

**English** · [Türkçe](README.tr.md)

A Wordle-style word puzzle for Android, built with **Unity** and **C#**. Guess the hidden word in six tries using colour clues, then keep going with a journey of thousands of levels, a daily word, themes, quests and a Word Chain mode. Turkish and English, fully playable offline.

---

## 📸 Screenshots

<table>
<tr><td align="center" width="25%"><img src="docs/store/final/en_01.png" width="200"><br><sub>Find the hidden word</sub></td><td align="center" width="25%"><img src="docs/store/final/en_02.png" width="200"><br><sub>Daily Word</sub></td><td align="center" width="25%"><img src="docs/store/final/en_03.png" width="200"><br><sub>Journey & chapter chests</sub></td><td align="center" width="25%"><img src="docs/store/final/en_04.png" width="200"><br><sub>Word meanings</sub></td></tr>
<tr><td align="center" width="25%"><img src="docs/store/final/en_05.png" width="200"><br><sub>Weekly quests</sub></td><td align="center" width="25%"><img src="docs/store/final/en_06.png" width="200"><br><sub>11 themes</sub></td><td align="center" width="25%"><img src="docs/store/final/en_07.png" width="200"><br><sub>Game Modes</sub></td><td align="center" width="25%"><img src="docs/store/final/en_08.png" width="200"><br><sub>Hints</sub></td></tr>
</table>

---

## 🎮 Features

- **Journey:** thousands of levels from 4 to 7 letters, a chapter chest every 25 levels, a hard level every 10.
- **Daily Word:** the same word for everyone, with a shareable result and streaks.
- **Game Modes:**
  - *Free Play:* unlimited games in every word length you have unlocked.
  - *Word Chain:* each word starts with the last letter of the previous one. Daily Chain (one attempt a day), Classic, Timed, Endless and Versus Computer, with an on-screen keyboard, scoring and records.
- **Hints:** reveal a letter or eliminate wrong letters.
- **11 themes** with their own tile effects, a try-before-you-buy trial and coin or store purchase.
- **Weekly quests, achievements, daily rewards and a coin economy.**
- **My Words:** every word you find, with its meaning.
- **Turkish and English:** each language has its own journey and word lists.
- Detailed statistics, adjustable frame rate (30 / 60 / 120).

---

## 🛠 Tech

| Area | Choice |
|---|---|
| Engine | Unity 6000.3.8f1 |
| Language | C# |
| UI | Built in code (`AppUI`, `UIKit`), no scene-authored screens |
| Game rules | Pure C# in `Wordys.Core`, no Unity dependency, tested with `dotnet test` |
| Services | Firebase Analytics, AdMob, Unity IAP |
| Save | Single JSON save file, normalised on load so older saves keep working |

---

## 📂 Project structure

```
Assets/Scripts/Core/     Game rules and save data (pure C#, shared with the tests)
Assets/Scripts/AppUI/    Screens, popups and the UI kit
Assets/Scripts/DevTools/ Development-only tools (screenshot and feature tours)
Assets/Resources/Words/  Word lists per language
Tests~/                  Core unit tests (NUnit)
tools/                   Word list builder, compile and analytics checks
docs/                    Plans, task cards, analytics events, store listing
```

---

## 🚀 Run the project

1. Clone the repository.
2. Add the folder in **Unity Hub** and open it with **Unity 6000.3.8f1**.
3. Open `Assets/Scenes/GameScene` and press Play.

`google-services.json` and the release keystore are not part of the repository, so analytics and signed builds need your own.

### Tests and checks

```
dotnet test Tests~/Wordys.Core.Tests    # core rules and save compatibility
python tools/check_analytics.py         # every logged event is documented
python tools/unity_compile_check.py     # compile the game scripts without opening Unity
```

---

## 📌 Status

Android release in preparation. Version 1.0 focuses on the journey, daily word, themes and Word Chain. Next up: 1.0.1 polish and device feedback.

---

## 👨‍💻 Author

**Umut Yeşilyurt** · Game Developer
GitHub: https://github.com/Umutys61
