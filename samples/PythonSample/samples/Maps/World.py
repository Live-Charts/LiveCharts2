# A thread gives a new random value to each land, two times per second.
import random
import threading
import time

from livechartscore import JsonChart

names = ["bra", "mex", "usa", "can", "ind", "deu", "jpn", "chn", "rus", "fra", "esp", "kor", "zaf", "are"]


def get_lands():
    return [{"name": name, "value": random.randint(0, 19)} for name in names]


chart = JsonChart({
    "chart": "map",
    "mapProjection": "mercator",
    "legendPosition": "right",
    "title": {"type": "label", "text": "World population by country", "textSize": 20, "padding": 12},
    "legend": {"type": "heatLegend", "badgePadding": [20, 16, 8, 16]},
    "series": [{"type": "heatLand", "id": "population", "lands": get_lands()}]
})

is_reading = True  # set it to False in another cell to stop the thread


def read():
    series = chart.get("population")
    while is_reading:
        time.sleep(0.5)
        series.lands = get_lands()


threading.Thread(target=read, daemon=True).start()
chart
