// The sample's data (ViewModelsSamples/General/MultiThreading2/ViewModel.cs): 1,500 points of a random walk, then, after a
// second, 10 readers keep adding a point and dropping the oldest. A page has one thread, so the readers become one
// timer that adds 10 points (and drops 10) every 16 ms; the C# sample's point, updates from several threads, has no
// equivalent here.
export default function ({ chart, every, random }) {
  let current = 0;
  const start = [];
  for (let i = 0; i < 1500; i++) start.push((current += random(-9, 10)));
  const series = chart.get('values');
  series.values = start;

  every(16, () => {
    for (let i = 0; i < 10; i++) {
      series.values.add((current += random(-9, 10)));
      series.values.removeAt(0);
    }
  }, 1000);
}
