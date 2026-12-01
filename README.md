# Baristack

[![Core tests](https://github.com/ludioo/baristack-showcase/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/ludioo/baristack-showcase/actions/workflows/ci.yml)

Baristack is a portrait color-sort puzzle made in Unity 6.3 LTS. Tap a cup, then tap a second cup to pour the matching top layers. Serve the order when every cup is empty or full of a single drink.

This repository contains the Unity source and tests for the 1.0.0 portfolio release.

<img src="docs/media/l001-gameplay.png" alt="Level 1 in Baristack, showing four cups with layered drinks and the Undo, Restart, Hint and Extra Cup controls" width="270">

| Play | Release status |
|---|---|
| WebGL in a browser | [Play Baristack on itch.io](https://barkahmauludi.itch.io/baristack) |
| Signed Android APK | Download `baristack-1.0.0.apk` from the same itch.io page |
| Portfolio embed | [Play Baristack on the portfolio](https://www.barkahmauludi.com/games/baristack) |
| Gameplay demo | [Watch the 34-second demo on YouTube](https://www.youtube.com/watch?v=mj8Q9gUM3mw) |

Android uses Google test ads. WebGL uses demo ads. Remove Ads (Demo) simulates ownership with no payment. itch.io is the sole Android distribution channel. Progress may fail to persist when the WebGL game runs inside a Safari iframe. [Unity browser compatibility](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/intro/browsercompatibility)

## Play

- Solve 30 orders with up to seven drinks. The first three levels introduce the controls.
- Use Undo or Restart to recover from a move. Spend a hint to see a legal pour or use the rewarded +Cup booster for an extra empty cup.
- Earn coins and stars, unlock levels, and continue from saved progress.
- Use drink symbols, Reduce Motion, and sound and vibration settings to adjust feedback.

## What this project demonstrates

- **One set of puzzle rules.** The Unity game and the .NET test project exercise the same engine-free C# Core.
- **Reproducible level content.** The seeded generator searches for boards in a target par range. The validator checks drink counts, capacity, solvability, and the stored minimum move count. [Level catalog and par](docs/levels.md)
- **Platform-specific services.** Android wires in AdMob, Firebase Analytics, and Remote Config with bundled defaults. WebGL uses local configuration and demo ads. The game consumes service interfaces.
- **Performance measurement.** The case study covers Editor allocations, Android input feedback on BlueStacks and the remaining performance gaps. [Case study](docs/case-study.md)

```mermaid
flowchart LR
    Game["Game · Unity UI and presentation"] --> Core["Core · puzzle, solver, economy"]
    Game --> Services["Services · ads, save, config, analytics"]
    Services --> Core
    Editor["Editor · level generation and validation"] --> Core
    Tests[".NET tests and GitHub Actions"] --> Core
```

| Path | Contents |
|---|---|
| `Assets/_Project/Scripts/Core/` | Pour rules, search, level data, and economy |
| `Assets/_Project/Scripts/Game/` | Bootstrap, input, boards, animation, and screens |
| `Assets/_Project/Scripts/Services/` | Platform adapters and save storage |
| `Assets/_Project/Content/Levels/` | Data for all 30 levels |
| `Assets/_Project/Tests/` and `tools/CoreTests/` | Unity tests and the linked .NET test project |
| `docs/` | The [case study](docs/case-study.md), level catalog, and gameplay image |

## Tests and coverage

| Suite | Result |
|---|---|
| .NET Core and format check | 105 passed. Format check passed. |
| Unity EditMode | 120 passed, 1 explicit skip (`SevenDrinkSmoke`) |
| Unity PlayMode | 37 passed |
| Unity line coverage · `Baristack.Core` | 81.32% (727/894 coverable lines), above the ≥70% project goal |

The same Core tests run inside Unity EditMode and through .NET. The suite counts share those tests. Unity Code Coverage 1.3.0 merged EditMode and PlayMode results with an exact `Baristack.Core` assembly filter. [Batchmode coverage](https://docs.unity3d.com/Packages/com.unity.testtools.codecoverage@1.3/manual/CoverageBatchmode.html)

Install .NET 10 to run the engine-free tests from the repository root.

```sh
dotnet test tools/CoreTests/CoreTests.csproj
```

To open the Unity project, install Unity `6000.3.16f1` and fetch the pinned dependencies first. Run the following on Windows with the Editor closed, or use `bash tools/fetch-google-packages.sh` to fetch the dependencies on macOS or Linux. On Windows, set `UNITY_EXE` to the Editor executable if Unity Hub uses a custom install path.

```powershell
.\tools\fetch-google-packages.ps1
.\tools\run-unity-tests.ps1
```

Open the project through Unity Hub and play the Boot scene. Android Firebase integration requires your own Firebase configuration. The browser build is available through the Play links above.

## Performance snapshot

| Sample | Environment | Measured | Budget |
|---|---|---|---|
| L001 idle GC | Unity Editor | 0 B for 93 consecutive frames | 0 B per frame |
| L001 settled frame time | BlueStacks Pie 64-bit · baseline Development APK | 33.45 ms average | ≤16.6 ms |
| L030 Hint solver | BlueStacks Pie 64-bit · baseline Development APK | 545.80 ms | ≤100 ms |
| L005 first feedback | BlueStacks Pie 64-bit · follow-up Development APK | 47–76 ms select and 50–68 ms pour | ≤100 ms |
| Compressed files | CL5.1 WebGL candidate | 12.20 MiB | ≤15 MiB |
| Signed universal APK | CL5.1 Android candidate | 43.14 MiB | ≤40 MiB, exception accepted for v1.0.0 |

The BlueStacks samples describe emulator behavior. Physical Android performance and vibration remain unverified. [Case study](docs/case-study.md)

## Credits

Barkah Mauludi created Baristack. Kenney provided CC0 art and audio. Fredoka uses SIL OFL 1.1. DOTween by Demigiant powers tweens. Original project code is MIT. [License](LICENSE) · [Third-party notices](Assets/_Project/ThirdPartyNotices.md)
