// Streamlit runs all the script again when something changes, and gives the complete JSON. This finds what is different from the one
// before, as the operations of the JSON, so the chart moves to the new values.

const isSame = (a, b) => a === b || JSON.stringify(a) === JSON.stringify(b);
const isObject = x => x !== null && typeof x === 'object' && !Array.isArray(x);

/** Gives an id to each series: a series is the same one when its id, or its name, is the same. */
export function addIds(json) {
  const used = new Set();
  const series = json.series?.map((item, i) => {
    let id = item.id ?? item.name ?? `series ${i}`;
    while (used.has(id)) id = `${id} ${i}`;
    used.add(id);
    return { ...item, id };
  });

  return series ? { ...json, series } : json;
}

/** Gets the operations from a JSON to another, both with ids, or null when the chart must be loaded again. */
export function getChanges(from, to) {
  if (from.chart !== to.chart || !from.series !== !to.series) return null;

  const operations = [];
  if (from.series && !addSeries(from.series, to.series, operations)) return null;
  addProperties(undefined, from, to, '', operations, ['series']);
  return operations;
}

function addSeries(from, to, operations) {
  const before = new Map(from.map(x => [x.id, x])), after = new Map(to.map(x => [x.id, x]));

  // another order, or another type
  const stay = to.filter(x => before.has(x.id));
  if (!isSame(from.filter(x => after.has(x.id)).map(x => x.id), stay.map(x => x.id))) return false;
  if (stay.some(x => before.get(x.id).type !== x.type)) return false;

  for (let index = from.length - 1; index >= 0; index--)
    if (!after.has(from[index].id)) operations.push({ op: 'removeAt', path: 'series', index });

  to.forEach((item, index) => {
    const old = before.get(item.id);
    if (!old) {
      operations.push({ op: 'insert', path: 'series', index, value: item });
      return;
    }

    if (!isSame(old.values, item.values)) addValues(item.id, old.values, item.values, operations);
    addProperties(item.id, old, item, '', operations, ['values']);
  });

  return true;
}

// in real time the old values go out at the start and the new ones come at the end, only those change
function addValues(target, from, to, operations) {
  if (Array.isArray(from) && Array.isArray(to)) {
    for (let gone = 0; gone <= from.length / 2 && gone < from.length; gone++) {
      const kept = from.length - gone;
      if (kept > to.length || !isSame(from[gone], to[0]) || !isSame(from.slice(gone), to.slice(0, kept))) continue;

      for (const value of to.slice(kept)) operations.push({ op: 'add', target, path: 'values', value });
      for (let i = 0; i < gone; i++) operations.push({ op: 'removeAt', target, path: 'values', index: 0 });
      return;
    }
  }

  operations.push({ op: 'set', target, path: 'values', value: to ?? [] });
}

function addProperties(target, from, to, path, operations, except = []) {
  for (const name of new Set([...Object.keys(from), ...Object.keys(to)])) {
    const a = from[name], b = to[name];
    if (except.includes(name) || isSame(a, b)) continue;

    // the axes, the sections: the same objects with other properties
    const isList = Array.isArray(a) && Array.isArray(b) && a.length === b.length &&
      a.every((x, i) => isObject(x) && isObject(b[i]) && x.type === b[i].type);

    if (isList) a.forEach((x, i) => addProperties(target, x, b[i], `${path}${name}[${i}].`, operations));
    else operations.push({ op: 'set', target, path: path + name, value: b ?? null });
  }
}
