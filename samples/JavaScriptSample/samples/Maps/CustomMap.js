// The map is a GeoJSON file, the page loads it and puts it in the chart.
export async function prepare(chart) {
  const response = await fetch(new URL('./assets/mexico-states.geojson', import.meta.url));
  chart.activeMap = { type: 'geoJson', data: await response.json() };
}
