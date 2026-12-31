# The states of Mexico. The map is a GeoJSON file, it is in samples/JavaScriptSample/samples/Maps/assets.
import json

from livechartscore import JsonChart

with open("mexico-states.geojson", encoding="utf-8") as file:
    states = json.load(file)

population = {
    "agu": 13, "bcn": 36, "bcs": 8, "cam": 10, "chp": 56, "chh": 38, "cmx": 92, "coa": 32,
    "col": 7, "dur": 18, "gua": 62, "gro": 35, "hid": 31, "jal": 84, "mex": 170, "mic": 47,
    "mor": 19, "nay": 12, "nle": 58, "oax": 41, "pue": 65, "que": 23, "roo": 18, "slp": 28,
    "sin": 30, "son": 29, "tab": 24, "tam": 35, "tla": 13, "ver": 80, "yuc": 23, "zac": 15
}

JsonChart({
    "chart": "map",
    "mapProjection": "mercator",
    "activeMap": {"type": "geoJson", "data": states},
    "minLatitude": 13,
    "maxLatitude": 33,
    "minLongitude": -120,
    "maxLongitude": -85,
    "series": [
        {
            "type": "heatLand",
            "name": "Population (synthetic)",
            "lands": [{"name": name, "value": value} for name, value in population.items()]
        }
    ]
})
