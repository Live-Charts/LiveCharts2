// The color of each column (ViewModelsSamples/General/MapPoints/ViewModel.cs). The chart calls this function each time it
// measures a point; "point.visual" is the shape of the point, with the same properties as in the JSON.
const colors = ['#ff0000', '#008000', '#0000ff', '#ffff00'];

export const functions = {
  onPointMeasured(point) {
    point.visual.fill = colors[point.index % colors.length];
  },
};
