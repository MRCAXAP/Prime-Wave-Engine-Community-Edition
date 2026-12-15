# Building and running

## Requirements
- Core library and tests: **.NET 8 SDK** on Windows, Linux or macOS.
- Editor: **Windows 10/11** + .NET 8 SDK (target `net8.0-windows`, WinForms). NuGet packages restored automatically: NAudio 2.2.1, Vortice.Direct2D1 / Direct3D11 / DirectWrite / DXGI 3.6.2. A GPU with Direct3D 11 is needed.
- Optional: Python 3 for `Tools/GenHostNames.py`.

## Commands
```
dotnet build PrimeWaveEngine.csproj -c Release   # editor + Core
dotnet run   --project PrimeWaveEngine.csproj    # start the editor
cd Tests && dotnet run                           # core tests (no window, no packages)
```
Visual Studio 2022: open `PrimeWaveEngine.csproj`, press F5.

The `assets/` folder is found next to the exe, or above `bin\Debug\...` when started from Visual Studio. Missing assets are replaced by built-in pictures. `assets/ASSETS_BUILD_LIST.txt` is rewritten at every build and is ignored by Git.

## Offline NuGet
The tests need no packages. Without internet put a `nuget.config` with `<packageSources><clear /></packageSources>` above `Tests/` and `Core/`.

## Settings and logs
Per-user settings and `crash.log` are written under `%APPDATA%\PrimeWave`, never into the repository.

## Verification status of this release
See [EDITION_DIFFERENCES.md](EDITION_DIFFERENCES.md#verification).
