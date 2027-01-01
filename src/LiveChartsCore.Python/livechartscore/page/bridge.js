// What a chart of Python has in the page. The notebook and Streamlit use it, each one has its own way to send messages.
import { toJson } from './dates.js';
import { JsonChart } from './livecharts.js';

export { SharedAxes } from './livecharts.js';

/**
 * Loads a chart, the functions that its JSON names are in Python.
 * @param send Sends an event to Python: its function, and what the function receives.
 */
export function loadChart(canvas, json, names, send) {
  const functions = names.map(name => [name, argument => send(name, JSON.parse(toJson(toMessage(argument, canvas))))]);
  return JsonChart.load(canvas, json, Object.fromEntries(functions));
}

// Python can not read the objects of the page, so it gets a copy of what they have
function toMessage(argument, canvas) {
  if (Array.isArray(argument)) return argument.map(copyPoint);

  const { chart, ...message } = argument;
  for (const name of ['newPoints', 'oldPoints']) if (message[name]) message[name] = message[name].map(copyPoint);
  for (const name of ['visualElement', 'closestToPointerVisualElement']) if (message[name]) message[name] = message[name].id;
  if (message.visualElements) message.visualElements = message.visualElements.map(x => x.id);

  return { ...message, scale: getScale(chart, canvas) };
}

const copyPoint = ({ value, index, model, series }) =>
  ({ value, index, model, series: series && { id: series.id, name: series.name } });

// the values of the axes in two corners, for scalePixelsToData; a pie has no axes
function getScale(chart, { clientWidth: width, clientHeight: height }) {
  try {
    const start = chart.scalePixelsToData({ x: 0, y: 0 }), end = chart.scalePixelsToData({ x: width, y: height });
    return { size: [width, height], data: [start.x, start.y, end.x, end.y] };
  } catch {
    return null;
  }
}
