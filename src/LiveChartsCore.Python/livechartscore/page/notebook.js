// The page's side of notebook.py. A notebook gives one script to each chart, so notebook.py puts files.js before this one.

// LiveCharts by its version, the notebooks of a page can have different ones
const versions = (globalThis.__livechartscore ??= new Map());

function openLiveCharts(model) {
  const { id, version } = model.get('_livecharts');

  if (!versions.has(version)) {
    const opened = model.widget_manager.get_model(id).then(shared => openFiles(shared.get('files')));
    versions.set(version, opened);
    opened.catch(() => versions.delete(version));
  }

  return versions.get(version);
}

const links = new WeakMap(); // model -> Link

/** What Python sends to a chart. The same chart can be several times in the page. */
class Link {
  constructor(model) {
    this.model = model;
    this.views = new Set();
    this.changes = []; // the ones after the JSON of the model, a new view needs them

    model.on('msg:custom', message => {
      if (message.type !== 'change') return;
      this.changes.push(message);
      this.#update();
    });

    model.on('change:_state', () => {
      const { number } = model.get('_state');
      this.changes = this.changes.filter(x => x.number > number);
      this.#update();
    });

    // the changes that Python sent before this line did not arrive
    model.send({ type: 'opened', number: model.get('_state').number });
  }

  #update() {
    for (const view of this.views) view.update();
  }
}

class ChartView {
  #link;
  #canvas;
  #onError;
  #chart = null;
  #number = -1; // of the last change that the chart has
  #queue = Promise.resolve();
  #isClosed = false;

  constructor(link, canvas, onError) {
    this.#link = link;
    this.#canvas = canvas;
    this.#onError = onError;
    link.views.add(this);
    this.update();
  }

  update() {
    this.#queue = this.#queue.then(() => this.#update()).catch(this.#onError);
  }

  close() {
    this.#isClosed = true;
    this.#link.views.delete(this);
    this.#chart?.unload();
  }

  async #update() {
    const { model } = this.#link;
    if (this.#isClosed) return;

    const state = model.get('_state');
    if (state.number > this.#number) await this.#load(state);
    if (!this.#chart || this.#isClosed) return;

    for (const { number, operation } of this.#link.changes) {
      if (number <= this.#number) continue;
      if (number !== this.#number + 1) {
        model.send({ type: 'state' }); // one was lost
        return;
      }

      this.#number = number;
      try {
        if (operation.op === 'rotateTo') this.#chart.rotateTo(operation.longitude, operation.latitude, operation.durationMs);
        else this.#chart.apply(operation);
      } catch (error) {
        this.#onError(error);
      }
    }
  }

  async #load({ number, json, rotation, functions }) {
    const { model } = this.#link;
    this.#number = number;
    this.#chart?.unload();
    this.#chart = null;

    const { loadChart } = await openLiveCharts(model);
    const chart = await loadChart(this.#canvas, json, functions, (name, argument) => model.send({ type: 'event', name, argument }));
    if (this.#isClosed) {
      chart.unload();
      return;
    }

    if (rotation) chart.rotateTo(rotation.longitude, rotation.latitude, 1); // it was already there
    this.#chart = chart;
  }
}

const getLink = model => {
  if (!links.has(model)) links.set(model, new Link(model));
  return links.get(model);
};

export default {
  initialize({ model }) {
    getLink(model); // the changes can arrive before the chart is in the page
  },

  render({ model, el }) {
    const { width, height } = model.get('_size');
    const canvas = document.createElement('canvas');
    canvas.style.cssText = `display: block; width: ${width}; height: ${height}`;

    const message = document.createElement('pre');
    message.style.cssText = 'color: #c00; margin: 0; white-space: pre-wrap';
    el.replaceChildren(message, canvas);

    const view = new ChartView(getLink(model), canvas, error => {
      console.error(error);
      message.textContent = `LiveCharts: ${error.message}`;
    });
    return () => view.close();
  }
};
