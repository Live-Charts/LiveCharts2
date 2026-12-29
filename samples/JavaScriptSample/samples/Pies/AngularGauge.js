// The sample's button (ViewModelsSamples/Pies/AngularGauge/ViewModel.cs): the needle moves to a new random value.
export default function ({ chart, button, random }) {
  const needle = chart.get('needle');
  button('Change value', () => { needle.value = random(0, 100); });
}
