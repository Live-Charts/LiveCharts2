"""The objects of a chart, to change it: chart.get("x").minLimit = 5, chart.get("sales").values.add(7).

Python has the JSON and the chart is in the page, so what is read is what the JSON has. The names are the ones of the JSON, and the
methods of a list are the ones of C#.
"""

import collections.abc

from ._json import to_json

# the lists that an object has when its JSON does not mention them
LISTS = ("values", "series", "sections", "visualElements")


def find(node, id):
    """The object of the JSON with an "id"."""
    if isinstance(node, dict):
        if node.get("id") == id:
            return node
        # the values are data, they can be a lot
        children = [item for name, item in node.items() if name not in ("values", "resources")]
    elif isinstance(node, list):
        children = node
    else:
        return None

    for child in children:
        found = find(child, id)
        if found is not None:
            return found
    return None


class ChartElement:
    """An object of the chart: an axis, a series, a visual..."""

    def __init__(self, chart, node, get_place):
        # get_place gives the "target" and the "path" of the operations; a position in a list can change, so it is asked each time
        self.__dict__.update(_chart=chart, _json=node, _get_place=get_place)

    def __getattr__(self, name):
        if name.startswith("_"):
            raise AttributeError(name)
        if name in LISTS and self._json.get(name) is None:
            return ChartList(self._chart, self._json, name, self._get_place)
        return _get(self._chart, self._json.get(name), self._json, name, self._get_place)

    def __setattr__(self, name, value):
        value = to_json(value)
        target, path = self._get_place()
        self._chart._change(
            {"op": "set", "target": target, "path": _join(path, name), "value": value}, lambda: self._json.__setitem__(name, value)
        )

    def __repr__(self):
        return repr(self._json)


class ChartList(collections.abc.Sequence):
    """A list of the chart: the values of a series, the series, the sections..."""

    def __init__(self, chart, owner, name, get_place):
        self._chart, self._owner, self._name, self._get_owner = chart, owner, name, get_place

    @property
    def _json(self):
        value = self._owner.get(self._name)
        return value if isinstance(value, list) else []

    def __len__(self):
        return len(self._json)

    def __getitem__(self, index):
        if isinstance(index, slice):
            return [self[i] for i in range(*index.indices(len(self)))]
        item = self._json[self._get_index(index)]
        return _get(self._chart, item, None, None, lambda: self._get_item_place(item))

    def __setitem__(self, index, item):
        index, item = self._get_index(index), to_json(item)
        target, path = self._get_place()
        self._run({"op": "set", "target": target, "path": f"{path}[{index}]", "value": item}, lambda list: list.__setitem__(index, item))

    def add(self, item):
        item = to_json(item)
        self._run({"op": "add", "value": item}, lambda list: list.append(item))

    def insert(self, index, item):
        if not 0 <= index <= len(self):
            raise IndexError(index)
        item = to_json(item)
        self._run({"op": "insert", "index": index, "value": item}, lambda list: list.insert(index, item))

    def removeAt(self, index):
        index = self._get_index(index)
        self._run({"op": "removeAt", "index": index}, lambda list: list.pop(index))

    def clear(self):
        self._run({"op": "clear"}, lambda list: list.clear())

    def __repr__(self):
        return repr(self._json)

    def _get_index(self, index):
        position = index + len(self) if index < 0 else index
        if not 0 <= position < len(self):
            raise IndexError(index)
        return position

    def _get_place(self):
        target, path = self._get_owner()
        return target, _join(path, self._name)

    def _get_item_place(self, item):
        for index, other in enumerate(self._json):
            if other is item:
                target, path = self._get_place()
                return target, f"{path}[{index}]"
        raise ValueError("the object is not in the chart anymore")

    def _run(self, operation, change):
        target, path = self._get_place()

        def change_list():
            if not isinstance(self._owner.get(self._name), list):
                self._owner[self._name] = []
            change(self._owner[self._name])

        self._chart._change({"target": target, "path": path, **operation}, change_list)


def _get(chart, value, owner, name, get_place):
    if isinstance(value, dict):
        if "id" in value:
            return ChartElement(chart, value, lambda: (value["id"], ""))
        if owner is None:
            return ChartElement(chart, value, get_place)

        def get_child_place():
            target, path = get_place()
            return target, _join(path, name)

        return ChartElement(chart, value, get_child_place)
    if isinstance(value, list) and owner is not None:
        return ChartList(chart, owner, name, get_place)
    return value


def _join(path, name):
    return f"{path}.{name}" if path else name
