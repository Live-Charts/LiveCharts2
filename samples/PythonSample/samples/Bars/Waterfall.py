# Each step starts where the previous one ends. Its label has the difference.
from livechartscore import JsonChart

steps = [
    ("Start", 0, 100),
    ("Sales", 100, 150),
    ("Other income", 150, 180),
    ("Costs", 180, 130),
    ("Tax", 130, 110),
    ("End", 0, 110)
]

JsonChart({
    "series": [
        {
            "type": "rangeColumn",
            "name": "Cash flow",
            "modelType": "rangeValue",
            "values": [{"low": low, "high": high} for _, low, high in steps]
        }
    ],
    "xAxes": [{"labels": [f"{name} ({high - low:+})" for name, low, high in steps]}],
    "yAxes": [{"name": "Balance", "minLimit": 0}]
})
