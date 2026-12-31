# Each button shows or hides a series.
import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "series": [
        {"type": "column", "id": "s0", "values": [2, 5, 4, 3], "isVisible": True},
        {"type": "column", "id": "s1", "values": [1, 2, 3, 4], "isVisible": True},
        {"type": "column", "id": "s2", "values": [4, 3, 2, 1], "isVisible": True}
    ]
})


def toggle_button(number):
    series = chart.get(f"s{number}")

    def toggle(_):
        series.isVisible = not series.isVisible

    result = ipywidgets.Button(description=f"toggle {number + 1}")
    result.on_click(toggle)
    return result


display(ipywidgets.HBox([toggle_button(number) for number in range(3)]), chart)
