// The sample's drop-down (ViewModelsSamples/General/Legends/ViewModel.cs): where the legend goes.
export default function ({ chart, select }) {
  const positions = ['hidden', 'top', 'bottom', 'right', 'left'];
  select('Legend position', positions, 'left', value => {
    chart.get('chart').legendPosition = value;
  });
}
