// LiveCharts for JavaScript, livecharts.d.ts has the types.
import { getCulture } from './cultures.js';
import { fromJson, toJson } from './dates.js';
import { Functions } from './functions.js';
import { addWorldMap } from './maps.js';
import { ChartObjects, getId, toNumber } from './objects.js';
import { Texts } from './texts.js';
import { View } from './view.js';
import { open } from './wasm.js';

export { getCulture };

const charts = new Map(); // number -> { objects, view }
const functions = new Functions((number, isLoading) => charts.get(number)?.objects ?? (isLoading ? loadingObjects : null));
const loadingObjects = new ChartObjects(null, 0, null, functions); // a mapping is called while the chart loads

let wasm = null; // a promise, the first chart opens it
let opened = null;
let lastError = null;

/** Opens the .wasm, one for all the charts of the page. */
function openWasm() {
  const texts = new Texts();

  // Host.cs
  const page = {
    requestFrame: chart => charts.get(chart)?.view?.requestFrame(),
    setError: message => { lastError = message; },
    getDefaultFamily: texts.getDefaultFamily,
    hasFamily: texts.hasFamily,
    getMetrics: texts.getMetrics,
    getAdvances: texts.getAdvances,
    findFunction: functions.find,
    call: functions.call,
    callMapping: functions.callMapping,
    callEasing: functions.callEasing
  };

  return open(page).then(module => opened = withErrors(module));
}

// an error of C# can not carry its message, so C# writes it before
function withErrors(module) {
  const calls = {};
  for (const name of Object.keys(module)) {
    calls[name] = (...args) => {
      const result = module[name](...args);
      if (lastError === null) return result;

      const message = lastError;
      lastError = null;
      throw new Error(message);
    };
  }
  return calls;
}

/** SharedAxes.cs */
export const SharedAxes = {
  set(...axes) {
    const numbers = axes.map(getId); // there are charts, so the .wasm is open
    opened.SetSharedAxes(numbers);
  }
};

export class JsonChart {
  #number;
  #objects;
  #view;
  #element;

  /** See livecharts.d.ts, a chart is created with load. */
  constructor(number, canvas, chartFunctions, module) {
    this.#number = number;
    this.#objects = new ChartObjects(this, number, module, functions);
    functions.keep(number, chartFunctions);

    const item = { objects: this.#objects, view: null };
    charts.set(number, item);
    this.#element = this.#objects.getElement(module.GetObject(number, null));
    if (canvas) item.view = this.#view = new View(canvas, number, module);
  }

  static async load(canvas, json, chartFunctions = {}) {
    let chart = typeof json === 'string' ? JSON.parse(json) : json;
    if (typeof chart?.culture === 'string') chart = { ...chart, culture: getCulture(chart.culture) };

    // both downloads at the same time
    const [module, complete] = await Promise.all([wasm ??= openWasm(), addWorldMap(chart)]);
    const number = functions.load(chartFunctions, () => module.Load(toJson(complete)));
    return new JsonChart(number, canvas, chartFunctions, module);
  }

  get view() { return this.#element; }

  get(id) { return this.#objects.getElement(this.#wasm.GetObject(this.#number, id)); }

  apply(operations) { return this.#objects.apply(this.#wasm.GetObject(this.#number, null), operations); }

  getPointsAt({ x, y }, strategy = 'automatic', findPointFor = 'hoverEvent') {
    return Array.from(this.#wasm.GetPointsAt(this.#number, x, y, strategy, findPointFor), this.#objects.getPoint);
  }

  scalePixelsToData({ x, y }, xAxisIndex = 0, yAxisIndex = 0) {
    const [dataX, dataY] = fromJson(this.#wasm.ScalePixelsToData(this.#number, x, y, xAxisIndex, yAxisIndex));
    return { x: dataX, y: dataY };
  }

  scaleDataToPixels({ x, y }, xAxisIndex = 0, yAxisIndex = 0) {
    const [pixelX, pixelY] = this.#wasm.ScaleDataToPixels(this.#number, toNumber(x), toNumber(y), xAxisIndex, yAxisIndex);
    return { x: pixelX, y: pixelY };
  }

  rotateTo(longitude, latitude, durationMs = 800) { this.#wasm.RotateTo(this.#number, longitude, latitude, durationMs); }

  unload() {
    if (!charts.delete(this.#number)) return;
    this.#view?.unload();
    this.#wasm.Unload(this.#number);
    this.#objects.isUnloaded = true;
    functions.remove(this.#number);
  }

  get #wasm() { return this.#objects.wasm; }
}

// chart.series = [...] would only add a property to this object, and the chart would not change
Object.setPrototypeOf(JsonChart.prototype, new Proxy({}, {
  set(target, name, value, chart) {
    if (typeof name !== 'string') return Reflect.set(target, name, value, chart);
    throw new TypeError(`"${name}" is not in this object, the properties of the chart are in its view: chart.view.${name}`);
  }
}));
