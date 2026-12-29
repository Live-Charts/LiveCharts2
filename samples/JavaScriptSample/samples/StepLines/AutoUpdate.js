// The sample's buttons (ViewModelsSamples/StepLines/AutoUpdate/ViewModel.cs): they add, change and remove items and series. "chart" is the
// "id" of the chart in the JSON, and "series" and "values" have the methods of the C# collections.
export default function ({ chart, button, random }) {
  const { series } = chart.get('chart');

  button('Add item', () => series[0].values.add(random(0, 10)));

  button('Replace item', () => {
    const { values } = series[0];
    values[random(0, values.length - 1)] = random(1, 10);
  });

  button('Remove item', () => {
    const { values } = series[0];
    if (values.length > 1) values.removeAt(0);
  });

  button('Add Series', () => series.add({
    type: 'stepLine',
    name: `User #${series.length}`,
    modelType: 'observableValue',
    values: [random(0, 10), random(0, 10), random(0, 10)],
  }));

  button('Remove Series', () => {
    if (series.length > 1) series.removeAt(series.length - 1);
  });
}
