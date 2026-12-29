// The place of each point: its logarithm, because the axis shows 10, 100, 1000... at the same distance
// (ViewModelsSamples/Axes/Logarithmic/ViewModel.cs).
export const functions = {
  logPoint(value, index) {
    return { x: index + 1, y: Math.log10(value) };
  },
};
