# LiveChartsCore.Native

LiveCharts for the apps of other languages: the same C# code of the other platforms, compiled with Native AOT to a library (`.dll`,
`.so` or `.dylib`). Any language that can call C gives it the [JSON of a chart](../LiveChartsCore.Json/README.md), and gets
[what must be drawn](../LiveChartsCore.DrawCommands/README.md). The app does not need .NET.

> Work in progress, it is not published.

```
JSON -> LiveCharts.dll -> a frame of drawing commands -> the painter of the app
```

## Build

```bash
cd src/LiveChartsCore.Native
dotnet publish -c Release -o out
```

It needs the C compiler of the system: Xcode, clang, or the C++ tools of Visual Studio. Each system compiles its own library.

Add `-p:Rid=ios-arm64` for another system:

| | `Rid` | Compile it in |
|---|---|---|
| Windows | `win-x64`, `win-arm64` | Windows |
| Linux | `linux-x64`, `linux-arm64` | Linux, with that processor |
| Mac | `osx-arm64`, `osx-x64` | a Mac |
| iOS | `ios-arm64`, and `iossimulator-arm64`, `iossimulator-x64` for the simulator | a Mac |
| Android | `linux-bionic-arm64`, `linux-bionic-arm`, `linux-bionic-x64` | Linux or a Mac, with the `clang` of the Android NDK first in the `PATH` |

GitHub compiles all of them, [native.yml](../../.github/workflows/native.yml), and puts them in a release, `native-<version>`, with their
hashes: when the tag of a version is pushed, as the NuGet packages, or from the Actions tab for a preview.

## Use

[livecharts.h](livecharts.h) has all the functions. An app does this:

1. `lvc_init`, once, with its own functions: the width of a text, call the functions of the user...
2. `lvc_load` with a JSON, it returns the number of the chart, and `lvc_resize`.
3. When the screen refreshes, `lvc_get_frame`. Its painter draws the numbers, [DrawCommand.cs](../LiveChartsCore.DrawCommands/Drawing/DrawCommand.cs)
   says what they are. Nothing must be drawn again when it returns `NULL`.
4. `lvc_pointer_move` and the others, when the user moves the pointer.

**One thread.** The app uses the library from one thread, the one of its user interface, and its functions are called there. The timers
of LiveCharts run in other threads; when they need the app they call `wake`, and the app calls `lvc_run_pending` in its thread.

**Stop.** When the functions of the app stop to exist but the process continues, as a hot restart does, call `lvc_stop` before, or a timer
calls a function that is not there. The app can start again with `lvc_init`, the charts of before are unloaded.

**Cultures.** The library does not have the cultures of the system, as the `.wasm`. An app gives the names of the months and the format of
the numbers in the `culture` of the JSON, or functions.

## How it works

[Exports.cs](Exports.cs) has the functions that an app can call, and [Host.cs](Host.cs) has what LiveCharts asks to the app. They are only
the door, what the functions do is in [_Shared.Exports](../_Shared.Exports), the same code that
[LiveChartsCore.JavaScript](../LiveChartsCore.JavaScript) uses.

## Tests

[NativeTests](../../tests/NativeTests) use the library as an app does, and compare its frames with the ones of .NET. They need the
library in `out`:

```bash
dotnet run --project tests/NativeTests
```
