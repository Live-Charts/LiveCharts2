// The sample's function: each click makes the circle bigger or smaller.
let isBig = false;

export const functions = {
  onPressed({ chart }) {
    isBig = !isBig;
    const size = isBig ? 140 : 40;
    const circle = chart.get('circle').element;
    circle.width = size;
    circle.height = size;
    circle.translateTransform = [-size / 2, -size / 2];
  },
};
