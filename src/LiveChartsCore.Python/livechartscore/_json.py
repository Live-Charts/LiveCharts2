"""The JSON of a chart from the data of Python, and what the functions of its events receive."""

import datetime
import decimal
import math
import types

# the functions that can run in Python: LiveCharts does not wait for their result
EVENTS = {
    "pointerPressed",
    "pointerMove",
    "pointerReleased",
    "dataPointerDown",
    "hoveredPointsChanged",
    "updateStarted",
    "visualElementsPointerDown",
    "pointerDown",
}


def to_json(value):
    """A copy with only what a JSON has: dates are text, a NaN is a gap, and the arrays and tables of numpy and pandas are lists."""
    if value is None or isinstance(value, (str, bool, int)):
        return value
    if isinstance(value, float):
        return float(value) if math.isfinite(value) else None
    if isinstance(value, dict):
        return {str(name): to_json(item) for name, item in value.items()}
    if isinstance(value, (list, tuple)):
        return [to_json(item) for item in value]
    if isinstance(value, datetime.datetime):
        # NaT is not equal to itself; a chart has no time zones
        return value.replace(tzinfo=None).isoformat(timespec="microseconds") if value == value else None
    if isinstance(value, datetime.date):
        return value.isoformat()
    if isinstance(value, datetime.timedelta):
        return value.total_seconds() * 1000 if value == value else None
    if isinstance(value, decimal.Decimal):
        return to_json(float(value))
    if hasattr(value, "to_dict") and hasattr(value, "columns"):  # a table of pandas, an object for each row
        return to_json(value.to_dict("records"))
    if hasattr(value, "tolist"):  # numpy, and a column of pandas
        if getattr(getattr(value, "dtype", None), "kind", None) in ("M", "m") and hasattr(value, "astype"):
            unit = "datetime64[us]" if value.dtype.kind == "M" else "timedelta64[us]"
            value = value.to_numpy() if hasattr(value, "to_numpy") else value
            value = value.astype(unit)
        return to_json(value.tolist())
    if hasattr(value, "_json"):  # an object of a chart
        return to_json(value._json)
    raise TypeError(f"a chart can not have a {type(value).__name__}: {value!r}")


def check_functions(value, functions, name=None):
    """An error when the JSON names a function that can not run in Python."""
    if isinstance(value, dict):
        for key, item in value.items():
            check_functions(item, functions, key)
    elif isinstance(value, list):
        for item in value:
            check_functions(item, functions, name)
    elif isinstance(value, str) and value.startswith("@"):
        if name in EVENTS and value[1:] not in functions:
            raise ValueError(f'"{name}": the function "{value}" is not in the functions of the chart')
        if name not in EVENTS and value[1:] in functions:
            raise ValueError(
                f'"{name}": the chart is drawn in the page and it can not wait for a function of Python, only the events can use one. '
                'A text can have a format, "{value:N2}"'
            )


def get_argument(message, get_chart=None, get_element=None):
    """What a function receives, the same as in JavaScript: a list of points, or an object with the chart and more."""
    argument = message["argument"]
    if isinstance(argument, list):
        return [_get_point(point) for point in argument]

    result = types.SimpleNamespace(chart=EventChart(get_chart and get_chart(), argument.pop("scale", None)))
    for name, value in argument.items():
        if name in ("newPoints", "oldPoints"):
            value = [_get_point(point) for point in value]
        elif name == "visualElements":
            value = [_get_element(id, get_element) for id in value]
        elif name in ("visualElement", "closestToPointerVisualElement"):
            value = _get_element(value, get_element)
        else:
            value = types.SimpleNamespace(**value)
        setattr(result, name, value)
    return result


def _get_point(point):
    series = point.get("series")
    return types.SimpleNamespace(
        value=_read_dates(point["value"]),
        index=point["index"],
        model=_read_dates(point["model"]),
        series=series and types.SimpleNamespace(**series),
    )


def _get_element(id, get_element):
    if id is None:
        return None
    return get_element(id) if get_element else types.SimpleNamespace(id=id)


def _read_dates(value):
    """The page writes a date with an "@", see dates.js."""
    if isinstance(value, dict):
        return {name: _read_dates(item) for name, item in value.items()}
    if isinstance(value, list):
        return [_read_dates(item) for item in value]
    if isinstance(value, str) and value.startswith("@"):
        try:
            return datetime.datetime.strptime(value, "@%Y-%m-%dT%H:%M:%S.%f")
        except ValueError:
            return value
    return value


class EventChart:
    """The chart of an event. Python can not ask the page and wait, so it has the scale of the axes of that moment."""

    def __init__(self, chart, scale):
        self._chart, self._scale = chart, scale

    def __getattr__(self, name):
        if name.startswith("_"):
            raise AttributeError(name)
        if self._chart is None:
            raise AttributeError(f"{name}: in Streamlit change your data, the script runs again and the chart moves to it")
        return getattr(self._chart, name)

    def scalePixelsToData(self, position):
        if self._scale is None:
            raise ValueError("this chart has no axes, or it is not drawn yet")
        width, height = self._scale["size"]
        x0, y0, x1, y1 = _read_dates(self._scale["data"])
        return types.SimpleNamespace(x=x0 + (x1 - x0) * (position.x / width), y=y0 + (y1 - y0) * (position.y / height))
