# Differences from the main Prime Wave Engine

Status for 0.1 Beta 1: the code base is Prime Wave Engine 0.9 beta 9 with these changes.

| Area | In CE | Why / what changed |
|---|---|---|
| Pack system (import / build of packs, pack box) | **removed** | reserved for the main edition. Modules, scripts and projects are unaffected |
| PWE Achievements | **simplified** | name, title, description, icon, sound; one shared notification look (no per-achievement colors, border, icon side, corner, animation) |
| Dynamic light | simplified a little | no per-light soft-shadow blur ("Shadow softness"); shadows, falloff, quality, bloom are kept |
| Fog | unchanged | |
| Spatial sound | simplified a little | 5 occlusion rays instead of 7; walls, conductivity, muffling, echo are kept |
| Android, modules, PWS, physics, particles, debug tools, tests | unchanged | |

Project files keep the 0.9 beta 9 format. A 0.9 project that contains pack boxes opens in CE, the boxes become empty modules.

## Verification
Done on Linux (.NET 8.0.134): `Core` builds; `Tests` pass (353 checks before the changes, 350 after: three checks of the removed achievement options were deleted). The editor sources were only syntax-checked, without the WinForms libraries.
**Not done:** building the Windows editor (needs Windows + NuGet), starting the editor, manual checks of the editor, Android test run in the editor. Edits to `Program.cs`, `EditorUi.cs`, `AchUi.cs`, `AndroidUi.cs`, `Extras.cs`, `Loc.cs` and `PrimeWaveEngine.csproj` are therefore not fully compiled yet.
