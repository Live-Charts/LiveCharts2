# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

LiveCharts2 is a cross-platform .NET charting library with a layered architecture:
- **`src/LiveChartsCore/`** — Platform-agnostic core (math, series, axes, animation). No UI dependencies. Targets `net462`, `netstandard2.0`, `net8.0`, `net8.0-windows`.
- **`src/skiasharp/LiveChartsCore.SkiaSharp/`** — SkiaSharp rendering backend implementing the core drawing abstractions.
- **`src/skiasharp/LiveChartsCore.SkiaSharp.{Platform}/`** — Platform-specific view controls (WPF, Avalonia, MAUI, Blazor, WinForms, WinUI, Eto, UNO).
- **`generators/LiveChartsGenerators/`** — Roslyn source generator for boilerplate reduction.

## Build Commands

```bash
# Core library (no workloads needed)
dotnet build src/LiveChartsCore/LiveChartsCore.csproj
dotnet build src/skiasharp/LiveChartsCore.SkiaSharp/LiveChartsCore.SkiaSharpView.csproj

# Platform-specific (examples)
dotnet build src/skiasharp/LiveChartsCore.SkiaSharp.WPF/LiveChartsCore.SkiaSharpView.Wpf.csproj
dotnet build src/skiasharp/LiveChartsCore.SkiaSharp.Avalonia/LiveChartsCore.SkiaSharpView.Avalonia.csproj

# Platform-specific solution files
dotnet build LiveCharts.WPF.slnx
dotnet build LiveCharts.Avalonia.slnx
dotnet build LiveCharts.Maui.slnx

# Target a specific framework when multi-targeting causes issues
dotnet build -f net8.0
```

MAUI/WASM projects require workloads: `dotnet workload install maui --skip-sign-check` / `dotnet workload install wasm-tools --skip-sign-check`. Core and desktop projects (WPF, Avalonia, WinForms) do not.

## Testing

```bash
# Unit tests (MSTest) — primary test suite
dotnet test --project tests/CoreTests/CoreTests.csproj --framework net8.0

# Snapshot tests (image comparison, net10.0 only)
dotnet test --project tests/SnapshotTests/SnapshotTests.csproj

# UI tests via Factos: set `appToRun` (and `tf` for maui/uno) in tests/UITests/Program.cs, then
dotnet run --project tests/UITests/
```

The repo uses Microsoft.Testing.Platform (`global.json`), so pass the project with `--project`; `dotnet test <folder>` fails on some 10.0 SDKs. In Debug, `tests/UITests/Program.cs` replaces the command-line arguments with `appToRun`, so `-- --select <app>` has no effect locally. App ids are listed in the `toTest` table there (`avalonia-desktop`, `wpf-net10`, `winui`, `maui`, …). The Release configuration tests the packed NuGet packages and is meant for CI.

Tests use `CoreMotionCanvas.IsTesting = true` to disable animations. UI tests are defined in `tests/SharedUITests/` (shared project) and run against each platform via the Factos orchestrator in `tests/UITests/`.

## Running Samples

```bash
dotnet run --project samples/WPFSample/WPFSample.csproj
dotnet run --project samples/AvaloniaSample/AvaloniaSample.csproj
dotnet run --project samples/ConsoleSample/ConsoleSample.csproj
```

Sample ViewModels live in `samples/ViewModelsSamples/` and are shared by the MVVM platforms (WPF, Avalonia, MAUI, WinUI, Uno), whose XAML views bind to them. Each platform sample creates its own views. `samples/ViewModelsSamples/Index.cs` lists all available sample paths.

**WinForms, Eto and Blazor samples do not use the view model.** Those platforms are not MVVM: their views are plain, self-contained code with the data written inline (arrays, collections, series with `Name` and `Values` set directly), never `new ViewModel()` to copy data out of it. They must still draw the same chart as the XAML sample, with the same values, series names and visible options, because the docs show one image per sample next to each platform's code. Shared classes in `ViewModelsSamples` that are not the view model (a custom tooltip, legend or geometry, a resource file) may be used. `Test/` and `VisualTest/` samples are UI test fixtures and follow their own needs.

