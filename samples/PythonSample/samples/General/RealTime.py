# A thread adds a point every 100 ms, at most 250 are kept, and the X axis has a separator every 5 seconds.
import random
import threading
import time
from datetime import datetime, timedelta

from livechartscore import JsonChart

chart = JsonChart({
    "series": [
        {
            "type": "line",
            "id": "values",
            "modelType": "dateTimePoint",
            "values": [],
            "fill": None,
            "geometryFill": None,
            "geometryStroke": None
        }
    ],
    "xAxes": [
        {
            "type": "dateTimeAxis",
            "id": "x",
            "interval": "0:0:1",
            "dateFormatter": "{value:HH:mm:ss}",
            "animationsSpeed": 0,
            "separatorsPaint": "#64B4B4B4",
            "customSeparators": []
        }
    ]
})

is_reading = True  # set it to False in another cell to stop the thread


def read():
    axis, values = chart.get("x"), chart.get("values").values
    while is_reading:
        now = datetime.now()
        values.add({"dateTime": now, "value": random.randint(0, 9)})
        if len(values) > 250:
            values.removeAt(0)
        axis.customSeparators = [now - timedelta(seconds=seconds) for seconds in (25, 20, 15, 10, 5, 0)]
        time.sleep(0.1)


threading.Thread(target=read, daemon=True).start()
chart
