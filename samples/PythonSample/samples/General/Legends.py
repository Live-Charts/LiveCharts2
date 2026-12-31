# The list changes the position of the legend.
import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "id": "chart",
    "legendPosition": "left",
    "series": [
        { "type": "column", "name": "Peru", "values": [3, 7, 3] },
        { "type": "column", "name": "Colombia", "values": [4, 6, 2] },
        { "type": "column", "name": "Mexico", "values": [5, 5, 5] },
        { "type": "column", "name": "Argentina", "values": [6, 4, 6] },
        { "type": "column", "name": "Chile", "values": [7, 3, 7] },
        { "type": "column", "name": "Ecuador", "values": [8, 2, 8] },
        { "type": "column", "name": "Bolivia", "values": [9, 1, 9] },
        { "type": "column", "name": "Venezuela", "values": [10, 0, 10] },
        { "type": "column", "name": "Uruguay", "values": [11, 1, 11] },
        { "type": "column", "name": "Paraguay", "values": [12, 2, 12] },
        { "type": "column", "name": "Brazil", "values": [13, 3, 13] },
        { "type": "column", "name": "Costa Rica", "values": [14, 4, 14] },
        { "type": "column", "name": "Panama", "values": [15, 5, 15] },
        { "type": "column", "name": "Honduras", "values": [16, 6, 16] }
    ]
})


def move(change):
    chart.view.legendPosition = change["new"]


positions = ipywidgets.Dropdown(description="Position", options=["hidden", "top", "bottom", "right", "left"], value="left")
positions.observe(move, "value")
display(positions, chart)
