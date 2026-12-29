// The sample's buttons (ViewModelsSamples/General/Visibility/ViewModel.cs): each one shows or hides a series.
export default function ({ chart, button }) {
  ['s0', 's1', 's2'].forEach((id, i) => {
    const series = chart.get(id);
    button(`toggle ${i + 1}`, () => { series.isVisible = !series.isVisible; });
  });
}
