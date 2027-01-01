# streamlit run samples/PythonSample/dashboard.py
import math
import random

import streamlit as st

from livechartscore.streamlit import json_chart

st.set_page_config(page_title="Sales", layout="wide")

MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"]
REGIONS = {"America": 90, "Europe": 70, "Asia": 55, "Africa": 30}


@st.cache_data(show_spinner=False)  # its message moves what is below, and Streamlit makes those charts again
def load_sales(year):
    """Invented data: a year of sales, by region and month, in thousands."""
    data = random.Random(year)
    return {
        region: [round(size * (1 + (year - 2023) * 0.12) + 14 * math.sin(m / 1.9) + data.uniform(-12, 12), 1) for m in range(12)]
        for region, size in REGIONS.items()
    }


st.title("Sales")

with st.sidebar:
    year = st.slider("Year", 2020, 2026, 2026)
    regions = st.multiselect("Regions", list(REGIONS), default=list(REGIONS))

sales = {region: values for region, values in load_sales(year).items() if region in regions}
totals = {region: round(sum(values), 1) for region, values in sales.items()}
before = sum(sum(values) for region, values in load_sales(year - 1).items() if region in regions)
total = sum(totals.values())

a, b, c = st.columns(3)
a.metric("Total", f"${total:,.0f}k", f"{(total / before - 1) * 100:.1f}%" if before else None)
a_best = max(totals, key=totals.get) if totals else "-"
b.metric("Best region", a_best)
c.metric("Average month", f"${total / 12:,.0f}k")

json_chart(
    {
        "legendPosition": "top",
        "series": [{"type": "line", "name": region, "values": values, "fill": None} for region, values in sales.items()],
        "xAxes": [{"labels": MONTHS}],
        "yAxes": [{"minLimit": 0}],
    },
    key="months",
    height=320,
)

left, right = st.columns(2)


def on_region(points):
    st.session_state.region = list(totals)[points[0].index]


with left:
    st.subheader("By region")
    json_chart(
        {
            "dataPointerDown": "@on_region",
            "series": [{"type": "column", "name": "Total", "values": list(totals.values())}],
            "xAxes": [{"labels": list(totals)}],
            "yAxes": [{"minLimit": 0}],
        },
        key="regions",
        functions={"on_region": on_region},
        height=280,
    )
    region = st.session_state.get("region")
    if region in sales:
        month = max(range(12), key=lambda m: sales[region][m])
        st.info(f"{region}: the best month was {MONTHS[month]}, with ${sales[region][month]:,.0f}k")
    else:
        st.info("Click a column")

with right:
    st.subheader("Share")
    json_chart(
        {
            "chart": "pie",
            "legendPosition": "right",
            "series": [{"type": "pie", "name": region, "values": [value], "innerRadius": 60} for region, value in totals.items()],
        },
        key="share",
        height=280,
    )

st.subheader("Orders per second")


@st.fragment(run_every=0.5)  # only this part runs again
def live():
    orders = st.session_state.setdefault("orders", [50.0] * 60)
    orders.append(round(min(100, max(0, orders[-1] + random.uniform(-9, 9))), 1))
    del orders[0]
    json_chart(
        {
            "tooltipPosition": "hidden",
            "series": [{"type": "line", "name": "Orders", "values": orders, "geometrySize": 0}],
            "yAxes": [{"minLimit": 0, "maxLimit": 100}],
            "xAxes": [{"isVisible": False}],
        },
        key="orders_chart",
        height=220,
    )


live()
