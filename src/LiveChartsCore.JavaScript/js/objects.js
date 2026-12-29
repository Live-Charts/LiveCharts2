// The objects of C#, in JavaScript: axis.minLimit reads the property of the axis, and axis.minLimit = 5 changes it.
import { getCulture } from './cultures.js';
import { fromJson, toJson, toTicks } from './dates.js';

const CHANGES_OF_AN_ARRAY = ['push', 'pop', 'shift', 'unshift', 'splice', 'sort', 'reverse', 'fill', 'copyWithin'];

/** The objects of a chart. The number of each one is in Objects.cs. */
export class ChartObjects {
  #wasm;

  /** @param owner The JsonChart, what the events receive. */
  constructor(owner, number, wasm, functions) {
    this.owner = owner;
    this.number = number;
    this.#wasm = wasm;
    this.functions = functions;
    this.isUnloaded = false;
  }

  get wasm() {
    if (this.isUnloaded) throw new Error('the chart was unloaded');
    return this.#wasm;
  }

  getPoint = id => new ChartPoint(this, id);

  /** An object of the chart: an axis, a series, a visual... */
  getElement(id, methods = {}) {
    if (id === 0) return null;

    const element = new Proxy(new ChartElement(), {
      get: (target, name) =>
        Object.hasOwn(methods, name) ? methods[name]
          : isOfLanguage(target, name) ? target[name]
            : this.read(id, name),
      set: (_, name, value) => {
        if (Object.hasOwn(methods, name)) throw new TypeError(`${name} is a method`);
        this.#write(id, name, value);
        return true;
      }
    });

    ids.set(element, id);
    return element;
  }

  /** Reads a property, or an item of its list, see Charts.Read. */
  read(id, name, index = -1) {
    const value = this.wasm.Read(this.number, id, name, index);
    if (value === null || value === undefined) return null;
    if (value[0] === '*') return this.#getList(id, name);
    if (value[0] === '#') return this.getElement(Number(value.slice(1)));

    const start = value.indexOf('{');
    return start > 0 && /^\d+$/.test(value.slice(0, start))
      ? this.#getData(Number(value.slice(0, start)), value.slice(start))
      : freeze(fromJson(value));
  }

  readModel = json => freeze(fromJson(json));

  apply(id, operations) {
    const result = this.wasm.Apply(this.number, id, toJson(operations));
    return result === null || result === undefined ? null : freeze(fromJson(result));
  }

  #write(id, name, value) {
    const written = name === 'culture' && typeof value === 'string' ? getCulture(value) : value;
    this.wasm.Write(this.number, id, name, toJson(check(name, written)));
  }

  // an object of the data. This is a copy, but what is written also changes the object of the chart.
  #getData(id, json) {
    const data = fromJson(json);
    for (const name of Object.keys(data)) freeze(data[name]);

    return new Proxy(data, {
      set: (target, name, value) => {
        this.#write(id, name, value);
        target[name] = value;
        return true;
      }
    });
  }

  // a list of an object, with the methods of the ones of C#; it is read as an array
  #getList(id, name) {
    const count = () => Number(this.wasm.Read(this.number, id, name, -1).slice(1));
    const item = i => this.read(id, name, i);
    const all = () => Array.from({ length: count() }, (_, i) => item(i));

    const methods = {
      add: value => { this.apply(id, { op: 'add', path: name, value: check('add', value) }); },
      insert: (index, value) => { this.apply(id, { op: 'insert', path: name, index, value: check('insert', value) }); },
      removeAt: index => { this.apply(id, { op: 'removeAt', path: name, index }); },
      clear: () => { this.apply(id, { op: 'clear', path: name }); },
      toJSON: all
    };

    return new Proxy(new ChartList(), {
      get(_, key) {
        if (key === 'length') return count();
        if (isIndex(key)) return Number(key) < count() ? item(Number(key)) : undefined;
        if (Object.hasOwn(methods, key)) return methods[key];
        if (CHANGES_OF_AN_ARRAY.includes(key))
          throw new TypeError(`a list of a chart has no ${key}, use add, insert, removeAt, clear, or list[index] = item`);

        const value = Array.prototype[key];
        return typeof value !== 'function' || key === 'constructor' ? value : (...args) => all()[key](...args);
      },
      set: (_, key, value) => {
        if (!isIndex(key)) throw new TypeError(`"${String(key)}" is not a position of the list`);
        this.apply(id, { op: 'set', path: `${name}[${key}]`, value: check(key, value) });
        return true;
      }
    });
  }
}

/** A point, what the functions receive. It has what a ChartPoint has in C#. */
class ChartPoint {
  #objects;
  #id;

  constructor(objects, id) {
    this.#objects = objects;
    this.#id = id;
  }

  /** The value in the main axis, a Date when it is an axis of dates. */
  get value() { return this.#objects.read(this.#id, 'value'); }

  /** The position in the values of the series. */
  get index() { return this.#objects.read(this.#id, 'index'); }

  /** The item of the values, a number or an object. */
  get model() { return this.#objects.read(this.#id, 'model'); }

  get series() { return this.#objects.read(this.#id, 'series'); }

  /** The shape. */
  get visual() { return this.#getElement('visual'); }

  /** The data label, null when there is none. */
  get label() { return this.#getElement('label'); }

  toJSON() {
    const { value, index, model } = this;
    return { value, index, model };
  }

  #getElement(name) {
    const { wasm, number, functions } = this.#objects;
    const id = wasm.Read(number, this.#id, name, -1);
    if (!id) return null;

    const element = Number(id.slice(1));
    const setState = (state, isOn) => wasm.SetState(number, this.#id, name === 'label', state, isOn);

    return this.#objects.getElement(element, {
      setState: state => setState(state, true),
      clearState: state => setState(state, false),
      setTransition(animation, ...properties) {
        const { duration = 0, easing = 'lineal', repeatTimes = 0 } = animation ?? { duration: -1 };
        const isFunction = typeof easing === 'function';
        wasm.SetTransition(
          number, element, properties.join(), duration, isFunction ? null : easing,
          isFunction ? functions.setEasing(number, element, easing) : 0, repeatTimes);
      }
    });
  }
}

class ChartElement { }

const ids = new WeakMap(); // the number of each element

/** Gets the number of an object of a chart. */
export function getId(element) {
  if (!ids.has(element)) throw new TypeError('it is not an object of a chart');
  return ids.get(element);
}

class ChartList { }

/** The number of a value in an axis. */
export const toNumber = value => value instanceof Date ? toTicks(value) : value;

// what the language looks for by itself: in a log, in an await...
const isOfLanguage = (target, name) => typeof name !== 'string' || name in target || name === 'toJSON' || name === 'then';

const isIndex = key => typeof key === 'string' && /^\d+$/.test(key);

function check(name, value) {
  if (typeof value === 'function')
    throw new TypeError(`"${name}" needs the name of a function, "@myFunction", and the function goes with the ones of the chart`);
  return value ?? null;
}

// it is a copy, so a change in it would do nothing: then it is an error
function freeze(value) {
  if (value === null || typeof value !== 'object' || value instanceof Date) return value;
  for (const name of Object.keys(value)) freeze(value[name]);
  return Object.freeze(value);
}
