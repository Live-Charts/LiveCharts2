"""A chart in Streamlit."""

import streamlit as st
import streamlit.components.v1 as components

from . import _json, _page

__all__ = ["json_chart"]

_component = components.declare_component("livechartscore", path=str(_page.FOLDER))


def json_chart(json, functions=None, *, key, height=400):
    """A chart from its JSON.

    json: the chart, a dictionary with the JSON of LiveCharts.
    functions: the functions of its events, by the name that the JSON uses: "dataPointerDown": "@on_sales". They run before the script
        runs again, as the callbacks of Streamlit.
    key: it says that it is the same chart when the script runs again, then the chart moves to the new values.
    height: in pixels.
    """
    functions = functions or {}
    json = _json.to_json(json)
    _json.check_functions(json, functions)

    def on_change():
        message = st.session_state[key]
        if message and message["name"] in functions:
            functions[message["name"]](_json.get_argument(message))

    _component(
        json=json,
        functions=list(functions),
        height=height,
        files=list(_page.get_files()),
        version=_page.get_version(),
        key=key,
        default=None,
        on_change=on_change if functions else None,
    )
