// The sample's data (ViewModelsSamples/Axes/Shared/ViewModel.cs): two random walks, 100 and 50 points. The two X axes
// are shared, zoom one chart and the other follows.
import { SharedAxes } from '../../../../src/LiveChartsCore.JavaScript/out/browser/livecharts.js';

export default function ({ charts: [first, second], random }) {
  const fetch = length => {
    let t = 0;
    const values = [];
    for (let i = 0; i < length; i++) values.push((t += random(-90, 100)));
    return values;
  };
  first.get('values1').values = fetch(100);
  second.get('values2').values = fetch(50);

  SharedAxes.set(first.get('x1'), second.get('x2'));
}
