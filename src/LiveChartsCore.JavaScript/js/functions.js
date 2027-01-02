// The functions of the page that a JSON names, "@money". C# calls them by a number.
import { toDate, toTicks, toJson } from './dates.js';

const FINANCIAL = ['high', 'open', 'close', 'low'];

export class Functions {
  #functions = new Map(); // number -> { name, fn, chart, hasFailed }
  #charts = new Map(); // chart -> { name: function }
  #numbers = new Map(); // chart, name -> number
  #easings = new Map(); // chart, element -> number
  #loading = {};
  #last = 0;
  #getChart;

  /** @param getChart Gets the JsonChart of a number. */
  constructor(getChart) {
    this.#getChart = getChart;
  }

  /** Loads a chart, C# asks for its functions before the chart has a number. */
  load(functions, load) {
    for (const [name, fn] of Object.entries(functions))
      if (typeof fn !== 'function') throw new TypeError(`"${name}" is not a function`);

    this.#loading = functions;
    try {
      return load();
    } finally {
      this.#loading = {};
    }
  }

  /** The chart is loaded, it can ask for its functions later, when it changes. */
  keep(chart, functions) {
    this.#charts.set(chart, functions);
  }

  remove(chart) {
    this.#charts.delete(chart);
    for (const map of [this.#numbers, this.#easings])
      for (const key of map.keys()) if (key.startsWith(`${chart} `)) map.delete(key);
    for (const [number, item] of this.#functions) if (item.chart === chart) this.#functions.delete(number);
  }

  /** Gets the number of the function of an animation. An element has one, the new function takes the place of the old one. */
  setEasing(chart, element, fn) {
    const key = `${chart} ${element}`;
    let number = this.#easings.get(key);
    if (!number) this.#easings.set(key, number = this.#add());
    this.#functions.set(number, { name: 'setTransition', fn, chart });
    return number;
  }

  // the functions that C# calls, see Host.cs

  find = (chart, name) => {
    const functions = this.#charts.get(chart) ?? this.#loading;
    if (!Object.hasOwn(functions, name)) return 0;

    const key = `${chart} ${name}`;
    let number = this.#numbers.get(key);
    if (!number) {
      this.#numbers.set(key, number = this.#add());
      this.#functions.set(number, { name, fn: functions[name], chart });
    }
    return number;
  };

  call = (number, kind, numbers, objects) =>
    this.#run(number, (fn, chart) => {
      const result = fn(this.#getArgument(kind, numbers, objects, chart));
      if (result === null || result === undefined) return null;
      return typeof result === 'object' ? toJson(result) : String(result);
    }, null);

  callMapping = (number, model, index) =>
    this.#run(number, (fn, chart) => getCoordinate(fn(this.#getChart(chart, true).readModel(model), index), index), null);

  callEasing = (number, progress) =>
    this.#run(number, fn => {
      const result = fn(progress);
      if (!Number.isFinite(result)) throw new TypeError(`an easing must return a number, not ${result}`);
      return result;
    }, progress);

  #add = () => ++this.#last;

  // LiveCharts goes on without the result, an error in the middle of a frame would leave an empty chart
  #run(number, call, missing) {
    const item = this.#functions.get(number);
    if (!item) return missing;

    try {
      return call(item.fn, item.chart);
    } catch (error) {
      if (!item.hasFailed) console.error(`LiveCharts: the function "${item.name}" failed`, error);
      item.hasFailed = true; // only once, it can be called for each point of each frame
      return missing;
    }
  }

  // FunctionKind.cs
  #getArgument(kind, numbers, objects, number) {
    const chart = this.#getChart(number);
    const points = ids => Array.from(ids, id => chart.getPoint(id));
    const node = id => ({ name: chart.read(id, 'name') });
    const position = { x: numbers[0], y: numbers[1] };

    switch (kind) {
      case 1: return numbers[0];
      case 2: return toDate(numbers[0]);
      case 3: return chart.getPoint(objects[0]);
      case 4: return points(objects);
      case 5: return { value: numbers[0], series: chart.getElement(objects[0]) };
      case 6: return { chart: chart.owner, pointerPosition: position };
      case 7: return { chart: chart.owner, newPoints: points(objects.slice(0, numbers[0])), oldPoints: points(objects.slice(numbers[0])) };
      case 8: return { chart: chart.owner };
      case 9:
        return {
          chart: chart.owner, pointerLocation: position, closestToPointerVisualElement: chart.getElement(objects[0]),
          visualElements: Array.from(objects.slice(1), id => chart.getElement(id))
        };
      case 10: return { chart: chart.owner, pointerLocation: position, visualElement: chart.getElement(objects[0]) };
      case 11: return node(objects[0]);
      case 12: return { source: node(objects[0]), target: node(objects[1]), weight: numbers[0] };
      default: throw new Error(`unknown kind ${kind}`);
    }
  }
}

// { x, y, weight } or { x, high, open, close, low }, as Coordinate.cs
function getCoordinate(result, index) {
  if (result === null || result === undefined) return null;
  if (typeof result !== 'object') throw new TypeError('a mapping must return the place of the point, { x: 1, y: 2 }');

  const isFinancial = FINANCIAL.some(name => name in result);
  const names = isFinancial ? FINANCIAL : ['y', 'weight'];

  for (const name of Object.keys(result))
    if (name !== 'x' && !names.includes(name)) throw new TypeError(`"${name}" is not one of the values of a point: x, ${names.join(', ')}`);

  const get = (name, other) => {
    const value = result[name] ?? other;
    if (value instanceof Date) return toTicks(value);
    if (!Number.isFinite(value)) throw new TypeError(`the ${name} of a point must be a number or a Date, not ${value}`);
    return value;
  };

  // a gap
  if ((isFinancial ? FINANCIAL : ['y']).some(name => result[name] === null)) return null;

  return isFinancial ? [get('x', index), ...FINANCIAL.map(name => get(name))] : [get('x', index), get('y'), get('weight', 0)];
}
