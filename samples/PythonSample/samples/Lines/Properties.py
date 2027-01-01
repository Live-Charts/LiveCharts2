# Each button changes one property of the series.
import itertools
import random

import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "series": [
        {
            "type": "line",
            "id": "line",
            "values": [-2, -1, 3, 5, 3, 4, 6],
            "stroke": "#000",
            "fill": "#30000000",
            "geometryStroke": "#000",
            "geometryFill": "#30000000",
            "lineSmoothness": 0.5,
            "geometrySize": 20
        }
    ]
})
line = chart.get("line")


def set_values():
    line.values = list(itertools.accumulate(random.randint(-5, 9) for _ in range(10)))


def set_color(name):
    setattr(line, name, f"#{random.randrange(0x1000000):06x}")


def change_smoothness(change):
    line.lineSmoothness = min(max(line.lineSmoothness + change, 0), 1)


def change_size(change):
    line.geometrySize = min(max(line.geometrySize + change, 0), 60)


def button(text, click):
    result = ipywidgets.Button(description=text)
    result.on_click(lambda _: click())
    return result


buttons = [
    button("new values", set_values),
    button("fill", lambda: set_color("fill")),
    button("stroke", lambda: set_color("stroke")),
    button("geometry fill", lambda: set_color("geometryFill")),
    button("geometry stroke", lambda: set_color("geometryStroke")),
    button("+ smooth", lambda: change_smoothness(0.1)),
    button("- smooth", lambda: change_smoothness(-0.1)),
    button("+ size", lambda: change_size(10)),
    button("- size", lambda: change_size(-10))
]
display(ipywidgets.HBox(buttons, layout={"flex_flow": "row wrap"}), chart)
