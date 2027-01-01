# LiveChartsCore.Python

LiveCharts for Python, in notebooks and in Streamlit. Python has the data and the [JSON of the chart](../LiveChartsCore.Json/README.md),
and the page calculates it and draws it with [LiveCharts for JavaScript](../LiveChartsCore.JavaScript/README.md). Nothing is drawn in
Python.

> Work in progress, it is not published. The package will be `livechartscore.py`, with `[notebook]` or `[streamlit]` for what each one
> needs, and its name in the code is `livechartscore`.

```
Python (data, JSON) <-> messages <-> the page (LiveCharts.wasm and its painter)
```

## Notebooks

```python
from livechartscore import JsonChart

def on_pressed(e):
    place = e.chart.scalePixelsToData(e.pointerPosition)
    chart.get("points").values.add([place.x, place.y])

chart = JsonChart(
    {"pointerPressed": "@on_pressed", "series": [{"type": "line", "id": "points", "values": [[0, 5], [3, 8]]}]},
    {"on_pressed": on_pressed},
)
chart
```

The names are the ones of JavaScript and C#: `chart.view` is the chart, `chart.get("id")` is an object of the JSON, and a list has `add`,
`insert`, `removeAt`, `clear` and `values[0] = 5`. A chart can change from any thread. `chart.rotateTo(longitude, latitude)` turns a globe, and
`SharedAxes.set(first.get("x"), second.get("x"))` shares the axes of two charts.
`chart.saveImage("sales.png")` saves an image. The page makes it, so the file is there after the cell ends.

- What is read is what the JSON has: `chart.get("x").minLimit` is `None` when the JSON does not set it, Python does not ask the page.
- A mistake in the JSON is seen in the page, in the place of the chart.

## Streamlit

```python
from livechartscore.streamlit import json_chart

def on_sales(points):
    st.session_state.month = points[0].index

json_chart(
    {"dataPointerDown": "@on_sales", "series": [{"type": "column", "name": "Sales", "values": sales}]},
    {"on_sales": on_sales},
    key="sales",
)
```

Streamlit runs the whole script again on each change. The `key` says that it is the same chart, then the page finds what is different in
the JSON and the chart moves to it. A series is the same one when its `id`, or its `name`, is the same.

Each chart is in a page of its own and there is no object to call, so `rotateTo`, `SharedAxes` and `saveImage` are only for notebooks.

A message that appears for a moment above a chart, as the one of `st.cache_data`, makes Streamlit create the chart again, without the
animation: use `show_spinner=False`.

## Data

Dates, the arrays of numpy, and the columns of pandas can be in the JSON. A table of pandas is a list with an object for each row. A NaN
is a gap.

## Functions

The functions of the events run in Python: `pointerPressed`, `pointerMove`, `pointerReleased`, `dataPointerDown`,
`hoveredPointsChanged`, `updateStarted`, `visualElementsPointerDown`, and the `pointerDown` of a visual. They receive the same as in
JavaScript.

The others, as `labeler`, run while the chart is drawn, and the page can not wait for Python: a text can have a format, `"{value:N2}"`.

## Build

Build [LiveCharts for JavaScript](../LiveChartsCore.JavaScript/README.md#build) first, then `build.py` puts it in the package. It does not
need anything else than Python.

```bash
python build.py
```

- `livechartscore/_json.py` and `_elements.py`: the JSON, and the objects that change it.
- `livechartscore/notebook.py` and `streamlit.py`: how each one shows a chart, `page/notebook.js` and `page/streamlit.js` are their side
  in the page.
- `livechartscore/page/files.js`: a notebook has no addresses, so the page receives the files from Python, once for all its charts, and
  gives them one.

[PythonSample](../../samples/PythonSample) has a notebook, a dashboard, and a gallery with the
[samples of JavaScript](../../samples/JavaScriptSample) that are only a chart. The ones that also have code are in its `samples` folder,
each file is a cell of a notebook. To run them without installing the package:

```bash
pip install jupyterlab anywidget
PYTHONPATH=src/LiveChartsCore.Python jupyter lab samples/PythonSample/livecharts.ipynb

pip install streamlit
PYTHONPATH=src/LiveChartsCore.Python streamlit run samples/PythonSample/dashboard.py
PYTHONPATH=src/LiveChartsCore.Python streamlit run samples/PythonSample/gallery.py
```

## Tests

```bash
python -m unittest discover tests/PythonTests
```

`notebook.mjs` and `streamlit.mjs`, in the same folder, open a real JupyterLab and a real Streamlit in Chromium. They need Node.js and
Playwright, their first lines say how to run them.
