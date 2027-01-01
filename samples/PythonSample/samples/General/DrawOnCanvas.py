# Each click makes the circle bigger or smaller.
from livechartscore import JsonChart


def on_pressed(e):
    circle = e.chart.get("circle").element
    size = 140 if circle.width == 40 else 40
    circle.width = size
    circle.height = size
    circle.translateTransform = [-size / 2, -size / 2]


JsonChart({
    "pointerPressed": "@on_pressed",
    "id": "chart",
    "visualElements": [
        {
            "type": "visual",
            "id": "circle",
            "x": 5,
            "y": 5,
            "locationUnit": "chartValues",
            "easing": "bounceOut",
            "animationSpeed": 800,
            "element": {
                "type": "circleGeometry",
                "width": 40,
                "height": 40,
                "translateTransform": [-20, -20],
                "fill": "#640000FF",
                "stroke": { "type": "solid", "color": "#0000FF", "strokeThickness": 3 }
            }
        }
    ]
}, functions={"on_pressed": on_pressed})
