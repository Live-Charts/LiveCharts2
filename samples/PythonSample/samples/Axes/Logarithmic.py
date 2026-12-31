# The place of each point is its logarithm, because the axis shows 10, 100, 1000... at the same distance.
import math

from livechartscore import JsonChart

data = [1, 10, 100, 1000, 10000, 100000, 1000000, 10000000]

JsonChart({
    "series": [{"type": "line", "values": [[index + 1, math.log10(value)] for index, value in enumerate(data)]}],
    "yAxes": [
        {
            "type": "logarithmicAxis",
            "logBase": 10,
            "separatorsPaint": "#64b4b4b4",
            "subseparatorsPaint": {"type": "solid", "color": "#64b4b4b4", "strokeThickness": 0.5},
            "subseparatorsCount": 9
        }
    ]
})
