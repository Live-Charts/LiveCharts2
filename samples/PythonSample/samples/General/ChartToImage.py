# Saves two charts as images. The files are in the folder of the notebook when the cell ends.
from livechartscore import JsonChart

cartesian = JsonChart({
    "series": [{"type": "line", "values": [1, 5, 4, 6]}, {"type": "column", "values": [4, 8, 2, 4]}]
}, height="300px")

pie = JsonChart({
    "chart": "pie",
    "series": [{"type": "pie", "values": [10]}, {"type": "pie", "values": [6]}, {"type": "pie", "values": [4]}]
}, height="300px")

cartesian.saveImage("CartesianImageFromControl.png")
pie.saveImage("PieImageFromControl.png")
display(cartesian, pie)
