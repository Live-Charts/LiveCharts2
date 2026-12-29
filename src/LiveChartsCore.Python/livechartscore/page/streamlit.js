// The page's side of streamlit.py. Streamlit puts each chart in a page of its own, and talks to it with messages.
import { addIds, getChanges } from './changes.js';
import { openFiles } from './files.js';

const canvas = document.querySelector('canvas'), message = document.querySelector('pre');

let liveCharts = null, chart = null, json = null, functions = '', queue = Promise.resolve(), lastEvent = 0;

const send = (type, data) => parent.postMessage({ isStreamlitMessage: true, type: `streamlit:${type}`, ...data }, '*');

// the number makes that the same event two times is two events for Streamlit
const sendEvent = (name, argument) =>
  send('setComponentValue', { dataType: 'json', value: { name, argument, number: Date.now() * 1000 + ++lastEvent } });

/** Downloads the files. The first chart keeps them for the others, and for the next time, when the browser allows it. */
async function download(names, version) {
  const getUrl = name => new URL(name === 'bridge.js' ? `${name}?v=${version}` : `files/${name}.gz?v=${version}`, import.meta.url).href;
  const get = async url => {
    const response = await fetch(url);
    if (!response.ok) throw new Error(`${url} was not found (${response.status})`);
    return response;
  };
  const getAll = async read =>
    Object.fromEntries(await Promise.all(names.map(async name => [name, (await read(getUrl(name))).body])));

  // a browser has no caches in a http address of another machine
  if (!globalThis.caches || !navigator.locks) return getAll(get);

  return navigator.locks.request('livechartscore', async () => {
    const cache = await caches.open('livechartscore');
    for (const old of await cache.keys()) if (!old.url.endsWith(`?v=${version}`)) await cache.delete(old);

    return getAll(async url => {
      const kept = await cache.match(url);
      if (kept) return kept;
      const response = await get(url);
      await cache.put(url, response.clone());
      return response;
    });
  });
}

async function render({ json: complete, functions: names, height, files, version }) {
  if (canvas.clientHeight !== height) {
    canvas.style.height = `${height}px`;
    send('setFrameHeight', { height });
  }

  liveCharts ??= await openFiles(await download(files, version));

  const next = addIds(complete);
  if (!json || functions !== names.join() || !update(next)) {
    chart?.unload();
    json = chart = null;
    chart = await liveCharts.loadChart(canvas, next, names, sendEvent);
  }

  [json, functions, message.textContent] = [next, names.join(), ''];
}

function update(next) {
  const changes = getChanges(json, next);
  if (!changes) return false;

  try {
    if (changes.length > 0) chart.apply(changes);
    return true;
  } catch (error) {
    // some things can not change, then the chart is loaded again
    console.info(`LiveCharts: the chart is loaded again, ${error.message}`);
    return false;
  }
}

addEventListener('message', ({ data }) => {
  if (data.type !== 'streamlit:render') return;

  queue = queue.then(() => render(data.args)).catch(error => {
    console.error(error);
    message.textContent = `LiveCharts: ${error.message}`;
  });
});

send('componentReady', { apiVersion: 1 });
