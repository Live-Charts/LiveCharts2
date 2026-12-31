# The buttons move both axes to the other side of the chart, or give them a new color.
import random

import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "series": [{ "type": "column", "values": [2, 3, 8] }],
    "xAxes": [
        {
            "id": "x",
            "name": "X axis",
            "textSize": 20,
            "position": "end",
            "labelsPaint": "#f00",
            "separatorsPaint": "#f00"
        }
    ],
    "yAxes": [
        {
            "id": "y",
            "name": "Y axis",
            "textSize": 20,
            "position": "end",
            "labelsPaint": "#f00",
            "separatorsPaint": "#f00"
        }
    ]
})
axes = [chart.get("x"), chart.get("y")]


def toggle_position():
    for axis in axes:
        axis.position = "start" if axis.position == "end" else "end"


def set_color():
    color = f"#{random.randrange(0x1000000):06x}"
    for axis in axes:
        axis.labelsPaint = color
        axis.separatorsPaint = color


def button(text, click):
    result = ipywidgets.Button(description=text)
    result.on_click(lambda _: click())
    return result


display(ipywidgets.HBox([button("Toggle position", toggle_position), button("Set new color", set_color)]), chart)
