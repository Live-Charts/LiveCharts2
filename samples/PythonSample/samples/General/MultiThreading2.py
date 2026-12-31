# 1,500 points of a random walk. 10 threads change the same series, each one adds a point and drops the oldest, 20 times per second.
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

is_reading = True  # set it to False in another cell to stop the threads
lock = threading.Lock()  # only one thread at a time takes the next point


def read():
    values = chart.get("values").values
    while is_reading:
        with lock:
            values.add(next(walk))
            values.removeAt(0)
        time.sleep(0.05)


for _ in range(10):
    threading.Thread(target=read, daemon=True).start()
chart
