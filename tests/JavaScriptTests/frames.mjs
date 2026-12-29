// Writes the frames of the charts with the .wasm, SameFramesTests.cs does the same with .NET:
//
//   node frames.mjs <folder of the .wasm> <folder of the charts>
import { readFile, readdir } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const [wasm, charts] = process.argv.slice(2);

// the .wasm is loaded with fetch, it does not read files in Node.js
globalThis.fetch = async url => {
  const file = fileURLToPath(url);
  const type = file.endsWith('.wasm') ? 'application/wasm' : 'text/plain';
  return new Response(await readFile(file), { headers: { 'content-type': type } });
};

let error = null;

const page = {
  requestFrame() { },
  setError(message) { error = message; },
  // these charts have no functions
  findFunction: () => 0,
  call: () => null,
  callMapping: () => null,
  callEasing: (number, progress) => progress,
  // the same as TestTexts, in SameFramesTests.cs
  getDefaultFamily: () => 'Test',
  hasFamily: () => true,
  getMetrics: () => [1900, 500, 60, 1450],
  getAdvances: (family, weight, slant, text) =>
    Array.from(text, x => 200 + (x.codePointAt(0) % 7) * 20 + (weight > 400 ? 15 : 0)),
};

const { open } = await import(pathToFileURL(path.join(wasm, 'wasm.js')).href);
const { addWorldMap } = await import(pathToFileURL(path.join(wasm, 'maps.js')).href);
const lvc = await open(page);

const wait = ms => new Promise(resolve => setTimeout(resolve, ms));

// the last frame, when nothing moves
async function getLastFrame(chart) {
  let last = null;

  for (let quiet = 0; quiet < 25; quiet++) {
    const frame = lvc.GetFrame(chart);
    if (frame) [last, quiet] = [frame, 0];
    await wait(20);
  }

  // the bytes of the numbers, a JSON can not have an infinite one
  return last ? Buffer.from(last.buffer, last.byteOffset, last.byteLength).toString('base64') : '';
}

async function getFrames(file) {
  const json = JSON.parse(await readFile(path.join(charts, file), 'utf8'));
  const chart = lvc.Load(JSON.stringify(await addWorldMap(json)));
  if (chart === 0) return { error };

  lvc.Resize(chart, 600, 400);
  const loaded = await getLastFrame(chart);

  lvc.PointerMove(chart, 200, 200);
  const hovered = await getLastFrame(chart);

  lvc.Unload(chart);
  return { frames: [loaded, hovered] };
}

const files = (await readdir(charts)).filter(x => x.endsWith('.json'));
const results = await Promise.all(files.map(async file => [path.parse(file).name, await getFrames(file)]));

process.stdout.write(JSON.stringify(Object.fromEntries(results)), () => process.exit(0));
