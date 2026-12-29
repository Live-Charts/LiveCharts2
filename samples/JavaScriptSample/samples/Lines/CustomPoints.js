// Each point turns to its own angle (ViewModelsSamples/Lines/CustomPoints/ViewModel.cs). The chart calls this function
// each time it measures a point; point.model is the object of the point in "values".
export const functions = {
  onPointMeasured(point) {
    point.visual.rotateTransform = point.model.rotation;
  },
};
