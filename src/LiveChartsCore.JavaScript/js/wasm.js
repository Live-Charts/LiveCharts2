// Opens LiveCharts.wasm. The compiler also writes its own scripts to do this, but they are for any program (files, streams,
// environments...) and they are 4 times larger than the ones of LiveCharts; this file only has what LiveCharts uses.
//
// It depends on the version of NetWasm, when it changes run the tests of the README.

// what each export returns when it is not a number; the arguments are numbers, booleans, strings or arrays of integers
const RESULTS = {
  Apply: 'string', Read: 'string', ScalePixelsToData: 'string',
  GetFrame: Float32Array, GetPointsAt: Int32Array, ScaleDataToPixels: Float64Array
};

const EXPORTS = ['Apply', 'GetFrame', 'GetObject', 'GetPointsAt', 'Load', 'Pinch', 'PointerDown', 'PointerLeave', 'PointerMove',
  'PointerUp', 'Read', 'Resize', 'RotateTo', 'ScaleDataToPixels', 'ScalePixelsToData', 'SetSharedAxes', 'SetState', 'SetTransition',
  'Unload', 'UsesTouch', 'Wheel', 'Write'];

/**
 * Opens the .wasm.
 * @param page The functions of Host.cs.
 * @param file The address of the file.
 * @returns The functions of Exports.cs.
 */
