// The sample's buttons (ViewModelsSamples/Axes/ColorsAndPosition/ViewModel.cs): both axes move to the other side of
// the chart, or take a new random color for their labels and separators.
export default function ({ chart, button, randomColor }) {
  const axes = [chart.get('x'), chart.get('y')];

  button('Toggle position', () => {
    for (const axis of axes) axis.position = axis.position === 'end' ? 'start' : 'end';
  });

  button('Set new color', () => {
    const color = randomColor();
    for (const axis of axes) {
      axis.labelsPaint = color;
      axis.separatorsPaint = color;
    }
  });
}
