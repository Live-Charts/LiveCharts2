# Two charts show 500 points of a random trend, dragging on the bottom one moves the range of the top one.
import itertools
import random

from livechartscore import JsonChart

trend = itertools.accumulate((random.randint(-20, 19) for _ in range(499)), initial=1000)
values = [[index, value] for index, value in enumerate(trend)]
is_down = False

line = {"type": "line", "values": values, "geometryStroke": None, "geometryFill": None, "dataPadding": [0, 1]}

main = JsonChart({
    "drawMargin": [100, None, 50, None],
    "series": [line],
    "xAxes": [{"id": "x", "minLimit": 0, "maxLimit": 100}]
}, height="300px")


def on_pressed(e):
    global is_down
    is_down = True


def on_released(e):
    global is_down
    is_down = False


def on_pointer_move(e):
    if not is_down:
        return
    axis, thumb = main.get("x"), scroll.get("thumb")
    width = thumb.xj - thumb.xi
    first = min(max(e.chart.scalePixelsToData(e.pointerPosition).x - width / 2, 0), len(values) - 1 - width)  # inside the data
    axis.minLimit = thumb.xi = first
    axis.maxLimit = thumb.xj = first + width


scroll = JsonChart(
    {
        "pointerPressed": "@on_pressed",
        "pointerMove": "@on_pointer_move",
        "pointerReleased": "@on_released",
        "drawMargin": [100, None, 50, None],
        "tooltipPosition": "hidden",
        "series": [line],
        "xAxes": [{"isVisible": False}],
        "yAxes": [{"isVisible": False}],
        "sections": [{"id": "thumb", "xi": 0, "xj": 100, "fill": "#64FFCDD2"}]
    },
    functions={"on_pressed": on_pressed, "on_pointer_move": on_pointer_move, "on_released": on_released},
    height="120px"
)
display(main, scroll)
