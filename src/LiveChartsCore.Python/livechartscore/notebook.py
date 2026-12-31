"""A chart in a notebook. Python has its JSON and says what changes, the page calculates it and draws it."""

import pathlib
import threading
import uuid

import anywidget
import ipywidgets
import traitlets

from . import _elements, _json, _page

__all__ = ["JsonChart", "SharedAxes"]


class _LiveCharts(ipywidgets.Widget):
    """The files of LiveCharts. All the charts point to the same object, so the page receives them once."""

    files = traitlets.Dict().tag(sync=True)

    _lock = threading.Lock()
    _shared = None

    @classmethod
    def share(cls):
        with cls._lock:
            if cls._shared is None or cls._shared.comm is None:  # the first chart, or the notebook closed all its widgets
                cls._shared = cls(files=_page.get_files())
            return {"id": cls._shared.model_id, "version": _page.get_version()}


class JsonChart(anywidget.AnyWidget):
    """A chart from its JSON.

    json: the chart, a dictionary with the JSON of LiveCharts.
    functions: the functions of its events, by the name that the JSON uses: "pointerPressed": "@on_pressed".
    """

    # a notebook has no addresses, a script can not import another one
    _esm = "\n".join((_page.FOLDER / name).read_text("utf-8") for name in ("files.js", "notebook.js"))
    _id = traitlets.Unicode().tag(sync=True)
    _livecharts = traitlets.Dict().tag(sync=True)
    _state = traitlets.Dict().tag(sync=True)
    _size = traitlets.Dict().tag(sync=True)

    def __init__(self, json, functions=None, width="100%", height="400px"):
        self._functions = functions or {}
        self._json = _json.to_json(json)
        _json.check_functions(self._json, self._functions)
        self._rotation = None  # of a globe, it is not in the JSON
        self._shared = {}  # the axes that are shared, and the group of each one
        self._images = {}  # the ones that the page did not send yet: the file and the message of each one
        self._number = 0  # of the last change, the page knows with it when it lost one
        self._lock = threading.RLock()  # a chart can change from any thread

        size = {"width": width, "height": height}
        super().__init__(_id=uuid.uuid4().hex, _livecharts=_LiveCharts.share(), _state=self._get_state(), _size=size)
        self.on_msg(self._receive)

    @property
    def view(self):
        """The chart itself: chart.view.series.add({ ... })."""
        return _elements.ChartElement(self, self._json, lambda: (None, ""))

    def get(self, id):
        """The object that has an "id" in the JSON: chart.get("x").minLimit = 5."""
        node = _elements.find(self._json, id)
        if node is None:
            raise KeyError(f'nothing in the chart has the id "{id}"')
        return _elements.ChartElement(self, node, lambda: (id, ""))

    def rotateTo(self, longitude, latitude, durationMs=800):
        """Turns a globe to a place."""
        rotation = {"longitude": float(longitude), "latitude": float(latitude)}
        self._run({"op": "rotateTo", **rotation, "durationMs": int(durationMs)}, lambda: setattr(self, "_rotation", rotation))

    def saveImage(self, path, format="png", quality=80, width=None, height=None):
        """Saves the chart in a file, as it is now and without animations.

        width, height: the ones in the page when they are missing, or 900 x 600 for a chart that is not there.

        format: "png", "jpeg" or "webp".
        quality: from 0 to 100, a png does not use it.

        The page makes the image and Python receives it when the cell ends, the file does not exist before.
        """
        if format not in ("png", "jpeg", "webp"):
            raise ValueError(f'the format is "png", "jpeg" or "webp", not {format!r}')
        file = pathlib.Path(path).expanduser().resolve()  # the folder of Python can change before the image comes
        if not file.parent.is_dir():
            raise FileNotFoundError(f"the folder {file.parent} does not exist")

        id = uuid.uuid4().hex
        with self._lock:
            message = {"type": "image", "id": id, "format": format, "quality": quality, "size": [width, height], "state": self._get_state()}
            self._images[id] = file, message
            self.send(message)

    def _get_state(self):
        return {
            "number": self._number,
            "json": self._json,
            "rotation": self._rotation,
            "shared": dict(self._shared),
            "functions": list(self._functions),
        }

    def _change(self, operation, change):
        """Changes the JSON, and sends the change to the page."""
        _json.check_functions(operation.get("value"), self._functions, operation["path"].split(".")[-1])
        if operation["target"] is None:
            del operation["target"]
        self._run(operation, change)

    def _run(self, operation, change):
        with self._lock:
            change()
            self._number += 1
            self.send({"type": "change", "number": self._number, "operation": operation})

    def _receive(self, _, message, buffers):
        if message["type"] == "state":  # the page lost a change
            with self._lock:
                self.send_state("_state")
        elif message["type"] == "opened":  # the chart could change before the page was ready
            with self._lock:
                if message["number"] != self._number:
                    self.send_state("_state")
                for _, image in self._images.values():
                    self.send(image)
        elif message["type"] == "image":
            file, _ = self._images.pop(message["id"], (None, None))  # the same notebook can be in two pages
            if file is None:
                return
            if message.get("error"):
                raise RuntimeError(f"{file.name} was not saved: {message['error']}")
            file.write_bytes(buffers[0])
        elif message["type"] == "event":
            self._functions[message["name"]](_json.get_argument(message, lambda: self, self.get))

    def get_state(self, *args, **kwargs):
        # a page that opens again needs the chart as it is now
        with self._lock:
            if self._trait_values.get("_state"):
                self._trait_values["_state"] = self._get_state()
            return super().get_state(*args, **kwargs)


class SharedAxes:
    """Axes that have always the same limits, they can be in different charts."""

    @staticmethod
    def set(*axes):
        """Shares some axes: SharedAxes.set(first.get("x"), second.get("x"))."""
        places = [(axis._chart, *axis._get_place()) for axis in axes]
        if any(id is None or path for _, id, path in places):
            raise ValueError('an axis needs an "id" to be shared')

        group = uuid.uuid4().hex
        for chart, id, _ in places:
            chart._run({"op": "share", "axis": id, "group": group}, lambda: chart._shared.__setitem__(id, group))
