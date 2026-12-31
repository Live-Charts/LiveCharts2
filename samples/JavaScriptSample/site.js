// Opens a sample: its JSON, and the code of its page when it has one, for its functions, its buttons or its timers.
import { JsonChart } from '../../src/LiveChartsCore.JavaScript/out/browser/livecharts.js';

export { JsonChart };

/** Gets the names of the samples, "Lines/Basic", in the order of ViewModelsSamples/Index.cs. */
export async function getSamples() {
  return (await fetch(getUrl('index.json'))).json();
}

/**
 * Opens a sample.
 * @param name The name.
 * @param host The element where the charts go.
 * @param toolbar The element where the buttons go.
 * @param hasCode False when the sample is only a JSON, so the page does not ask for a file that does not exist.
 */
export async function openSample(name, host, toolbar, hasCode = true) {
  const json = await readText(getUrl(`${name}.json`));
  const code = hasCode ? await readText(getUrl(`${name}.js`)) : null;
  const page = code === null ? {} : await import(`./samples/${name}.js`);

  // most of them are a chart, the others are a list
  const all = [JSON.parse(json)].flat();
  const charts = [];

  for (const item of all) {
    await page.prepare?.(item);
    const canvas = document.createElement('canvas');
    host.append(canvas);
    charts.push(await JsonChart.load(canvas, item, page.functions));
  }

  const timers = [];
  await page.default?.(createTools(charts, toolbar, timers));

  return {
    json, code, charts,
    close() {
      timers.forEach(timer => clearInterval(timer)); // it also stops a setTimeout
      charts.forEach(chart => chart.unload());
    }
  };
}

// next to this file, other pages also open the samples
const getUrl = file => new URL(`./samples/${file}`, import.meta.url);

async function readText(url) {
  const response = await fetch(url);
  return response.ok ? response.text() : null;
}

/** What the code of a sample can use. */
function createTools(charts, toolbar, timers) {
  const addInput = (text, input) => {
    const label = document.createElement('label');
    label.append(`${text} `, input);
    toolbar.append(label);
  };

  return {
    charts,
    chart: charts[0],

    button(text, click) {
      const button = document.createElement('button');
      button.textContent = text;
      button.onclick = () => click();
      toolbar.append(button);
    },

    select(text, options, value, change) {
      const select = document.createElement('select');
      for (const option of options) select.append(new Option(option, option, false, option === value));
      select.onchange = () => change(select.value);
      addInput(text, select);
    },

    slider(text, min, max, value, change) {
      const slider = document.createElement('input');
      Object.assign(slider, { type: 'range', min, max, value });
      slider.oninput = () => change(Number(slider.value));
      addInput(text, slider);
    },

    /** Runs something each few milliseconds, until the sample is closed. The delay is the wait before it starts. */
    every: (milliseconds, run, delay = 0) =>
      timers.push(setTimeout(() => timers.push(setInterval(run, milliseconds)), delay)),

    /** An integer, the max is not included, as Random.Next. */
    random,

    randomColor: () => `#${[0, 1, 2].map(() => random(0, 255).toString(16).padStart(2, '0')).join('')}`
  };
}

const random = (min, max) => min + Math.floor(Math.random() * (max - min));
