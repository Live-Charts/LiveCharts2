// The sample's buttons (the views' code-behind: CoreChart.RotateTo): the globe turns to a region, animated.
export default function ({ chart, button }) {
  const regions = [
    ['Americas', -95, 35],
    ['Europe', 15, 50],
    ['Asia', 100, 35],
    ['Africa', 20, 5],
    ['Oceania', 135, -25],
  ];
  for (const [name, longitude, latitude] of regions)
    button(name, () => chart.rotateTo(longitude, latitude));
}
