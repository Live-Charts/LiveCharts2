# The slider is the rotation of the labels of the Y axis, in degrees.
import ipywidgets
from livechartscore import JsonChart

labels = [f"This is \nA multi-line label \nWith a value of \n{number * 100}" for number in range(7)]

chart = JsonChart({
    "series": [
        {
            "type": "line",
            "values": [200, 558, 458, 249, 457, 339, 587],
            "xToolTipLabelFormatter": "This is \nA multi-line label \nWith a value of \n{value}"
        }
    ],
    "xAxes": [
        {
            "labels": labels,
            "minStep": 1,
            "labelsRotation": 45,
            "separatorsPaint": { "type": "solid", "color": "#eee", "strokeThickness": 2 }
        }
    ],
    "yAxes": [
        {
            "id": "y",
            "labelsRotation": 15,
            "separatorsPaint": { "type": "solid", "color": "#eee", "strokeThickness": 2 }
        }
    ]
})


def rotate(change):
    chart.get("y").labelsRotation = change["new"]


slider = ipywidgets.IntSlider(description="Rotation", min=-360, max=720, value=15)
slider.observe(rotate, "value")
display(slider, chart)
