// Opens notebooks in a real JupyterLab and checks what the page draws and how much it receives.
//   ONLY=one,click for some of the tests
//   PYTHON=<python with jupyterlab and anywidget> PLAYWRIGHT=<folder of playwright> node notebook.mjs [folder for the pictures]
import { spawn } from 'node:child_process';
import { mkdtempSync, readFileSync, writeFileSync, rmSync } from 'node:fs';
import { createRequire } from 'node:module';
import { createServer } from 'node:net';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

const { chromium } = createRequire(import.meta.url)(process.env.PLAYWRIGHT);
// a free port: never the server of another run
const port = await new Promise(r => { const s = createServer().listen(0, '127.0.0.1', () => { const { port } = s.address(); s.close(() => r(port)); }); });
const token = 'local-test', root = mkdtempSync(join(tmpdir(), 'lvc-notebook-')), pictures = process.argv[2];
const sleep = ms => new Promise(r => setTimeout(r, ms));

const line = `{"series": [{"type": "line", "id": "points", "values": [1, 5, 3]}]}`;
const sample = JSON.parse(readFileSync(resolve(import.meta.dirname, '../../samples/PythonSample/livecharts.ipynb')));
const notebooks = {
  // the sample, until the cell that stops the thread
  sample: sample.cells.filter(x => x.cell_type === 'code').map(x => x.source.join('')).slice(0, -1),
  changes: [
    `from livechartscore import JsonChart
from datetime import datetime, timedelta
start, got = datetime(2026, 1, 31), []
def on_pressed(e):
    place = e.chart.scalePixelsToData(e.pointerPosition)
    got.append(f"{type(place.x).__name__} {place.x.year} {type(place.y).__name__}")
def on_data(points):
    got.append(f"{points[0].series.name} {points[0].index} {points[0].model['dateTime'].isoformat()}")
def on_title(e):
    got.append(f"{e.visualElement.text}")
chart = JsonChart({
    "title": {"type": "label", "id": "title", "text": "before", "textSize": 30, "pointerDown": "@on_title"},
    "pointerPressed": "@on_pressed", "dataPointerDown": "@on_data",
    "series": [{"type": "column", "name": "Sales", "modelType": "dateTimePoint",
                "values": [{"dateTime": start + timedelta(days=i), "value": 5} for i in range(3)]}],
    "xAxes": [{"type": "dateTimeAxis", "id": "x", "interval": "1.0:0:0", "dateFormatter": "{value:MMM d}"}],
    "yAxes": [{"minLimit": 0}],
}, {"on_pressed": on_pressed, "on_data": on_data, "on_title": on_title})
chart`,
    `chart.view.series.add({"type": "line", "name": "Second", "values": []})
second = chart.view.series[1]
second.name = "Other"
chart.view.series.removeAt(1)
chart.view.series[0].values[1].value = 9
chart.view.series[0].fill = "#f00"
chart.view.title.text = "after"
chart.get("x").labelsPaint = "#00f"`,
    `print("got:", got)`,
    `chart.get("x").minLimitt = 5`,
  ],
  one: [`from livechartscore import JsonChart\nJsonChart(${line})`],
  many: [`from livechartscore import JsonChart\nfrom IPython.display import display\nfor i in range(20): display(JsonChart(${line}))`],
  mistake: [`from livechartscore import JsonChart\nJsonChart({"series": [{"type": "pie", "values": [1]}]})`],
  // the first chart of the page, in a cell that is still running
  busy: [`from livechartscore import JsonChart\nfrom IPython.display import display\nimport time, random\nchart = JsonChart({"series": [{"type": "line", "id": "points", "values": []}]})\ndisplay(chart)\nfor i in range(80):\n    chart.get("points").values.add(random.random())\n    time.sleep(0.1)\nprint("done")`],
  // the changes are before the chart is in the page, and nothing changes after
  early: [
    `from livechartscore import JsonChart\nfrom IPython.display import display\nchart = JsonChart({"series": [{"type": "line", "id": "points", "values": [1, 5, 3]}]})\nchart.get("points").stroke = "#0f0"\nchart.get("points").values.add(7)\ndisplay(chart)`,
    `other = JsonChart({"series": [{"type": "line", "id": "points", "values": [1, 5, 3]}]})\nother.get("points").stroke = "#0f0"\nother`,
  ],
  // a globe turns before it is in the page, another one after, and the last one does not turn
  globe: [
    `from livechartscore import JsonChart\nfrom IPython.display import display\nglobes = [JsonChart({"chart": "map", "mapProjection": "orthographic", "series": [{"type": "heatLand", "lands": [{"name": "mex", "value": 1}, {"name": "jpn", "value": 2}]}]}, height="250px") for _ in range(3)]\nglobes[0].rotateTo(100, 35)\ndisplay(*globes)`,
    `globes[1].rotateTo(100, 35, 300)`,
  ],
  // "alone" is the same chart as "first", without sharing
  shared: [
    `from livechartscore import JsonChart, SharedAxes
from IPython.display import display
def get_chart(count):
    return JsonChart({"zoomMode": "x", "series": [{"type": "line", "values": list(range(count))}], "xAxes": [{"id": "x"}], "yAxes": [{"minLimit": 0, "maxLimit": 50}]}, height="200px")
first, second, alone = get_chart(10), get_chart(50), get_chart(10)
display(first, alone)`,
    `SharedAxes.set(first.get("x"), second.get("x"))
second`,
    `second.close()`,
  ],
  // one that is in the page, one that is not, a globe that turned, and a page that zoomed
  image: [
    `from livechartscore import JsonChart
from IPython.display import display
import pathlib, struct
json = {"zoomMode": "x", "series": [{"type": "line", "id": "a", "values": list(range(50))}]}
shown, hidden = JsonChart(json, height="300px"), JsonChart(json)
globe = JsonChart({"chart": "map", "mapProjection": "orthographic", "series": [{"type": "heatLand", "lands": [{"name": "mex", "value": 1}, {"name": "jpn", "value": 2}]}]})
globe.rotateTo(100, 35)
shown.saveImage("shown.png")
hidden.saveImage("hidden.jpg", "jpeg", 90, width=500, height=200)
globe.saveImage("globe.png", width=300, height=300)
display(shown)`,
    `shown.saveImage("zoomed.png")`,
  ],
  click: [
    `from livechartscore import JsonChart\nfrom IPython.display import display\ndef on_pressed(e):\n    p = e.chart.scalePixelsToData(e.pointerPosition)\n    chart.get("points").values.add([p.x, p.y])\nchart = JsonChart({"pointerPressed": "@on_pressed", "series": [{"type": "line", "id": "points", "values": [[0, 5], [3, 8], [7, 9]]}]}, {"on_pressed": on_pressed})\ndisplay(chart)\ndisplay(chart)`,
    `print("points:", len(chart.get("points").values))`,
  ],
  live: [`from livechartscore import JsonChart\nimport threading, time, random\nchart = JsonChart({"series": [{"type": "line", "id": "points", "values": []}]})\ndef read():\n    while True:\n        chart.get("points").values.add(random.random())\n        time.sleep(0.1)\nthreading.Thread(target=read, daemon=True).start()\nchart`],
};
for (const [name, cells] of Object.entries(notebooks)) {
  writeFileSync(join(root, `${name}.ipynb`), JSON.stringify({
    nbformat: 4, nbformat_minor: 5, metadata: { kernelspec: { name: 'python3', display_name: 'Python 3', language: 'python' } },
    cells: cells.map((source, i) => ({ id: `c${i}`, cell_type: 'code', metadata: {}, execution_count: null, outputs: [], source })),
  }));
}

