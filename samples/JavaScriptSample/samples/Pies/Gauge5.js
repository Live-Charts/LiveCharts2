// The sample's button: both gauges take a new random value.
export default function ({ chart, button, random }) {
  button('Change Value', () => {
    chart.get('north').gaugeValue = random(0, 100);
    chart.get('south').gaugeValue = random(0, 100);
  });
}
