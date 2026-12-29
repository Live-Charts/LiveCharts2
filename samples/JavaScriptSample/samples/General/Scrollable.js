// The sample's view model (ViewModelsSamples/General/Scrollable/ViewModel.cs): two charts show 500 points of a random
// trend; dragging on the bottom one moves the range of the top one, and zooming the top one moves the thumb.
const count = 500;
let isDown = false;
let axis, thumb;

function moveThumb(min, max) {
  thumb.xi = min;
  thumb.xj = max;
}

export const functions = {
  onUpdateStarted() {
    if (thumb) moveThumb(axis.minLimit ?? 0, axis.maxLimit ?? 100);
  },
  onPressed() {
    isDown = true;
  },
  onReleased() {
    isDown = false;
  },
  onPointerMove({ chart, pointerPosition }) {
    if (!isDown) return;
    const { x } = chart.scalePixelsToData(pointerPosition);
    const range = thumb.xj - thumb.xi;
    const min = Math.min(Math.max(x - range / 2, 0), count - 1 - range); // inside the data
    moveThumb(min, min + range);
    axis.minLimit = min;
    axis.maxLimit = min + range;
  },
};

export default function ({ charts: [main, scroll], random }) {
  let trend = 1000;
  const values = [];
  for (let i = 0; i < count; i++) values.push([i, (trend += random(-20, 20))]);
  main.get('values').values = values;
  scroll.get('scrollValues').values = values;

  axis = main.get('mainX');
  thumb = scroll.get('thumb');
}
