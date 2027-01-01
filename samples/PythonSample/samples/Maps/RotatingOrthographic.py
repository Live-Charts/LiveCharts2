# A thread turns the globe to North America, then to Asia, and back, every 5 seconds.
import itertools
import threading
import time

from livechartscore import JsonChart

chart = JsonChart({
    "chart": "map",
    "id": "map",
    "mapProjection": "orthographic",
    "series": [
        {
            "type": "heatLand",
            "lands": [
                { "name": "bra", "value": 13 },
                { "name": "mex", "value": 10 },
                { "name": "usa", "value": 15 },
                { "name": "can", "value": 8 },
                { "name": "ind", "value": 12 },
                { "name": "deu", "value": 13 },
                { "name": "jpn", "value": 15 },
                { "name": "chn", "value": 14 },
                { "name": "rus", "value": 11 },
                { "name": "fra", "value": 8 },
                { "name": "esp", "value": 7 },
                { "name": "kor", "value": 10 },
                { "name": "zaf", "value": 12 },
                { "name": "are", "value": 13 },
                { "name": "aus", "value": 9 },
                { "name": "arg", "value": 6 },
                { "name": "egy", "value": 7 },
                { "name": "nga", "value": 11 },
                { "name": "gbr", "value": 9 }
            ]
        }
    ]
})

is_rotating = True  # set it to False in another cell to stop the thread


def rotate():
    for longitude, latitude in itertools.cycle([(-95, 35), (100, 35)]):
        if not is_rotating:
            break
        chart.rotateTo(longitude, latitude)
        time.sleep(5)


threading.Thread(target=rotate, daemon=True).start()
chart
