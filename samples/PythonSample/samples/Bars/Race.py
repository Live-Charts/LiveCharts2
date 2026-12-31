# Each pilot is a series, so it has its own color. Its point has its place, "x", and its points, "y": a thread changes both, and
# the bars slide.
import random
import threading
import time

from livechartscore import JsonChart

pilots = [
    {"name": "Tsunoda", "points": 500, "color": "#2196f3"},
    {"name": "Sainz", "points": 450, "color": "#f44336"},
    {"name": "Riccardo", "points": 520, "color": "#8bc34a"},
    {"name": "Bottas", "points": 550, "color": "#00bcd4"},
    {"name": "Perez", "points": 660, "color": "#3f51b5"},
    {"name": "Verstapen", "points": 920, "color": "#ffc107"},
    {"name": "Hamilton", "points": 1000, "color": "#009688"}
]

chart = JsonChart({
    "tooltipPosition": "hidden",
    "defaults": {
        "row": {
            "ignoresBarPosition": True,
            "dataLabelsFormatter": "{series}",
            "showDataLabels": True,
            "dataLabelsPosition": "end",
            "dataLabelsTranslate": [-1, 0],
            "maxBarWidth": 50,
            "padding": 10
        }
    },
    "series": [
        {
            "type": "row",
            "id": pilot["name"],
            "name": pilot["name"],
            "fill": pilot["color"],
            "modelType": "observablePoint",
            "values": [{"x": place, "y": pilot["points"]}]
        }
        for place, pilot in enumerate(sorted(pilots, key=lambda pilot: pilot["points"]))
    ],
    "xAxes": [{"separatorsPaint": "#dcdcdc"}],
    "yAxes": [{"isVisible": False}]
})

is_racing = True  # set it to False in another cell to stop the thread


def race():
    bars = {pilot["name"]: chart.get(pilot["name"]).values[0] for pilot in pilots}
    while is_racing:
        time.sleep(0.1)
        for pilot in pilots:
            pilot["points"] += random.randint(0, 99)
        for place, pilot in enumerate(sorted(pilots, key=lambda pilot: pilot["points"])):
            bar = bars[pilot["name"]]
            bar.x = place
            bar.y = pilot["points"]


threading.Thread(target=race, daemon=True).start()
chart
