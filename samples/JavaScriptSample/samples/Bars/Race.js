// The sample's race (ViewModelsSamples/Bars/Race/ViewModel.cs): after a second, every 100 ms each pilot gains a random
// 0-99 points and the rows are sorted again. The series is keyed by name ("key": "name" in the JSON), so a pilot
// keeps its bar and its color while the bars slide to their new places.
// Each bar has the color of its pilot. The chart calls this function each time it measures a point; point.model is the
// object of the point in "values".
export const functions = {
  onPointMeasured(point) {
    point.visual.fill = point.model.color;
  },
};

export default function ({ chart, every, random }) {
  const race = chart.get('race');
  const pilots = [
    { name: 'Tsunoda', value: 500, color: '#2196f3' },
    { name: 'Sainz', value: 450, color: '#f44336' },
    { name: 'Riccardo', value: 520, color: '#8bc34a' },
    { name: 'Bottas', value: 550, color: '#00bcd4' },
    { name: 'Perez', value: 660, color: '#3f51b5' },
    { name: 'Verstapen', value: 920, color: '#ffc107' },
    { name: 'Hamilton', value: 1000, color: '#009688' },
  ];
  every(100, () => {
    for (const p of pilots) p.value += random(0, 100);
    pilots.sort((a, b) => a.value - b.value);
    race.values = pilots;
  }, 1000);
}
