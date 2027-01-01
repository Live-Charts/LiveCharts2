# 100 columns, shown 10 at a time with the limits of the X axis. "Clear" shows them all again.
import itertools
import random

import ipywidgets
from livechartscore import JsonChart

trend = itertools.accumulate((random.randint(-30, 49) for _ in range(100)), initial=100)

chart = JsonChart({
    "zoomMode": "x",
    "series": [{"type": "column", "values": list(trend)}],
    "xAxes": [{"id": "x"}]
})
axis = chart.get("x")


def show(first, last):
    axis.minLimit = first
    axis.maxLimit = last


def button(text, click):
    result = ipywidgets.Button(description=text)
    result.on_click(lambda _: click())
    return result


buttons = ipywidgets.HBox([
    button("Page 1", lambda: show(-0.5, 10.5)),
    button("Page 2", lambda: show(9.5, 20.5)),
    button("Page 3", lambda: show(19.5, 30.5)),
    button("Clear", lambda: show(None, None))
])
display(buttons, chart)
