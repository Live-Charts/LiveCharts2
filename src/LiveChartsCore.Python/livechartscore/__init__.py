"""LiveCharts for Python: JsonChart is a chart in a notebook, and livechartscore.streamlit has the one of a dashboard."""

__all__ = ["JsonChart", "SharedAxes"]


def __getattr__(name):
    # a notebook and a dashboard need other packages, so each one only loads its own
    if name in __all__:
        from . import notebook

        return getattr(notebook, name)
    raise AttributeError(name)
