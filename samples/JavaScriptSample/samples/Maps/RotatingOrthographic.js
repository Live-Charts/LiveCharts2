// The sample's loop (ViewModelsSamples/Maps/RotatingOrthographic/ViewModel.cs): while the chart is shown, the globe
// turns to North America, then to Asia, then back, every 5 seconds (an animated rotateTo).
export default function ({ chart, every }) {
  const path = [[-95, 35], [100, 35]];
  let i = 0;
  const rotate = () => {
    chart.rotateTo(...path[i]);
    i = (i + 1) % path.length;
  };
  rotate();
  every(5000, rotate);
}
