// The sample's buttons (ViewModelsSamples/Lines/Properties/ViewModel.cs): each one changes one property of the series,
// as the view model's bound properties do.
export default function ({ chart, button, random, randomColor }) {
  const line = chart.get('line'); // the "id" of the series

  button('new values', () => {
    let t = 0;
    const values = [];
    for (let i = 0; i < 10; i++) values.push((t += random(-5, 10)));
    line.values = values;
  });
  button('fill', () => { line.fill = randomColor(); });
  button('stroke', () => { line.stroke = randomColor(); });
  button('geo fill', () => { line.geometryFill = randomColor(); });
  button('geom stroke', () => { line.geometryStroke = randomColor(); });
  button('+ smooth', () => { line.lineSmoothness = Math.min(line.lineSmoothness + 0.1, 1); });
  button('- smooth', () => { line.lineSmoothness = Math.max(line.lineSmoothness - 0.1, 0); });
  button('+ size', () => { line.geometrySize = Math.min(line.geometrySize + 10, 60); });
  button('- size', () => { line.geometrySize = Math.max(line.geometrySize - 10, 0); });
}
