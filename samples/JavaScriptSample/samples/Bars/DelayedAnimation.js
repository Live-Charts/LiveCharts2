// Each column starts later than the previous one (ViewModelsSamples/Bars/DelayedAnimation/ViewModel.cs). The animation of
// a point can use any function: it receives the time, from 0 to 1, and returns the progress, where 0 is the start and 1
// the end of the movement.
const count = 41; // the columns of each series

export const functions = {
  onPointMeasured(point) {
    const delay = point.index / count;
    point.visual.setTransition({
      duration: 3000,
      easing: time => (time <= delay ? 0 : elasticOut((time - delay) / (1 - delay))),
    });
  },
};

// it passes the end and comes back, like a spring
function elasticOut(time) {
  const amplitude = 1.5, period = 0.6 / (2 * Math.PI);
  const start = Math.asin(1 / amplitude) * period;
  return 1 - amplitude * 2 ** (-10 * time) * Math.sin((time + start) / period);
}
