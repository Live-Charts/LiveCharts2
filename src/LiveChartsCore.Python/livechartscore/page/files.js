// Opens LiveCharts from its compressed files, when they have no address of their own: a notebook receives them from Python.

/** Reads a compressed file, its bytes or a stream. */
const unzip = content =>
  new Response((content instanceof ReadableStream ? content : new Blob([content]).stream()).pipeThrough(new DecompressionStream('gzip')));

/**
 * Gives an address to each file, and writes these addresses in the scripts that import other files.
 * @param files The content of each file, by its name. bridge.js is not compressed.
 * @returns The module of bridge.js.
 */
export async function openFiles(files) {
  const addresses = new Map();

  const getAddress = name => {
    if (!addresses.has(name)) addresses.set(name, createAddress(name));
    return addresses.get(name);
  };

  const createAddress = async name => {
    const content = name === 'bridge.js' ? new Response(files[name]) : unzip(files[name]);
    if (name.endsWith('.wasm')) return toAddress(await content.arrayBuffer(), 'application/wasm');
    if (!name.endsWith('.js')) return toAddress(await content.arrayBuffer(), 'application/json');

    let script = await content.text();
    for (const [text, other] of new Set([...script.matchAll(/'\.\/([\w.]+)'/g)]))
      if (Object.hasOwn(files, other)) script = script.replaceAll(text, `'${await getAddress(other)}'`);
    return toAddress(script, 'text/javascript');
  };

  return import(await getAddress('bridge.js'));
}

const toAddress = (content, type) => URL.createObjectURL(new Blob([content], { type }));
