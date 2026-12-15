# Changelog

All notable changes of Prime Wave Engine Community Edition. Versioning is separate from the main Prime Wave Engine line.

## 0.1 Beta 1 — Based on 0.9

First Community Edition, prepared from Prime Wave Engine 0.9 beta 9.

- New: edition and version identity (`Ver` in `Loc.cs`: CE 0.1 beta 1). Project files keep the 0.9 beta 9 format (`Ver.FormatVersion`), so projects stay compatible with the 0.9 line.
- Changed: Russian code comments translated to English; developer-only placeholders (Telegram link, "edit the changelog here") removed. The Settings → Updates link is now empty by default and hidden until `Ver.Link` is set.
- New: README, CONTRIBUTING, CODE_OF_CONDUCT, CHANGELOG, `.gitignore`, `docs/`, Pull Request and issue templates.
- Removed: the pack system (`Packs.cs` → renamed `EditorUi.cs`, only the debug menu, theme and tab strip stay): File → Pack Import / Build To Pack, the pack box in the module field, `.pweext` registration, the `Mod.PackFile` / `Mod.Opened` fields. Old projects that contain pack boxes open, the boxes become empty modules.
- Simplified: PWE Achievements keep name, title, description, icon and sound; per-achievement card colors, border, icon position, screen corner and animation settings were removed (one shared look in `AchCard`). Old project files with those fields still load.
- Simplified: light and sound — the per-light "Shadow softness" setting and its blur pass were removed; sound occlusion uses 5 rays instead of 7. Fog, dynamic lighting, shadows and spatial sound are otherwise unchanged.
- Removed: the disabled "Settings (not working)" context-menu stub.
- Removed: build output and the generated `assets/ASSETS_BUILD_LIST.txt` from the sources.
- Not done yet: a full code commenting pass, a Windows build and manual editor check (see docs/EDITION_DIFFERENCES.md).