const server = spawn(process.env.PYTHON, ['-m', 'jupyterlab', '--no-browser', '--ip=127.0.0.1', `--port=${port}`, '--ServerApp.port_retries=0', `--ServerApp.root_dir=${root}`],
  { env: { ...process.env, JUPYTER_TOKEN: token, PYTHONPATH: resolve(import.meta.dirname, '../../src/LiveChartsCore.Python') }, stdio: 'ignore' });
const browser = await chromium.launch();
let failed = 0;
const check = (ok, text) => { if (!ok) failed++; console.log(`${ok ? 'ok  ' : 'FAIL'} ${text}`); };

// each canvas as a number: 0 when nothing is drawn
const drawn = page => page.evaluate(() => [...document.querySelectorAll('.jp-OutputArea canvas')].map(c => {
  if (!c.width || !c.height) return 0;
  const d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data;
  let h = 0; for (let i = 0; i < d.length; i += 4) if (d[i + 3]) h = (h * 31 + d[i] + i) >>> 0;
  return h;
}));
const until = async (f, ms = 20000) => { const end = Date.now() + ms; while (Date.now() < end) { if (await f()) return true; await sleep(100); } return false; };
const text = page => page.evaluate(() => [...document.querySelectorAll('.jp-OutputArea-output')].map(x => x.textContent).join('\n'));

