# Each slice is a series with one value. The buttons add, remove and change slices.
import random

import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "chart": "pie",
    "id": "chart",
    "series": [
        { "type": "pie", "id": "ana", "name": "Ana", "modelType": "observableValue", "values": [{ "value": 2 }] },
        { "type": "pie", "id": "juan", "name": "Juan", "modelType": "observableValue", "values": [{ "value": 8 }] }
    ]
})
series = chart.view.series


def add_series():
    if len(series) < 15:
        name = f"Slice #{len(series)}"
        series.add({"type": "pie", "name": name, "modelType": "observableValue", "values": [{"value": random.randint(2, 8)}]})


def remove_series():
    if len(series) > 1:
        series.removeAt(len(series) - 1)


def update_series():
    for slice in series:
        slice.values[0].value = random.randint(1, 9)


def button(text, click):
    result = ipywidgets.Button(description=text)
    result.on_click(lambda _: click())
    return result


display(ipywidgets.HBox([
    button("Add series", add_series),
    button("Remove series", remove_series),
    button("Update series", update_series)
]), chart)