export async function open(page, file = new URL('./LiveCharts.wasm', import.meta.url)) {
  let wasm, memory;

  // the memory has other buffer when it grows
  let buffer = null, view = null;
  const getView = () => {
    if (buffer !== memory.buffer) view = new DataView(buffer = memory.buffer);
    return view;
  };

  // the strings and the errors of JavaScript, C# has their numbers
  const objects = new Map();
  let lastObject = 0;
  const keep = value => {
    if (value === null || value === undefined) return 0;
    objects.set(++lastObject, value);
    return lastObject;
  };

  // an object of C# is an address: a string has its length and its characters, an array its length and the address of its items
  const readString = address => {
    if (address === 0) return null;
    const length = getView().getInt32(address + 4, true);
    const characters = new Uint16Array(memory.buffer, address + 8, length);
    let text = '';
    for (let i = 0; i < length; i += 8192) text += String.fromCharCode.apply(null, characters.subarray(i, i + 8192));
    return text;
  };

  const readArray = (address, type) => {
    if (address === 0) return null;
    const start = getView().getUint32(address + 8, true);
    return new type(memory.buffer.slice(start, start + getView().getInt32(address + 4, true) * type.BYTES_PER_ELEMENT));
  };

  // C# releases this memory
  const writeArray = items => {
    if (items === null || items === undefined) return [0, -1];
    if (items.length === 0) return [0, 0];
    const start = wasm.native_alloc(items.byteLength);
    new Uint8Array(memory.buffer, start, items.byteLength).set(new Uint8Array(items.buffer, items.byteOffset, items.byteLength));
    return [start, items.length];
  };

  // an error of the page goes through C#, a try/catch there can take it
  let error = null;

  // a function of the page whose result goes to an address, it returns 1 when it failed
  const call = (run, write) => (...args) => {
    const result = args.pop();
    try {
      write(result, run(...args));
      return 0;
    } catch (thrown) {
      error = { value: thrown ?? new Error() };
      return 1;
    }
  };

  const direct = run => (...args) => {
    try {
      return run(...args);
    } catch (thrown) {
      error = { value: thrown ?? new Error() };
      throw thrown;
    }
  };

  const toString = (address, text) => getView().setInt32(address, keep(text), true);
  const toInt = (address, number) => getView().setInt32(address, number, true);
  const toNothing = () => { };
  const toArray = type => (address, items) => {
    const [start, length] = writeArray(items && type.from(items));
    getView().setUint32(address, start, true);
    getView().setInt32(address + 8, length, true);
  };

  const events = new Events((address, index, value) => {
    getView().setUint32(address, index, true);
    getView().setUint32(address + 4, value, true);
  });

  const setTime = address => {
    const now = performance.timeOrigin + performance.now(), seconds = Math.floor(now / 1000);
    getView().setBigInt64(address, BigInt(seconds), true);
    getView().setUint32(address + 8, Math.floor((now - seconds * 1000) * 1e6), true);
  };

  const errors = [];
  const imports = {
    livecharts: {
      requestFrame: direct(page.requestFrame),
      setError: call(message => page.setError(readString(message)), toNothing),
      getDefaultFamily: call(page.getDefaultFamily, toString),
      hasFamily: call(family => page.hasFamily(readString(family)), toInt),
      getMetrics: call((family, weight, slant) => page.getMetrics(readString(family), weight, slant), toArray(Float64Array)),
      getAdvances: call((family, weight, slant, text) =>
        page.getAdvances(readString(family), weight, slant, readString(text)), toArray(Int32Array)),
      findFunction: call((chart, name) => page.findFunction(chart, readString(name)), toInt),
      call: call((number, kind, numbers, ids) =>
        page.call(number, kind, readArray(numbers, Float64Array), readArray(ids, Int32Array)), toString),
      callMapping: call((number, model, index) => page.callMapping(number, readString(model), index), toArray(Float64Array)),
      callEasing: direct(page.callEasing)
    },
    'netwasm.host.v1': {
      interop_string_length: id => objects.get(id)?.length ?? -1,
      interop_copy_string_utf16(id, address) {
        const text = objects.get(id);
        const characters = new Uint16Array(memory.buffer, address + 8, text.length);
        for (let i = 0; i < text.length; i++) characters[i] = text.charCodeAt(i);
        return 0;
      },
      interop_release_handle: id => { objects.delete(id); },
      value_copy: id => keep(objects.get(id)),
      value_release: id => { objects.delete(id); },
      error_pending_managed: () => 0n,
      error_pending_message: call(() => error && String(error.value), toString),
      error_take() {
        const taken = error;
        error = null;
        return taken ? keep(taken.value) : 0;
      },
      error_same: (a, b) => objects.get(a) === objects.get(b) ? 1 : 0,
      error_offer_export: id => { objects.delete(id); },
      raise_terminal_exception() { },
      report_terminal_exception_v2(type, message, length) {
        console.error('LiveCharts:', length > 0 ? String.fromCharCode(...new Uint16Array(memory.buffer, message + 8, length)) : 'error');
      }
    },
    $root: events.imports,
    'cm32p2|wasi:cli/environment@0.3': {
      'get-environment': address => new Uint8Array(memory.buffer, address, 8).fill(0),
      'get-initial-cwd': address => new Uint8Array(memory.buffer, address, 12).fill(0)
    },
    // Console.Error, and the messages of an error that nobody takes
    'cm32p2|wasi:cli/stderr@0.3': { 'write-via-stream': () => 1 },
    'wasi:cli/stderr@0.3.2': {
      '[stream-new-0]write-via-stream': () => 1n | 2n << 32n,
      '[async-lower][stream-write-0]write-via-stream'(stream, address, length) {
        console.error(new TextDecoder().decode(new Uint8Array(memory.buffer, address, length)));
        return length << 4;
      }
    },
    'cm32p2|wasi:clocks/monotonic-clock@0.3': { now: () => BigInt(Math.floor(performance.now() * 1e6)) },
    'cm32p2|wasi:clocks/system-clock@0.3': { now: setTime },
    'wasi:clocks/monotonic-clock@0.3.2': { '[async-lower]wait-for': nanoseconds => events.wait(Number(nanoseconds) / 1e6) },
    'cm32p2|wasi:random/random@0.3': {
      'get-random-u64': () => crypto.getRandomValues(new BigInt64Array(1))[0],
      'get-random-bytes'(count, address) {
        const [start, length] = writeArray(crypto.getRandomValues(new Uint8Array(Number(count))));
        getView().setUint32(address, start, true);
        getView().setUint32(address + 4, length, true);
      }
    },
    'cm32p2|wasi:filesystem/preopens@0.3': { 'get-directories': address => new Uint8Array(memory.buffer, address, 8).fill(0) }
  };

  // the rest is for files, LiveCharts has none
  const module = await compile(file);
  for (const { module: name, name: item } of WebAssembly.Module.imports(module))
    (imports[name] ??= {})[item] ??= () => { throw new Error(`LiveCharts.wasm needs ${name} ${item}`); };

  wasm = (await WebAssembly.instantiate(module, imports)).exports;
  memory = wasm.memory;
  wasm.cm32p2_initialize();

  const collect = createCollector(wasm);
  let calls = 0; // a function of the page can call C#, while C# waits for it
  events.run(wasm);

  const result = {};
  for (const name of EXPORTS) {
    const type = RESULTS[name];

    result[name] = (...args) => {
      const strings = [];
      calls++;
      collect();
      const values = args.flatMap(arg => {
        if (typeof arg !== 'string') return Array.isArray(arg) ? writeArray(Int32Array.from(arg)) : arg ?? 0;
        strings.push(keep(arg));
        return strings.at(-1);
      });

      try {
        const value = wasm[name](...values);
        return type === undefined ? value : type === 'string' ? readString(value) : readArray(value, type);
      } catch (thrown) {
        if (wasm.exception_get_active() !== 0) wasm.exception_clear_active();
        throw new Error(`${name} failed`, { cause: thrown });
      } finally {
        for (const id of strings) objects.delete(id);
        if (--calls === 0) events.run(wasm);
      }
    };
  }
  return result;
}

