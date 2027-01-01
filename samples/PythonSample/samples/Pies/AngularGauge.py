# The button moves the needle to a new random value.
import random

import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "chart": "pie",
    "initialRotation": -225,
    "maxAngle": 270,
    "minValue": 0,
    "maxValue": 100,
    "defaults": { "angularGauge": { "outerRadiusOffset": 130, "maxRadialColumnWidth": 20, "cornerRadius": 0 } },
    "series": [
        { "type": "angularGauge", "gaugeValue": 60 },
        { "type": "angularGauge", "gaugeValue": 30 },
        { "type": "angularGauge", "gaugeValue": 10 }
    ],
    "visualElements": [
        { "type": "needle", "id": "needle", "width": 20, "value": 45 },
        {
            "type": "angularTicks",
            "labelsSize": 16,
            "labelsOuterOffset": 15,
            "outerOffset": 65,
            "ticksLength": 20
        }
    ]
})
needle = chart.get("needle")


def change_value(_):
    needle.value = random.randint(0, 99)


button = ipywidgets.Button(description="Change value")
button.on_click(change_value)
display(button, chart)
