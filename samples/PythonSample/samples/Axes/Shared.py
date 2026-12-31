# The X axes of two charts are shared: zoom or move one chart and the other follows.
import itertools
import random

from livechartscore import JsonChart, SharedAxes


def get_walk(length):
    return list(itertools.accumulate(random.randint(-90, 99) for _ in range(length)))


first = JsonChart({
    "drawMargin": [70, None, None, None],
    "zoomMode": "x",
    "series": [{"type": "line", "values": get_walk(100)}],
    "xAxes": [
        {
            "id": "x",
            "crosshairLabelsBackground": "#FF4500",
            "crosshairLabelsPaint": "#FFF",
            "crosshairPaint": "#40FF4500",
            "labeler": "{value:N2}"
        }
    ]
}, height="300px")

second = JsonChart({
    "drawMargin": [70, None, None, None],
    "zoomMode": "x",
    "series": [{"type": "column", "values": get_walk(50)}],
    "xAxes": [{"id": "x", "crosshairPaint": "#40FF4500"}]
}, height="300px")

SharedAxes.set(first.get("x"), second.get("x"))
display(first, second)
