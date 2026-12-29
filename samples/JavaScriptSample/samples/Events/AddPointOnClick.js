// The sample's function (ViewModelsSamples/Events/AddPointOnClick/ViewModel.cs): a click adds a point where the pointer is.
export const functions = {
  onPressed({ chart, pointerPosition }) {
    const { x, y } = chart.scalePixelsToData(pointerPosition);
    chart.get('points').values.add([x, y]);
  },
};
