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

// the axes that are shared, they can be in different charts: group -> [{ view, id, axis }]
const groups = (globalThis.__livechartscoreAxes ??= new Map());

function setGroup(group, axes, SharedAxes) {
  if (axes.length) groups.set(group, axes);
  else groups.delete(group);

  SharedAxes.set(...axes.map(x => x.axis));
  for (const { axis } of axes) axis.isVisible = axis.isVisible; // to draw again the charts that were already there
}

// the charts in the page by their id, anywidget gives a different model to each one
const views = (globalThis.__livechartscoreViews ??= new Set());

async function sendImage(model, message) {
  const answer = { type: 'image', id: message.id }, buffers = [];
  try {
    buffers.push(await createImage(model, await findView(model.get('_id')), message));
  } catch (error) {
    console.error(error);
    answer.error = error.message;
  }

  try {
    await model.send(answer, undefined, buffers);
  } catch (error) {
    console.warn(error); // Jupyter connected again and this model is an old one, the new one also has the message
  }
}

/** Gets a chart of the page. It waits a moment, the same cell can show it after it asks for the image. */
async function findView(id) {
  for (let i = 0; i < 10; i++) {
    for (const view of views) if (view.id === id && view.size[0]) return view;
    await new Promise(resolve => setTimeout(resolve, 100));
  }
}

/** Draws a chart again, out of the screen and without animations, and gives its image. */
async function createImage(model, view, { state, format, quality, size }) {
  const { loadChart } = await openLiveCharts(model);
  const { json, rotation, functions } = state;
  const [width, height] = [size[0] ?? view?.size[0] ?? 900, size[1] ?? view?.size[1] ?? 600]; // the default is the one of C#

  const canvas = document.createElement('canvas');
  canvas.style.cssText = `position: fixed; left: -100000px; top: 0; width: ${width}px; height: ${height}px`;
  document.body.append(canvas);

  let chart, setDrawn;
  try {
    const isDrawn = new Promise(resolve => { setDrawn = resolve; });
    const isMap = json.chart === 'map'; // it has no updateStarted
    const complete = { ...json, ...view?.getLimits(json), animationsSpeed: 0, ...(!isMap && { updateStarted: '@imageStarted' }) };
    chart = await loadChart(canvas, complete, [...functions, 'imageStarted'], name => { if (name === 'imageStarted') setDrawn(); });
    if (rotation) chart.rotateTo(rotation.longitude, rotation.latitude, 1);

    if (!isMap) await isDrawn;
    await waitUntilStill(canvas);

    const image = await new Promise(resolve => canvas.toBlob(resolve, `image/${format}`, quality / 100));
    if (image?.type !== `image/${format}`) throw new Error(`this browser can not write a ${format} of ${width} x ${height}`);
    return await image.arrayBuffer();
  } finally {
    chart?.unload();
    canvas.remove();
  }
}

const isCartesian = json => (json.chart ?? 'cartesian') === 'cartesian';

/** Waits until a canvas has something, and it is the same for a while. */
async function waitUntilStill(canvas) {
  const end = performance.now() + 5000; // a chart without data can be empty
  let last = null, since = 0;
  while (performance.now() < end) {
    await new Promise(requestAnimationFrame);
    const now = canvas.toDataURL(), isEmpty = !canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data.some(Boolean);
    if (isEmpty || now !== last) [last, since] = [now, performance.now()];
    else if (performance.now() - since > 150) return;
  }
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
  #sharedAxes = null; // SharedAxes of LiveCharts
  #number = -1; // of the last change that the chart has
  #queue = Promise.resolve();
  #isClosed = false;

  constructor(link, canvas, onError) {
    this.#link = link;
    this.#canvas = canvas;
    this.#onError = onError;
    link.views.add(this);
    views.add(this);
    this.update();
  }

  update() {
    this.#queue = this.#queue.then(() => this.#update()).catch(this.#onError);
  }

  get id() { return this.#link.model.get('_id'); }

  /** The size in the page, nothing when it is hidden. */
  get size() { return [this.#canvas.clientWidth || undefined, this.#canvas.clientHeight || undefined]; }

  /** The axes of a JSON with the limits that they have in the page, the user can zoom. */
  getLimits(json) {
    const result = {};
    for (const name of ['xAxes', 'yAxes']) {
      const axes = isCartesian(json) ? this.#chart?.view[name] : null;
      if (axes?.length) result[name] = Array.from(axes, ({ minLimit, maxLimit }, i) => ({ ...json[name]?.[i], minLimit, maxLimit }));
    }
    return result;
  }

  close() {
    this.#isClosed = true;
    this.#link.views.delete(this);
    views.delete(this);
    this.#unload();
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
        else if (operation.op === 'share') this.#share(operation.axis, operation.group);
        else this.#chart.apply(operation);
      } catch (error) {
        this.#onError(error);
      }
    }
  }

  #share(id, group) {
    this.#leaveGroups(x => x.id === id); // an axis is in one group
    setGroup(group, [...(groups.get(group) ?? []), { view: this, id, axis: this.#chart.get(id) }], this.#sharedAxes);
  }

  #leaveGroups(isAxis = () => true) {
    for (const [group, axes] of [...groups]) {
      const others = axes.filter(x => x.view !== this || !isAxis(x));
      if (others.length < axes.length) setGroup(group, others, this.#sharedAxes);
    }
  }

  #unload() {
    this.#leaveGroups();
    this.#chart?.unload();
    this.#chart = null;
  }

  async #load({ number, json, rotation, shared, functions }) {
    const { model } = this.#link;
    this.#number = number;
    this.#unload();

    const { loadChart, SharedAxes } = await openLiveCharts(model);
    // an image needs the limits of the axes when the user can zoom, and only the axes of the JSON can be read
    const axes = json.zoomMode && isCartesian(json) ? { xAxes: json.xAxes ?? [{}], yAxes: json.yAxes ?? [{}] } : {};
    const chart = await loadChart(this.#canvas, { ...json, ...axes }, functions, (name, argument) => model.send({ type: 'event', name, argument }));
    if (this.#isClosed) {
      chart.unload();
      return;
    }

    if (rotation) chart.rotateTo(rotation.longitude, rotation.latitude, 1); // it was already there
    this.#chart = chart;
    this.#sharedAxes = SharedAxes;
    for (const [id, group] of Object.entries(shared)) this.#share(id, group);
  }
}

const getLink = model => {
  if (!links.has(model)) links.set(model, new Link(model));
  return links.get(model);
};

export default {
  initialize({ model }) {
    getLink(model); // the changes can arrive before the chart is in the page
    model.on('msg:custom', message => { if (message.type === 'image') sendImage(model, message); });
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
