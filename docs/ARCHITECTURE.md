# Architecture

```
Editor (Windows, WinForms)                 Core (PrimeWave.Core, any OS)
 Program.cs  launcher, editor, scene,  --> Game.cs      game runtime: objects, module instances, messages, lighting, audio math
             module editor, game window    Script.cs    PWS interpreter (lexer, parser, evaluator, error hints)
 Gfx.cs      Direct2D drawing             Model.cs     project data: Proj, SceneData, SObj, Mod, Graph ...
 DirectXBackend.cs  IRenderBackend impl.  Physics.cs   2D physics (sweep and prune, sequential impulses)
 Audio.cs    NAudio mixer (IAudioEngine)  Particles.cs  particle simulation (drawing: ParticleDraw.cs)
 CodeEditor.cs  script editor control     RenderCore.cs render API contract (Graphics, Camera, IRenderBackend)
 AchUi.cs / AndroidUi.cs  editor panes    AchCore.cs / AndroidCore.cs  achievements, touch state, Android check
 EditorUi.cs  debug menu, theme, tabs    CodeSyntax.cs highlighter, HostNames.cs engine function names (generated)
 Loc.cs      localization, Ver, settings  Services.cs  what a platform must provide to the Core
 Extras.cs   splash, logs, crash, version info
```

**Rule of thumb:** anything that needs Windows, DirectX or NAudio lives in the editor project; everything else lives in `Core/`, which has no UI and is covered by `Tests/`. The editor references Core; Core never references the editor.

**Data flow:** project folder (`project.json`, `objects/*.json`, `modules/*.pws`, `Assets/`) is loaded into `Proj` → the editor edits it → on Run, `Game` creates one runtime instance per module and executes PWS → drawing goes through `Graphics.*` / `Camera.*` → `IRenderBackend` (DirectX on Windows) and the `IAudioEngine`.

## Safe places to add things
- **New engine function for PWS:** add a `case` in `Game.Host` (Core/Game.cs), regenerate `Core/HostNames.cs` (`python Tools/GenHostNames.py`), add a check in `Tests/GameTests.cs`.
- **New language feature:** `Core/Script.cs`; add checks in `Tests/Main.cs`.
- **New Fragment (visual block):** the Fragments table (`Frg`) in `Program.cs`; it must map to one line of PWS.
- **New UI language:** the table in `Loc.cs` (English text → Russian, Ukrainian).
- **New renderer backend:** implement `IRenderBackend` from `Core/RenderCore.cs`.
- **New asset icon:** drop a PNG into `assets/icons/` (see `_ICON_NAMES.txt`).
- **Syntax highlighting:** `Core/CodeSyntax.cs`.

Keep the Core / editor split; do not add WinForms or DirectX types to `Core/`.
