// The sample's stream (ViewModelsSamples/General/RealTime/ViewModel.cs): every 100 ms a point is added at the current
// time (at most 250 are kept), and the X axis gets separators at 0, 5, ... 25 seconds ago. The labels ("now",
// "3s ago") are written by timeAgo, the function that the axis' dateFormatter names in the JSON.
export const functions = {
  timeAgo(date) {
    const seconds = (Date.now() - date) / 1000;
    return seconds < 1 ? 'now' : seconds.toFixed(0) + 's ago';
  },
};

export default function ({ chart, every, random }) {
  const axis = chart.get('x'), { values } = chart.get('values');
  values.clear();
  every(100, () => {
    const now = Date.now();
    values.add({ dateTime: new Date(now), value: random(0, 10) });
    if (values.length > 250) values.removeAt(0);
    axis.customSeparators = [-25, -20, -15, -10, -5, 0].map(s => new Date(now + s * 1000));
  });
}