async function compile(file) {
  const response = await fetch(file);
  if (!response.ok) throw new Error(`${file} was not found (${response.status})`);

  // some servers do not know the type of the file
  return response.headers.get('content-type') === 'application/wasm'
    ? WebAssembly.compileStreaming(response)
    : WebAssembly.compile(await response.arrayBuffer());
}

/**
 * The timers and the tasks of .NET. They wait for an event in a "set", as the asynchronous functions of the Component Model of
 * WebAssembly: a timer is a number that joins a set, and it has an event when its time comes.
 */
class Events {
  #timers = new Map(); // number -> { set, timeout, isReady, isEnded }
  #last = 0;
  #writeEvent;
  #waiting = null; // the set that .NET waits for, when it has nothing else to do
  #isRunning = false;
  #hasMore = false;
  #wasm;

  constructor(writeEvent) {
    this.#writeEvent = writeEvent;
  }

  imports = {
    '[waitable-set-new]': () => ++this.#last,
    '[waitable-set-wait]': (set, address) => {
      const [code, index, value] = this.#take(set) ?? [0, 0, 0];
      this.#writeEvent(address, index, value);
      return code;
    },
    '[waitable-join]': (timer, set) => {
      this.#timers.get(timer).set = set;
      this.#wake();
    },
    '[subtask-cancel]': number => {
      const timer = this.#timers.get(number);
      clearTimeout(timer.timeout);
      timer.isReady = false;
      return timer.isEnded ? 2 : 4;
    },
    '[subtask-drop]': timer => { this.#timers.delete(timer); },
    '[thread-yield]': () => 0
  };

  wait(milliseconds) {
    const timer = { set: 0, isReady: false, isEnded: false };
    this.#timers.set(++this.#last, timer);

    // the longest time of a browser is 24 days
    timer.timeout = setTimeout(() => {
      timer.isReady = timer.isEnded = true;
      this.#wake();
    }, Math.min(Math.max(Math.ceil(milliseconds), 0), 2147483647));

    return this.#last << 4 | 1;
  }

  /** Runs what is pending in .NET, after each call to C#. */
  run(wasm) {
    this.#wasm = wasm;
    if (this.#isRunning) this.#hasMore = true;
    else if (this.#waiting === null) this.#continue(() => wasm['netwasm.events.run']());
    else this.#send([0, 0, 0]); // it waits for a timer, but now there can be more work
  }

  #wake() {
    if (this.#isRunning || this.#waiting === null) return;
    const event = this.#take(this.#waiting);
    if (event) this.#send(event);
  }

  #send = event => this.#continue(() => this.#wasm['netwasm.events.callback'](...event));

  // each step returns what .NET does next: 0 it ended, 1 it goes on later, 2 it waits for an event, 3 it goes on now
  #continue(step) {
    this.#isRunning = true;
    this.#waiting = null;

    try {
      for (; ;) {
        const next = step(), code = next & 15, set = next >>> 4;
        if (code === 0) return;

        let event = code === 1 ? null : this.#take(set);
        if (event === null && this.#hasMore) event = [0, 0, 0];
        this.#hasMore = false;

        if (event === null && code !== 3) {
          this.#waiting = set;
          if (code === 1) setTimeout(() => { if (this.#waiting === set) this.#send(this.#take(set) ?? [0, 0, 0]); });
          return;
        }

        step = () => this.#wasm['netwasm.events.callback'](...(event ?? [0, 0, 0]));
      }
    } catch (error) {
      console.error('LiveCharts:', error);
    } finally {
      this.#isRunning = false;
    }
  }

  // an event is the code of a task, its number, and 2 because it ended
  #take(set) {
    for (const [number, timer] of this.#timers)
      if (timer.isReady && timer.set === set) {
        timer.isReady = false;
        return [1, number, 2];
      }
    return null;
  }
}

// .NET releases its memory when the page has nothing to do; after a while without calls it does a deeper collection, less often
// each time that it finds little to release
function createCollector(wasm) {
  const idle = globalThis.requestIdleCallback ?? (run => setTimeout(run, 200)); // Safari does not have it
  let isIdleRequested = false, isPending = false, hasTimer = false, wasUsed = false, delay = 1000;

  const quiet = () => {
    if (wasUsed) {
      wasUsed = false;
      setTimeout(quiet, delay);
      return;
    }

    hasTimer = false;
    if (!isPending) return;
    isPending = false;

    const start = performance.now(), released = wasm.collect_when_quiet();
    if (released === 0) return;
    delay = Math.min(60000, Math.max(released - 1 >= 32 ? 1000 : delay * 2, (performance.now() - start) * 20));
  };

  return () => {
    if (!isIdleRequested) {
      isIdleRequested = true;
      idle(() => {
        isIdleRequested = false;
        if (wasm.collect_when_idle() !== 0) isPending = false;
      });
    }

    isPending = true;
    if (hasTimer) {
      wasUsed = true;
      return;
    }
    hasTimer = true;
    setTimeout(quiet, delay);
  };
}
