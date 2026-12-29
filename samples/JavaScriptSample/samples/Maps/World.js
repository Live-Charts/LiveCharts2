// The sample's timer (ViewModelsSamples/Maps/World/ViewModel.cs): after a second, every land takes a new random
// value every 500 ms.
export default function ({ chart, every, random }) {
  const names = ['bra', 'mex', 'usa', 'can', 'ind', 'deu', 'jpn', 'chn', 'rus', 'fra', 'esp', 'kor', 'zaf', 'are'];
  const series = chart.get('lands');
  every(500, () => {
    series.lands = names.map(name => ({ name, value: random(0, 20) }));
  }, 1000);
}