async function open(name) {
  const page = await (await browser.newContext({ viewport: { width: 1000, height: 1300 } })).newPage();
  const got = { bytes: 0, errors: [] };
  page.on('websocket', ws => ws.on('framereceived', f => { got.bytes += f.payload.length; }));
  page.on('pageerror', e => got.errors.push(e.message));
  page.on('console', m => { if (m.type() === 'error' && /LiveCharts|anywidget|widget/i.test(m.text())) got.errors.push(m.text()); });
  await page.goto(`http://127.0.0.1:${port}/lab/workspaces/${name}/tree/${name}.ipynb?token=${token}`);
  await page.waitForSelector('.jp-Notebook .jp-Cell');
  await until(() => page.evaluate(() => !!document.querySelector('.jp-Notebook-ExecutionIndicator[data-status="idle"]')));
  return { page, got };
}
// before the kernel is ready Jupyter ignores the key, or asks which kernel to use; and while it connects it forgets the cells that wait to
// run: [*] is [ ] again
const run = async (page, i) => {
  const prompt = page.locator('.jp-Notebook .jp-Cell .jp-InputPrompt').nth(i);
  const started = await until(async () => {
    const select = page.locator('.jp-Dialog .jp-mod-accept');
    if (await select.count()) await select.first().click({ timeout: 3000 }).catch(() => {});
    try { await page.locator('.jp-Notebook .jp-Cell .cm-content').nth(i).click({ timeout: 3000 }); } catch { return false; }
    await page.keyboard.press('Control+Enter');
    const state = async () => (await prompt.textContent()).trim();
    if (!await until(async () => await state() !== '[ ]:', 3000)) return false;
    await until(async () => await state() !== '[*]:', 3000); // a cell can be slow
    return await state() !== '[ ]:';
  }, 40000);
  if (!started) throw new Error('the cell did not run');
};

