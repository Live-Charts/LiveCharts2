# The list changes the position of the tooltip.
import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "id": "chart",
    "tooltipPosition": "top",
    "series": [
        { "type": "column", "name": "Sales", "values": [3, 7, 3, 1, 4, 5, 6] },
        { "type": "line", "name": "Customers", "values": [2, 1, 3, 5, 3, 4, 6] }
    ]
})


def move(change):
    chart.view.tooltipPosition = change["new"]


positions = ipywidgets.Dropdown(description="Position", options=["hidden", "top", "bottom", "right", "left", "center"], value="top")
positions.observe(move, "value")
display(positions, chart)
