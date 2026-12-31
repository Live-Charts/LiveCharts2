# A click adds a point where the pointer is.
from livechartscore import JsonChart


def on_pressed(e):
    place = e.chart.scalePixelsToData(e.pointerPosition)
    e.chart.get("points").values.add([place.x, place.y])


JsonChart({
    "pointerPressed": "@on_pressed",
    "id": "chart",
    "tooltipPosition": "hidden",
    "series": [
        {
            "type": "line",
            "id": "points",
            "values": [[0, 5], [3, 8], [7, 9]],
            "fill": None,
            "dataPadding": [5, 5]
        }
    ]
}, functions={"on_pressed": on_pressed})
