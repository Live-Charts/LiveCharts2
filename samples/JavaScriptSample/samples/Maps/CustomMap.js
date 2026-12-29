// The map is a GeoJSON file, the page loads it and puts it in the chart.
export async function prepare(chart) {
  const response = await fetch('samples/Maps/assets/mexico-states.geojson');
  chart.activeMap = { type: 'geoJson', data: await response.json() };
}
