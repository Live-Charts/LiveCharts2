# streamlit run samples/PythonSample/gallery.py
# The samples that are only a chart, with their code. They are the ones of samples/JavaScriptSample.
import json
import pathlib
import re

import streamlit as st

from livechartscore.streamlit import json_chart

st.set_page_config(page_title="LiveCharts samples", layout="wide")
folder = pathlib.Path(__file__).parent / "../JavaScriptSample/samples"


def to_python(text):
    """The text of a JSON as Python code."""
    words = {"true": "True", "false": "False", "null": "None"}
    text = re.sub(r'"(?:\\.|[^"\\])*"|\b(?:true|false|null)\b', lambda word: words.get(word[0], word[0]), text.strip())
    return re.sub("^ +", lambda spaces: spaces[0] * 2, text, flags=re.MULTILINE)


names = [name for name in json.loads((folder / "index.json").read_text("utf-8")) if not (folder / f"{name}.js").exists()]
kinds = list(dict.fromkeys(name.split("/")[0] for name in names))

with st.sidebar:
    kind = st.selectbox("Group", kinds, index=kinds.index("Lines"))
    name = st.radio("Sample", [name for name in names if name.startswith(f"{kind}/")], format_func=lambda name: name.split("/")[1])

st.subheader(name)
text = (folder / f"{name}.json").read_text("utf-8-sig")
sample = json.loads(text)

chart, code = st.columns(2)
with chart:
    # some samples are more than one chart
    for number, item in enumerate(sample if isinstance(sample, list) else [sample]):
        json_chart(item, key=f"{name}-{number}", height=300 if isinstance(sample, list) else 480)
with code:
    start = "for number, chart in enumerate(" if isinstance(sample, list) else "json_chart("
    end = '):\n    json_chart(chart, key=f"sample-{number}")' if isinstance(sample, list) else ', key="sample")'
    st.code(f"from livechartscore.streamlit import json_chart\n\n{start}{to_python(text)}{end}", language="python", height=480, wrap_lines=True)
