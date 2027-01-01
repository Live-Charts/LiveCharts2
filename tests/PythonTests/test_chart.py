"""The part of Python, without a page: python -m unittest discover tests/PythonTests"""

import datetime
import pathlib
import sys
import types
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).parents[2] / "src/LiveChartsCore.Python"))

from livechartscore import _elements, _json  # noqa: E402

try:
    import pandas
except ImportError:
    pandas = None


class FakeChart:
    """What the elements need of a chart, it keeps the operations."""

    def __init__(self, json):
        self._json, self.operations = _json.to_json(json), []

    def _change(self, operation, change):
        self.operations.append({name: value for name, value in operation.items() if value is not None or name == "value"})
        change()

    view = property(lambda self: _elements.ChartElement(self, self._json, lambda: (None, "")))

    def get(self, id):
        return _elements.ChartElement(self, _elements.find(self._json, id), lambda: (id, ""))


class ElementsTests(unittest.TestCase):
    def setUp(self):
        self.chart = FakeChart({"series": [{"type": "line", "id": "a", "values": [1, 2]}, {"type": "line"}], "xAxes": [{"id": "x"}]})

    def check(self, *operations):
        self.assertEqual(self.chart.operations, list(operations))

    def test_a_property(self):
        x = self.chart.get("x")
        x.minLimit = 5
        self.assertEqual(x.minLimit, 5)
        self.assertIsNone(x.maxLimit)
        self.check({"op": "set", "target": "x", "path": "minLimit", "value": 5})

    def test_the_methods_of_a_list(self):
        values = self.chart.get("a").values
        values.add(3)
        values.insert(0, 0)
        values.removeAt(1)
        values[-1] = 9
        self.assertEqual(list(values), [0, 2, 9])
        values.clear()
        self.assertEqual(len(values), 0)
        place = {"target": "a", "path": "values"}
        self.check(
            {**place, "op": "add", "value": 3},
            {**place, "op": "insert", "index": 0, "value": 0},
            {**place, "op": "removeAt", "index": 1},
            {"op": "set", "target": "a", "path": "values[2]", "value": 9},
            {**place, "op": "clear"},
        )

    def test_an_item_moves_in_its_list(self):
        series = self.chart.view.series
        last = series[1]
        series.removeAt(0)
        last.name = "B"
        self.assertEqual(self.chart.operations[-1], {"op": "set", "path": "series[0].name", "value": "B"})
        series.clear()
        with self.assertRaisesRegex(ValueError, "not in the chart anymore"):
            last.name = "C"

    def test_a_list_that_the_json_does_not_have(self):
        self.chart.view.sections.add({"xi": 1})
        self.assertEqual(self.chart._json["sections"], [{"xi": 1}])

    def test_an_index_out_of_the_list(self):
        values = self.chart.get("a").values
        for action in (lambda: values[2], lambda: values.removeAt(2), lambda: values.insert(3, 0), lambda: values.removeAt(-3)):
            self.assertRaises(IndexError, action)
        self.check()


class JsonTests(unittest.TestCase):
    def test_the_data(self):
        when = datetime.datetime(2026, 1, 31, 18, 30, tzinfo=datetime.timezone.utc)
        self.assertEqual(
            _json.to_json({"a": (1, float("nan"), None, True), "b": when, "c": when.date(), "d": datetime.timedelta(seconds=2)}),
            {"a": [1, None, None, True], "b": "2026-01-31T18:30:00.000000", "c": "2026-01-31", "d": 2000},
        )

    def test_a_type_that_a_chart_does_not_have(self):
        with self.assertRaisesRegex(TypeError, "a chart can not have a object"):
            _json.to_json([object()])

    @unittest.skipIf(pandas is None, "it needs pandas")
    def test_pandas(self):
        days = pandas.to_datetime(["2026-01-01", None])
        table = pandas.DataFrame({"day": days, "value": [1.5, None]})
        day = "2026-01-01T00:00:00.000000"
        self.assertEqual(_json.to_json(table), [{"day": day, "value": 1.5}, {"day": None, "value": None}])
        self.assertEqual(_json.to_json(table["value"]), [1.5, None])
        self.assertEqual(_json.to_json(table["day"]), [day, None])
        self.assertEqual(_json.to_json(table["day"].to_numpy()), [day, None])
        self.assertEqual(_json.to_json(table["value"].to_numpy()[0]), 1.5)

    def test_the_functions(self):
        functions = {"f": print}
        _json.check_functions({"pointerPressed": "@f", "series": [{"dataLabelsFormatter": "{value:N2}"}]}, functions)
        with self.assertRaisesRegex(ValueError, "only the events can use one"):
            _json.check_functions({"xAxes": [{"labeler": "@f"}]}, functions)
        with self.assertRaisesRegex(ValueError, "not in the functions of the chart"):
            _json.check_functions({"pointerPressed": "@g"}, functions)


class EventsTests(unittest.TestCase):
    point = {"value": 2, "index": 1, "model": {"day": "@2026-01-31T18:30:00.000"}, "series": {"id": "a", "name": None}}

    def test_a_list_of_points(self):
        (point,) = _json.get_argument({"argument": [self.point]})
        self.assertEqual((point.value, point.index, point.series.id), (2, 1, "a"))
        self.assertEqual(point.model, {"day": datetime.datetime(2026, 1, 31, 18, 30)})

    def test_the_scale_of_the_axes(self):
        scale = {"size": [100, 50], "data": ["@2026-01-01T00:00:00.000", 10, "@2026-01-03T00:00:00.000", 0]}
        args = _json.get_argument({"argument": {"pointerPosition": {"x": 50, "y": 10}, "scale": scale}}, lambda: types.SimpleNamespace(a=1))
        place = args.chart.scalePixelsToData(args.pointerPosition)
        self.assertEqual((place.x, place.y, args.chart.a), (datetime.datetime(2026, 1, 2), 8, 1))


if __name__ == "__main__":
    unittest.main()
