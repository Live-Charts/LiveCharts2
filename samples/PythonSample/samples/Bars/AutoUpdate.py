# The buttons add, change and remove items and series.
import random

import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "series": [
        {"type": "column", "id": "first", "name": "Juana", "values": [2, 5, 4]},
        {"type": "column", "id": "second", "name": "La cubana", "values": [5, 4, 1]}
    ]
})

values, series = chart.get("first").values, chart.view.series


def add_item():
    values.add(random.randint(0, 10))


def replace_item():
    values[random.randrange(len(values))] = random.randint(1, 10)


def remove_item():
    if len(values) > 1:
        values.removeAt(0)


def add_series():
    series.add({"type": "column", "name": f"User #{len(series)}", "values": [random.randint(0, 10) for _ in range(3)]})


def remove_series():
    if len(series) > 1:
        series.removeAt(len(series) - 1)


def button(text, click):
    result = ipywidgets.Button(description=text)
    result.on_click(lambda _: click())
    return result


buttons = ipywidgets.HBox([
    button("Add item", add_item),
    button("Replace item", replace_item),
    button("Remove item", remove_item),
    button("Add series", add_series),
    button("Remove series", remove_series)
])
display(buttons, chart)
