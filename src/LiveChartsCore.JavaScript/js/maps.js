// The world map is not in the .wasm, a page only downloads it when it has a map.
let world = null; // a promise, one for all the charts

/** Gives the map of the world to a map that does not have one, as in the other platforms. */
export async function addWorldMap(chart) {
  if (chart?.chart !== 'map' || chart.activeMap) return chart;

  world ??= download(new URL('./world.geojson', import.meta.url));
  try {
    return { ...chart, activeMap: { type: 'geoJson', data: await world } };
  } catch (error) {
    world = null; // the next chart tries again
    throw error;
  }
}

async function download(url) {
  const response = await fetch(url);
  if (!response.ok) throw new Error(`the world map was not found, ${url} (${response.status})`);
  return response.json();
}
