# First steps for new contributors

1. Build and run the tests (`cd Tests && dotnet run`, expect `350 passed, 0 failed`).
2. Read [ARCHITECTURE.md](ARCHITECTURE.md).
3. Pick a small task: fix a typo in a PWS error message, add a missing translation in `Loc.cs`, add a PWS function, add a test.
4. Create a branch, make the change, run the tests, open a Pull Request using the template.
5. Large changes: open an Issue first (CONTRIBUTING.md 3.2).

Code style: follow the surrounding code; comments in English that explain *why* and *how*; no personal notes or TODOs without an Issue number.
