# Each button turns the globe to a region.
import ipywidgets
from livechartscore import JsonChart

chart = JsonChart({
    "chart": "map",
    "id": "map",
    "mapProjection": "orthographic",
    "series": [
        {
            "type": "heatLand",
            "lands": [
                { "name": "bra", "value": 13 },
                { "name": "mex", "value": 10 },
                { "name": "usa", "value": 15 },
                { "name": "can", "value": 8 },
                { "name": "ind", "value": 12 },
                { "name": "deu", "value": 13 },
                { "name": "jpn", "value": 15 },
                { "name": "chn", "value": 14 },
                { "name": "rus", "value": 11 },
                { "name": "fra", "value": 8 },
                { "name": "esp", "value": 7 },
                { "name": "kor", "value": 10 },
                { "name": "zaf", "value": 12 },
                { "name": "are", "value": 13 },
                { "name": "aus", "value": 9 },
                { "name": "arg", "value": 6 },
                { "name": "egy", "value": 7 },
                { "name": "nga", "value": 11 },
                { "name": "gbr", "value": 9 }
            ]
        }
    ]
})

regions = {
    "Americas": (-95, 35),
    "Europe": (15, 50),
    "Asia": (100, 35),
    "Africa": (20, 5),
    "Oceania": (135, -25)
}


def region_button(name):
    result = ipywidgets.Button(description=name)
    result.on_click(lambda _: chart.rotateTo(*regions[name]))
    return result


display(ipywidgets.HBox([region_button(name) for name in regions]), chart)
