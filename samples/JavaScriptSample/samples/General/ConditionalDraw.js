// The sample's timer (ViewModelsSamples/General/ConditionalDraw/ViewModel.cs): every 3 seconds each column takes a
// new random value in place; the columns above 5 are in the "Danger" states, whose colors
// are in the JSON.
export const functions = {
  // the chart calls it each time it measures a point: it turns the states of its shape and its label on or off
  onPointMeasured(point) {
    if (point.value > 5) {
      point.visual.setState('Danger');
      point.label.setState('LabelDanger');
    } else {
      point.visual.clearState('Danger');
      point.label.clearState('LabelDanger');
    }
  },
};

export default function ({ chart, every, random }) {
  const { values } = chart.get('values');
  every(3000, () => {
    for (const item of values) item.value = random(0, 10);
  });
}
