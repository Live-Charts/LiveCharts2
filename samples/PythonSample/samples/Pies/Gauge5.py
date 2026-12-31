# The button gives a new random value to both gauges.
import random

import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "chart": "pie",
    "initialRotation": -90,
    "minValue": 0,
    "maxValue": 100,
    "maxAngle": 270,
    "legendPosition": "bottom",
    "series": [
        { "type": "gauge", "id": "north", "name": "North", "gaugeValue": 50, "dataLabelsPosition": "start" },
        { "type": "gauge", "id": "south", "name": "South", "gaugeValue": 80, "dataLabelsPosition": "start" }
    ]
})
gauges = [chart.get("north"), chart.get("south")]


def change_value(_):
    for gauge in gauges:
        gauge.gaugeValue = random.randint(0, 99)


button = ipywidgets.Button(description="Change value")
button.on_click(change_value)
display(button, chart)
