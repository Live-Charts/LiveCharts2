"""Puts LiveCharts for JavaScript in the package, compressed: python build.py

Build it before, see ../LiveChartsCore.JavaScript/README.md
"""

import gzip
import pathlib
import shutil

here = pathlib.Path(__file__).parent
source = here / "../LiveChartsCore.JavaScript/out/browser"
target = here / "livechartscore/page/files"

# the scripts of LiveCharts, the compiler writes others that a page does not need
names = [path.name for path in (here / "../LiveChartsCore.JavaScript/js").glob("*.js")] + ["LiveCharts.wasm", "world.geojson"]

shutil.rmtree(target, ignore_errors=True)
target.mkdir()
for name in names:
    # without the date, the same file is always the same
    (target / f"{name}.gz").write_bytes(gzip.compress((source / name).read_bytes(), mtime=0))

size = sum(path.stat().st_size for path in target.iterdir())
print(f"{len(names)} files, {size / 1000:.0f} KB")
