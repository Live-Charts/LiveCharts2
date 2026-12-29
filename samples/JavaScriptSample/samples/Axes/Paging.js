// The sample's data and buttons (ViewModelsSamples/Axes/Paging/ViewModel.cs): 100 columns made of a random trend,
// shown 10 at a time by setting the X axis limits; "Clear" shows them all again.
export default function ({ chart, button, random }) {
  let trend = 100;
  const values = [];
  for (let i = 0; i < 100; i++) values.push((trend += random(-30, 50)));
  chart.get('values').values = values;

  const axis = chart.get('x');
  const page = (min, max) => {
    axis.minLimit = min;
    axis.maxLimit = max;
  };
  button('Page 1', () => page(-0.5, 10.5));
  button('Page 2', () => page(9.5, 20.5));
  button('Page 3', () => page(19.5, 30.5));
  button('Clear', () => page(null, null));
}
