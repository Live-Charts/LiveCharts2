// The sample's functions (ViewModelsSamples/Events/Tutorial/ViewModel.cs): a click paints a column, another click removes
// the color; the column under the pointer has a border.
const active = new Set();

export const functions = {
  onPressed({ chart, pointerPosition }) {
    for (const point of chart.getPointsAt(pointerPosition)) {
      const key = `${point.series.id} ${point.index}`;
      if (active.has(key)) {
        active.delete(key);
        point.visual.fill = null; // the color of the series again
      } else {
        active.add(key);
        point.visual.fill = '#ffff00';
      }
    }
  },
  onHoveredPointsChanged({ newPoints, oldPoints }) {
    for (const point of newPoints) point.visual.stroke = { type: 'solid', color: '#000000', strokeThickness: 3 };
    for (const point of oldPoints) point.visual.stroke = null;
  },
};
