# 1,500 points of a random walk. A thread adds 10 points and drops the 10 oldest, 20 times per second.
import itertools
import random
import threading
import time

from livechartscore import JsonChart

walk = itertools.accumulate(random.randint(-9, 9) for _ in itertools.count())

chart = JsonChart({
    "series": [
        {
            "type": "line",
            "id": "values",
            "values": list(itertools.islice(walk, 1500)),
            "geometryFill": None,
            "geometryStroke": None,
            "lineSmoothness": 0
        }
    ]
})

is_reading = True  # set it to False in another cell to stop the thread


def read():
    values = chart.get("values").values
    while is_reading:
        for point in itertools.islice(walk, 10):
            values.add(point)
            values.removeAt(0)
        time.sleep(0.05)


threading.Thread(target=read, daemon=True).start()
chart
