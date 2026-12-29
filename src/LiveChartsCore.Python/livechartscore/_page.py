"""The files of the page: LiveCharts for JavaScript, that build.py leaves in page/files, and the scripts that connect it with Python."""

import functools
import hashlib
import pathlib

FOLDER = pathlib.Path(__file__).parent / "page"


@functools.lru_cache(maxsize=None)
def get_files():
    """The compressed files of LiveCharts, by name."""
    files = {path.name[: -len(".gz")]: path.read_bytes() for path in sorted((FOLDER / "files").glob("*.gz"))}
    if "LiveCharts.wasm" not in files:
        raise FileNotFoundError("LiveCharts.wasm is missing, run build.py, see the README")
    files["bridge.js"] = (FOLDER / "bridge.js").read_bytes()
    return files


@functools.lru_cache(maxsize=None)
def get_version():
    """It is other when a file changes, the page keeps the files by it."""
    version = hashlib.sha256()
    for name, content in get_files().items():
        version.update(name.encode() + content)
    return version.hexdigest()[:16]
