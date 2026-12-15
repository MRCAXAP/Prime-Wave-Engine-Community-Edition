# Prime Wave Engine Community Edition (PWE CE)

**Version 0.1 Beta 1 — Based on 0.9**

PWE CE is an open, separate edition of **Prime Wave Engine**, a visual 2D game engine for Windows. You build games from modules (wire-connected blocks), the Prime Wave Script language (PWS, a small Python-like language) and a live scene editor. PWE CE is built from the Prime Wave Engine 0.9 (beta 9) sources and is meant to be read, built, modified and improved by the community.

> PWE CE is **not** a new version of the main Prime Wave Engine line. Its version number (0.1 Beta 1) is its own.

## What you can do with it

- Make complete 2D games: scenes, objects, hitboxes, built-in 2D physics (boxes and circles), particles, lighting and fog, post effects (color filter, Bloom), spatial sound.
- Program with **modules**: visual *Fragments* (one block = one line of code) and *Script* (PWS), both edit the same code.
- Script editor with syntax highlighting, live error check and "Did you mean ...?" hints.
- In-game developer console, debug menu, test run from the editor.
- Save data, scenes, HUD items and **PWE Achievements** (name, text, icon and sound; one shared notification style).
- Export finished games to an exe (build settings window).
- **Android (Beta)**: prepare games for Android — test run on a phone-sized screen, touch / swipe / pinch / on-screen stick and buttons in PWS, and a project-wide Android compatibility check.
- UI languages: English, Русский, Українська.

## How CE differs from the main edition

PWE CE does not include the proprietary components of the main Prime Wave Engine and does not give rights to them (see [CONTRIBUTING.md](CONTRIBUTING.md), section "PWE CE limitations"). What exactly differs is tracked in [docs/EDITION_DIFFERENCES.md](docs/EDITION_DIFFERENCES.md).

## Known limitations

- The editor is a **Windows** program (.NET 8, WinForms, DirectX via Vortice). The platform-independent part lives in `Core/` and builds on any OS.
- Android support is Beta: games can be prepared and checked for Android from the editor; a standalone Android player is not part of this repository yet.
- Only `Core/` is covered by automatic tests (`Tests/`, 350 checks). The editor UI is checked by hand.
- The module pack system of the main edition (importing and building packs) is not part of CE.

## Get, build and run

```
git clone https://github.com/MRCAXAP/Prime-Wave-Engine-Community-Edition.git
cd Prime-Wave-Engine-Community-Edition
dotnet run --project PrimeWaveEngine.csproj      # Windows, .NET 8 SDK
cd Tests && dotnet run                           # core tests, any OS
```

Details: [docs/BUILDING.md](docs/BUILDING.md). New to the code? Start with [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) and [docs/FIRST_STEPS.md](docs/FIRST_STEPS.md).

## Contribute or report a bug

Read [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md). Report bugs through GitHub Issues (what you did, what you expected, what happened, version from the status bar, `crash.log` if any). Send changes as Pull Requests.

## License

PWE CE is licensed under the Mozilla Public License (MPL). See the [LICENSE](LICENSE) file in the repository.