## Architecture Details

**Rendering pipeline**: Data → Core series engine (measurement, layout) → SkiaSharp drawables → Platform-native surface. The core is rendering-agnostic — `samples/VorticeSample/` demonstrates using DirectX instead of SkiaSharp.

**Shared projects**: `src/skiasharp/_Shared/`, `_Shared.Xaml/`, `_Shared.WinUI/` contain code shared across platform views via MSBuild linked files (configured in `build/*.Build.props`).

**Code generation**: `LiveChartsGenerators` is a Roslyn analyzer/generator. Controlled by `UseNuGetForGenerator` in `Directory.Build.props` (default: `true` = NuGet package).

**Key build properties** (`Directory.Build.props`):
- `UseNuGetForSamples`: `false` during development (project references), `true` for CI/release
- `UITesting`: set to `true` to include shared UI tests in sample projects
- `GPU`, `VSYNC`, `Diagnose`: rendering mode overrides for testing

## Code Style

Based on [.NET Runtime coding style](https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md) with these exceptions (enforced via `.editorconfig`):
- `var` is freely used everywhere (not restricted to explicit right-hand types)
- Single-line `if` without braces is preferred when the line is short; break long lines rather than adding braces
- Private fields: `_camelCase`, static private: `s_camelCase`, constants: `PascalCase`
- 4-space indentation, Allman braces, LF line endings

**File naming is critical**: file names must match the class name exactly (`Hello<T>` → `Hello.cs`). Generic and non-generic with the same name go in the same file (only when related by inheritance). This is required for automatic documentation generation.

## Key Constraints

- **Never add platform-specific code to `LiveChartsCore`** — it must remain platform-agnostic
- **.NET Framework 4.6.2 compatibility must be maintained** (strong-named assemblies, `LiveCharts.snk`)
- **SkiaSharp version range**: min 2.88.9, latest 3.119.0 — changes must respect both
- **C# 14.0** language version
- **No LINQ in `LiveChartsCore` and `LiveChartsCore.SkiaSharpView`**, write loops; the build fails with `RS0030`. Never silence it (`#pragma`, `NoWarn`), see "No LINQ in the engine" in `CONTRIBUTING.md`
- Animation system (`Motion/`) is core infrastructure — changes require extensive testing
- Chart updates can arrive from any thread; synchronization is essential

## Commits & PRs

These apply to every change, not only GitHub-issue work. Check `git log --oneline -15` for the current style before the first commit.

- **One concept per commit.** A fix, its regression test, re-recorded snapshots and docs are separate commits, in this order: `fix(<scope>): …`, `test(<scope>): …`, `test(snapshots): …`, `docs: …`. Add `(#<issue>)` to the summary when there is an issue. Reverting the fix commit alone must make the test from the test commit fail.
- **Never force-push** a branch that is already pushed. Add commits on top. If a PR's history really needs reshaping, open a new PR and close the old one with a link to it.
- **One worktree per change**: `git worktree add ../LiveCharts2-<slug> -b <type>/<slug> origin/master`. Keep the primary checkout free for other work.
- **Public API changes** come with a docs update, as its own `docs:` commit in the same PR.
- **Render-path changes** (paint, layout, text, z-index, draw order) must run the snapshot tests before the work is called done; unit tests have missed visible regressions.
- **Re-recording snapshots**: CI runs them on Windows, so record new baselines on Windows. Clear `bin/Debug/net10.0/SnapshotsDiff` before each run (leftover files make the comparison throw). Tests that take several snapshots (`…_0`, `…_1`, …) stop at the first mismatch, so repeat run → copy `SnapshotsNew/<name>.png` over `Snapshots/` until nothing fails. Look at the changed images before committing them.
- For GitHub issues, follow the full workflow in `.claude/skills/repro-and-fix/SKILL.md`.

## Additional Documentation

See `.github/copilot-instructions.md` for extended guidance including: sample platform view patterns (XAML/code-only/Blazor), adding new series types, CI/CD workflow details, and documented build errors with workarounds.
