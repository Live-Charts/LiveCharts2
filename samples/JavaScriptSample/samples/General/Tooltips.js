// The sample's drop-down: where the tooltip goes.
export default function ({ chart, select }) {
  const positions = ['hidden', 'top', 'bottom', 'right', 'left', 'center'];
  select('Tooltip position', positions, 'top', value => {
    chart.get('chart').tooltipPosition = value;
  });
}