const tests = {
  async sample() {
    const { page, got } = await open('sample');
    for (let i = 0; i < notebooks.sample.length; i++) await run(page, i);
    check(await until(async () => (await drawn(page)).filter(Boolean).length === 2), 'the sample draws its charts');
    await sleep(1500);
    check(!got.errors.length, `sample: no errors ${got.errors}`);
    if (pictures) await page.screenshot({ path: join(pictures, 'sample.png') });
  },
  async changes() {
    const { page, got } = await open('changes');
    await run(page, 0);
    check(await until(async () => (await drawn(page)).filter(Boolean).length === 1), 'a chart with dates');
    await sleep(1200);
    const [before] = await drawn(page);
    await run(page, 1);
    check(await until(async () => (await drawn(page))[0] !== before), 'the series, the title and the axis change');
    await sleep(1200);
    const canvas = page.locator('.jp-OutputArea canvas').first(), { width } = await canvas.boundingBox();
    await canvas.click({ position: { x: width / 2, y: 300 } });
    await canvas.click({ position: { x: width / 2, y: 20 } });
    await run(page, 2);
    const isThere = x => until(async () => (await text(page)).includes(x), 5000);
    check(await isThere('datetime 2026 float'), 'a click gives a date to Python');
    check(await isThere('Sales 1 2026-02-01T00:00:00'), 'and the point, with its model');
    check(await isThere("'after'"), 'and the visual');
    if (pictures) await page.screenshot({ path: join(pictures, 'changes.png') });
    check(!got.errors.length, `changes: no errors ${got.errors}`);
    await run(page, 3);
    check(await isThere('minLimitt'), 'a mistake in a change is seen in the page');
  },
  async one() {
    const { page, got } = await open('one');
    await run(page, 0);
    check(await until(async () => (await drawn(page)).filter(Boolean).length === 1), `1 chart is drawn, ${Math.round(got.bytes / 1000)} KB received`);
    check(!got.errors.length, `one: no errors ${got.errors}`);
  },
  async mistake() {
    const { page } = await open('mistake');
    await run(page, 0);
    const error = page.getByText(/a pie series needs "chart": "pie"/);
    check(await until(async () => (await error.count()) > 0 && (await error.first().boundingBox()).y < 400), 'a mistake in the JSON is seen in the page');
  },
  async many() {
    const { page, got } = await open('many');
    await run(page, 0);
    check(await until(async () => (await drawn(page)).filter(Boolean).length === 20), `20 charts are drawn, ${Math.round(got.bytes / 1000)} KB received`);
    // LiveCharts once, or twice: Jupyter asks for all the widgets again when it connects while the cell runs
    check(got.bytes < 3e6, 'LiveCharts is not sent with each chart');
    check(!got.errors.length, `many: no errors ${got.errors}`);
    if (pictures) await page.screenshot({ path: join(pictures, 'many.png') });
  },
  async busy() {
    const { page, got } = await open('busy');
    await run(page, 0);
    const seen = new Set();
    await until(async () => { for (const h of await drawn(page)) if (h) seen.add(h); return (await text(page)).includes('done'); });
    check(seen.size > 10, `the first chart moves while its cell runs: ${seen.size} different pictures`);
    check(!got.errors.length, `busy: no errors ${got.errors}`);
  },
  async early() {
    const { page, got } = await open('early');
    await run(page, 0);
    await run(page, 1);
    const isGreen = () => page.evaluate(() => [...document.querySelectorAll('.jp-OutputArea canvas')].map(c => {
      const d = c.getContext('2d').getImageData(0, 0, c.width || 1, c.height || 1).data;
      for (let i = 0; i < d.length; i += 4) if (d[i] === 0 && d[i + 1] === 255 && d[i + 2] === 0) return true;
      return false;
    }));
    check(await until(async () => { const x = await isGreen(); return x.length === 2 && x.every(Boolean); }, 10000), `the changes before the chart is shown: ${await isGreen()}`);
    check(!got.errors.length, `early: no errors ${got.errors}`);
    if (pictures) await page.screenshot({ path: join(pictures, 'early.png') });
  },
  async globe() {
    const { page, got } = await open('globe');
    await run(page, 0);
    check(await until(async () => (await drawn(page)).filter(Boolean).length === 3), 'three globes');
    await run(page, 1);
    // Japan is the only thing in blue, and it is at the other side until the globe turns
    const hasJapan = () => page.evaluate(() => [...document.querySelectorAll('.jp-OutputArea canvas')].map(c => {
      const d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data;
      for (let i = 0; i < d.length; i += 4) if (d[i + 3] === 255 && d[i + 2] > d[i] + 100) return true;
      return false;
    }).join());
    check(await until(async () => await hasJapan() === 'true,true,false', 10000), `a globe turns, before and after it is in the page: ${await hasJapan()}`);
    check(!got.errors.length, `globe: no errors ${got.errors}`);
    if (pictures) await page.screenshot({ path: join(pictures, 'globe.png') });
  },
  async shared() {
    const { page, got } = await open('shared');
    const isSame = (a, b) => until(async () => { const x = await drawn(page); return x[0] && (x[0] === x[1]) === (a === b); }, 10000);
    await run(page, 0);
    check(await isSame(1, 1), 'two charts with the same data');
    await run(page, 1);
    check(await until(async () => (await drawn(page)).filter(Boolean).length === 3), 'the second chart is drawn');
    check(await isSame(1, 2), 'the first one has now the limits of the second one');
    await sleep(1200);
    const before = await drawn(page), { x, y, width } = await page.locator('.jp-OutputArea canvas').nth(2).boundingBox();
    await page.mouse.move(x + width / 2, y + 100);
    await page.mouse.wheel(0, -300);
    check(await until(async () => { const z = await drawn(page); return z[0] !== before[0] && z[2] !== before[2]; }), 'zooming the second one also moves the first one');
    await sleep(1200);
    check((await drawn(page))[1] === before[1], 'and not the other');
    if (pictures) await page.screenshot({ path: join(pictures, 'shared.png') });
    await run(page, 2);
    check(await until(async () => (await drawn(page)).length === 2), 'the second one is closed');
    check(!got.errors.length, `shared: no errors ${got.errors}`);
  },
  async image() {
    const { page, got } = await open('image');
    await run(page, 0);
    // the size and the colors of a file
    const read = async (name, type) => {
      let bytes;
      if (!await until(() => { try { bytes = readFileSync(join(root, name)); return bytes.length > 0; } catch { return false; } }, 15000)) return null;
      return page.evaluate(async ([data, type]) => {
        const image = await createImageBitmap(await (await fetch(`data:${type};base64,${data}`)).blob());
        const context = new OffscreenCanvas(image.width, image.height).getContext('2d');
        context.drawImage(image, 0, 0);
        const d = context.getImageData(0, 0, image.width, image.height).data;
        let blue = 0, hash = 0;
        for (let i = 0; i < d.length; i += 4) { if (d[i + 2] > d[i] + 100) blue++; hash = (hash * 31 + d[i]) | 0; }
        return { size: `${image.width} x ${image.height}`, blue, hash };
      }, [bytes.toString('base64'), type]);
    };
    const [shown, hidden, globe] = await Promise.all([read('shown.png', 'image/png'), read('hidden.jpg', 'image/jpeg'), read('globe.png', 'image/png')]);
    const { width } = await page.locator('.jp-OutputArea canvas').first().boundingBox();
    check(shown?.size === `${width} x 300` && shown.blue > 100, `the image of a chart: ${JSON.stringify(shown)}`);
    check(hidden?.size === '500 x 200' && hidden.blue > 100, `the one of a chart that is not in the page: ${JSON.stringify(hidden)}`);
    check(globe?.size === '300 x 300' && globe.blue > 20, `the one of a globe that turned: ${JSON.stringify(globe)}`);
    const { x, y } = await page.locator('.jp-OutputArea canvas').first().boundingBox();
    await page.mouse.move(x + width / 2, y + 100);
    await page.mouse.wheel(0, -600);
    await sleep(500);
    await run(page, 1);
    const zoomed = await read('zoomed.png', 'image/png');
    check(zoomed && zoomed.size === shown.size && zoomed.hash !== shown.hash, `with the zoom of the page: ${JSON.stringify(zoomed)}`);
    if (pictures) for (const name of ['shown.png', 'hidden.jpg', 'globe.png', 'zoomed.png']) writeFileSync(join(pictures, name), readFileSync(join(root, name)));
    check(!got.errors.length, `image: no errors ${got.errors}`);
    check(await page.evaluate(() => document.querySelectorAll('body > canvas').length) === 0, 'nothing stays in the page');
  },
  async click() {
    const { page, got } = await open('click');
    await run(page, 0);
    check(await until(async () => (await drawn(page)).filter(Boolean).length === 2), 'the same chart twice');
    await sleep(1500);
    const before = await drawn(page), canvas = page.locator('.jp-OutputArea canvas').first(), { width } = await canvas.boundingBox();
    await canvas.click({ position: { x: width * 0.6, y: 250 } });
    check(await until(async () => (await drawn(page)).every((h, i) => h !== before[i])), 'a click changes both');
    await run(page, 1);
    check(await until(async () => (await text(page)).includes('points: 4')), 'the point is in Python');
    check(!got.errors.length, `click: no errors ${got.errors}`);
    if (pictures) await page.screenshot({ path: join(pictures, 'click.png') });
  },
  async live() {
    const { page, got } = await open('live');
    await run(page, 0);
    const moves = async () => { const a = new Set(); for (let i = 0; i < 15; i++) { for (const h of await drawn(page)) if (h) a.add(h); await sleep(100); } return a.size; };
    await until(async () => (await drawn(page)).some(Boolean));
    let n = await moves();
    if (n <= 8) n = await moves(); // the other tests start at the same time
    check(n > 8, `real time: ${n} different pictures of 15`);
    await page.keyboard.press('ControlOrMeta+s');
    await sleep(1500);
    got.bytes = 0;
    await page.reload();
    check(await until(async () => (await drawn(page)).some(Boolean)), `the page loaded again draws the chart, ${Math.round(got.bytes / 1000)} KB received`);
    n = await moves();
    check(n > 8, `and it still moves: ${n} different pictures of 15`);
    check(!got.errors.length, `live: no errors ${got.errors}`);
    if (pictures) await page.screenshot({ path: join(pictures, 'live.png') });
  },
};

try {
  if (!await until(() => fetch(`http://127.0.0.1:${port}/api/status?token=${token}`).then(r => r.ok, () => false))) throw new Error('JupyterLab did not start');
  const only = process.env.ONLY?.split(',');
  await Promise.all(Object.entries(tests).filter(([name]) => !only || only.includes(name)).map(([name, f]) => f().catch(e => check(false, `${name}: ${e.message.split('\n')[0]}`))));
  // the kernels end with their sessions
  for (const s of await (await fetch(`http://127.0.0.1:${port}/api/sessions?token=${token}`)).json()) await fetch(`http://127.0.0.1:${port}/api/sessions/${s.id}?token=${token}`, { method: 'DELETE' });
} finally {
  await browser.close();
  server.kill('SIGTERM');
  if (!await until(() => server.exitCode !== null || server.signalCode !== null, 10000)) server.kill('SIGKILL');
  rmSync(root, { recursive: true, force: true });
}
console.log(failed ? `${failed} failed` : 'all ok');
process.exit(failed ? 1 : 0);
