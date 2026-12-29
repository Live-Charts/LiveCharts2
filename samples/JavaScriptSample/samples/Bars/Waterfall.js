// The tooltip of each step says where it starts, where it ends and the difference: "100 → 150 (+50)"
// (ViewModelsSamples/Bars/Waterfall/ViewModel.cs).
export const functions = {
  changeText(point) {
    const { low, high } = point.model;
    const sign = high >= low ? '+' : '−';
    return `${low} → ${high} (${sign}${Math.abs(high - low)})`;
  },
};
