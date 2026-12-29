// The sample's buttons (ViewModelsSamples/Pies/AutoUpdate/ViewModel.cs): each slice is a series with one value. "Update Series"
// changes the value of every slice in place, so it animates.
export default function ({ chart, button, random }) {
  const { series } = chart.get('chart');

  button('Add series', () => {
    if (series.length < 15)
      series.add({ type: 'pie', name: `Slice #${series.length}`, modelType: 'observableValue', values: [random(2, 9)] });
  });

  button('Remove series', () => {
    if (series.length > 1) series.removeAt(series.length - 1);
  });

  button('Update Series', () => {
    for (const slice of series) slice.values[0].value = random(1, 10);
  });
}
