// Opens samples/PythonSample/dashboard.py in a real Streamlit and checks the charts.
//   PYTHON=<python with streamlit> PLAYWRIGHT=<folder of playwright> node streamlit.mjs [folder for the pictures]
import { spawn } from 'node:child_process';
import { createRequire } from 'node:module';
import { createServer } from 'node:net';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const { chromium } = createRequire(import.meta.url)(process.env.PLAYWRIGHT);
const pictures = process.argv[2], app = resolve(dirname(fileURLToPath(import.meta.url)), '../../samples/PythonSample/dashboard.py');
const port = await new Promise(r => { const s = createServer().listen(0, '127.0.0.1', () => { const { port } = s.address(); s.close(() => r(port)); }); });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const until = async (f, ms = 25000) => { const end = Date.now() + ms; while (Date.now() < end) { if (await f().catch(() => false)) return true; await sleep(100); } return false; };
let failed = 0;
const check = (ok, text) => { if (!ok) failed++; console.log(`${ok ? 'ok  ' : 'FAIL'} ${text}`); };

const server = spawn(process.env.PYTHON, ['-m', 'streamlit', 'run', app, '--server.address=127.0.0.1', `--server.port=${port}`, '--server.headless=true',
  '--browser.gatherUsageStats=false', '--theme.base=light'], { stdio: 'ignore', env: { ...process.env, PYTHONPATH: resolve(import.meta.dirname, '../../src/LiveChartsCore.Python') } });
const browser = await chromium.launch();
try {
  const url = `http://127.0.0.1:${port}`;
  if (!await until(() => fetch(`${url}/_stcore/health`).then(r => r.ok))) throw new Error('Streamlit did not start');
  const page = await browser.newPage({ viewport: { width: 1300, height: 1300 } });
  const wasm = [], logs = [];
  page.on('response', async r => { if (r.url().includes('.wasm.gz')) wasm.push(r.status()); });
  page.on('console', m => { if (/LiveCharts/.test(m.text())) logs.push(m.text()); });
  page.on('pageerror', e => logs.push(e.message));
  await page.goto(url);
  const frames = async () => (await Promise.all((await page.locator('iframe').elementHandles()).map(e => e.contentFrame()))).filter(Boolean); // in their order in the page
  const isDrawn = f => f.evaluate(() => {
    const c = document.querySelector('canvas'); if (!c.width || !c.height) return 0;
    const d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data;
    let n = 0; for (let i = 3; i < d.length; i += 4) if (d[i]) n++;
    return n > c.width * c.height / 100; // the axes, or a pie, and not only some dots
  });
  const all = async () => { const f = await frames(); return f.length === 4 && (await Promise.all(f.map(isDrawn))).every(Boolean); };
  check(await until(all), '4 charts are drawn');
  check(wasm.length === 1, `the wasm is downloaded ${wasm.length} time(s)`);
  await sleep(1500);
  if (pictures) await page.screenshot({ path: join(pictures, 'dashboard.png') });

  const [months, regions, share, live] = await frames();
  for (const f of await frames()) await f.evaluate(() => { window.sameChart = true; });
  // how many different pictures a chart shows in a time: one is a jump, many are an animation
  const watch = (f, ms) => f.evaluate(ms => new Promise(done => {
    const c = document.querySelector('canvas'), g = c.getContext('2d'), seen = new Set(), end = performance.now() + ms; let n = 0;
    const step = () => { const d = g.getImageData(0, 0, c.width, c.height).data; let h = 0; for (let i = 0; i < d.length; i += 16) h = (h * 31 + d[i] + d[i + 3]) >>> 0; seen.add(h); n++; performance.now() < end ? requestAnimationFrame(step) : done([seen.size, n]); };
    step();
  }), ms);

  const moving = Promise.all([watch(months, 2500), watch(regions, 2500), watch(share, 2500)]);
  await page.locator('[role=slider]').first().focus();
  await page.keyboard.press('ArrowLeft');
  const moved = (await moving).map(([n]) => n);
  check(moved.every(n => n > 15), `another year: the lines, the columns and the pie move: ${moved} different pictures`);
  await sleep(800);
  if (pictures) await page.screenshot({ path: join(pictures, 'year.png') });

  const box = await regions.locator('canvas').boundingBox();
  await page.mouse.click(box.x + box.width * 0.42, box.y + box.height * 0.8);
  check(await until(async () => (await page.getByText(/the best month was/).count()) === 1), 'a click on a column runs the Python function');
  console.log('     ' + await page.getByText(/the best month was/).textContent());

  await page.mouse.move(5, 1200);
  await page.locator('[data-baseweb=tag] [role=presentation], [data-baseweb=tag] svg').nth(1).click();
  await sleep(1800);
  if (pictures) await page.screenshot({ path: join(pictures, 'region.png') });

  const [l, frame] = await watch(live, 3000);
  check(l > 30, `real time: ${l} different pictures in 3 s, of ${frame} frames`);
  check((await Promise.all((await frames()).map(f => f.evaluate(() => window.sameChart)))).every(Boolean), 'no chart was made again by Streamlit');
  check(!logs.length, `no errors ${[...new Set(logs)].join(' | ')}`);
  await page.reload();
  check(await until(all), `the page loaded again: 4 charts, ${wasm.length} download(s) in total`);
} catch (e) { check(false, e.message); } finally {
  await browser.close();
  server.kill('SIGTERM');
}
console.log(failed ? `${failed} failed` : 'all ok');
process.exit(failed ? 1 : 0);
