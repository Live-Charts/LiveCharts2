# Win2D vs SkiaSharp benchmark

The same WinUI app (`Shared/SpikeApp.cs`) compiled twice: `Win2DApp` draws with the Win2D backend
(`src/win2d`), `SkiaApp` with the SkiaSharp WinUI package. Both are unpackaged and self-contained, so
their publish folders compare everything an app ships.

```
dotnet build Win2DApp -c Release -r win-x64 -p:Platform=x64
Win2DApp.exe --mode=visual                          # a column and two line series, writes a summary
Win2DApp.exe --mode=static --points=100000 --seconds=8   # redraws every frame, no new data
Win2DApp.exe --mode=update --points=10000 --seconds=8    # new data every frame
Win2DApp.exe --warp=true ...                        # Win2D software renderer
SkiaApp.exe --gpu=true ...                          # SkiaSharp GPU mode (SKSwapChainPanel)
```

`--out=path` writes the result (`Fps`, `MeanMs`, `P95Ms`...) to a file. `dotnet publish -p:Aot=true`
publishes with Native AOT (needs the MSVC linker), `-p:Trim=true` trims.

## Results (2026-11-28, Intel UHD 630, 2560x1440 at 60 Hz)

UI frames per second, 60 is the cap of the display:

| Points | Test | Win2D | Skia CPU | Skia GPU |
| --- | --- | --- | --- | --- |
| 10k | new data every frame | 58 | 24 | 25 |
| 100k | redraw only | 21.7 | 3.6 | 3.6 |
| 100k | new data every frame | 9.0 | 1.6 | 1.6 |

Up to 10k points (redraw) and 1k points (new data) all three hold 60. Native AOT gives the same numbers.

App size, win-x64, without `.pdb` and `.xml`:

| | Win2D | SkiaSharp | Difference |
| --- | --- | --- | --- |
| Self-contained | 175.9 MB | 192.6 MB | -16.7 MB |
| Native AOT | 68.3 MB | 85.4 MB | -17.1 MB |
| Native libraries of the backend | 1.65 MB | 18.1 MB | |
