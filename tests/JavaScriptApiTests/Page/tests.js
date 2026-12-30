// The tests of the API, in a real page. ApiTests.cs opens it and shows the results, there is one test there for each name here.
import { JsonChart, SharedAxes, getCulture } from './livecharts.js';

// ---- what the charts draw

const texts = new WeakMap(); // canvas -> the texts that it has drawn, with their colors
const { fillText } = CanvasRenderingContext2D.prototype;
CanvasRenderingContext2D.prototype.fillText = function (text, ...args) {
  if (!texts.has(this.canvas)) texts.set(this.canvas, new Map());
  texts.get(this.canvas).set(text, this.fillStyle);
  return fillText.call(this, text, ...args);
};

const errors = []; // the ones of the functions
console.error = (...args) => errors.push(args.join(' '));

// ---- helpers

const wait = milliseconds => new Promise(resolve => setTimeout(resolve, milliseconds));

async function until(condition, what = condition) {
  for (let i = 0; i < 400; i++) {
    if (await condition()) return;
    await wait(20);
  }
  throw new Error(`it did not happen: ${what}`);
}

function equal(actual, expected, what = 'the result') {
  const [a, b] = [JSON.stringify(actual), JSON.stringify(expected)];
  if (a !== b) throw new Error(`${what} is ${a}, and it must be ${b}`);
}

function close(actual, expected, limit, what) {
  if (!(Math.abs(actual - expected) <= limit)) throw new Error(`${what} is ${actual}, and it must be ${expected}`);
}

async function fails(action, message) {
  try {
    await action();
  } catch (error) {
    if (!error.message.includes(message)) throw new Error(`the error is "${error.message}", and it must have "${message}"`);
    return;
  }
  throw new Error(`there is no error, it must be "${message}"`);
}

async function load(json, functions) {
  const canvas = document.createElement('canvas');
  canvas.style.cssText = 'display: block; width: 600px; height: 400px';
  document.body.append(canvas);

  const chart = await JsonChart.load(canvas, { animationsSpeed: '00:00:00', ...json }, functions);
  return {
    chart, canvas,
    draws: text => until(() => texts.get(canvas)?.has(text), `the text "${text}"`),
    colorOf: text => texts.get(canvas).get(text)
  };
}

function colorAt(canvas, { x, y }) {
  const [r, g, b] = canvas.getContext('2d').getImageData(x * devicePixelRatio, y * devicePixelRatio, 1, 1).data;
  return `${r},${g},${b}`;
}

function send(canvas, type, { x, y }, options) {
  const { left, top } = canvas.getBoundingClientRect();
  canvas.setPointerCapture = () => { }; // the pointer of a test does not exist
  canvas.dispatchEvent(new PointerEvent(type, { clientX: left + x, clientY: top + y, pointerId: 1, pointerType: 'mouse', ...options }));
}

const RED = '255,0,0', GREEN = '0,255,0', BLUE = '0,0,255';
const columns = { type: 'column', id: 's', values: [2, 8, 4], fill: '#0000ff', padding: 0, maxBarWidth: 1000 };
const y = { id: 'y', minLimit: 0, maxLimit: 10 };

/** A place inside of a column. */
const column = (chart, index) => chart.scaleDataToPixels({ x: index, y: 1 });

const isReady = chart => until(() => pointsAt(chart, { x: 1, y: 1 }).length === 1, 'the chart is measured');

/** The points in some values of the axes, none before the chart is drawn. */
function pointsAt(chart, data, strategy) {
  try {
    return chart.getPointsAt(chart.scaleDataToPixels(data), strategy);
  } catch (error) {
    if (error.message.includes('the chart is not drawn yet')) return [];
    throw error;
  }
}

// ---- tests

export const tests = {
  async 'a chart is drawn in the canvas, with the pixels of the screen'() {
    const { chart, canvas } = await load({ series: [columns], yAxes: [y] });
    await isReady(chart);
    await until(() => canvas.width === 600 * devicePixelRatio && canvas.height === 400 * devicePixelRatio);
    await until(() => colorAt(canvas, column(chart, 1)) === BLUE);
  },

  async 'a chart follows the size of its canvas'() {
    const { chart, canvas } = await load({ series: [columns], yAxes: [y] });
    await isReady(chart);
    canvas.style.width = '300px';
    await until(() => canvas.width === 300 * devicePixelRatio && column(chart, 2).x < 300);
    await until(() => colorAt(canvas, column(chart, 1)) === BLUE);
  },

  async 'a JSON can be a text, and a chart can have no canvas'() {
    const chart = await JsonChart.load(null, '{ "series": [{ "id": "s", "type": "line", "values": [1, 2] }] }');
    equal(chart.get('s').values[1], 2);
  },

  async 'the errors say what is wrong'() {
    await fails(() => load({ series: [{ type: 'colum' }] }), 'series[0]');
    await fails(() => load({ series: [{ ...columns, pointMeasured: '@paint' }] }), 'there is no "paint" in the functions of the chart');
    await fails(() => load({ series: [columns] }, { paint: 5 }), '"paint" is not a function');

    const { chart } = await load({ series: [columns] });
    await fails(() => chart.get('other'), 'other');
    await fails(() => chart.get('s').colour, 'colour');
    await fails(() => { chart.get('s').isVisible = 5; }, 'isVisible');
    await fails(() => { chart.get('s').pointMeasured = () => { }; }, '"@myFunction"');
    equal(chart.get('s').isVisible, true, 'after the errors, isVisible');
  },

  async 'a property of the chart in the wrong object is an error'() {
    const { chart } = await load({ series: [columns] });
    await fails(() => { chart.series = []; }, 'chart.view.series');
    equal(chart.view.series.length, 1);
  },

  async 'an unloaded chart does nothing'() {
    const { chart, canvas } = await load({ series: [columns] });
    const series = chart.get('s');
    chart.unload();
    chart.unload();
    await fails(() => chart.get('s'), 'the chart was unloaded');
    await fails(() => series.isVisible, 'the chart was unloaded');
    await fails(() => { series.isVisible = false; }, 'the chart was unloaded');
    send(canvas, 'pointermove', { x: 50, y: 50 });
    canvas.style.width = '200px';
    await wait(100);
  },

  async 'the world map is downloaded once'() {
    const map = { chart: 'map', series: [{ type: 'heatLand', lands: [{ name: 'mex', value: 1 }] }] };
    await Promise.all([load(map), load(map)]);
    await load(map);
    equal(performance.getEntriesByType('resource').filter(x => x.name.endsWith('world.geojson')).length, 1, 'the downloads');
  },

  async 'a labeler receives the number'() {
    const { draws } = await load(
      { series: [columns], yAxes: [{ ...y, labeler: '@money' }] },
      { money: value => `$${value.toFixed(1)}` });

    await draws('$10.0');
  },

  async 'a date is the hour of the user'() {
    const received = [];
    const [first, second] = [new Date(2026, 5, 1, 18), new Date(2026, 5, 2, 18)];
    const { chart, draws } = await load({
      xAxes: [{ type: 'dateTimeAxis', id: 'x', interval: '1.00:00:00', dateFormatter: '@day' }],
      yAxes: [y],
      series: [{ type: 'column', modelType: 'dateTimePoint', id: 's', values: [{ dateTime: first, value: 5 }, { dateTime: second, value: 6 }] }]
    }, { day: date => (received.push(date), `day${date.getDate()}`) });

    await draws('day2');
    equal(received.every(x => x instanceof Date), true, 'what the function receives is a Date');
    equal(chart.get('s').values[0].dateTime, first, 'the date of the item');

    const place = chart.scaleDataToPixels({ x: first, y: 1 });
    close(chart.scalePixelsToData(place).x.getTime(), first.getTime(), 1000, 'the date in its place');

    const axis = chart.get('x');
    axis.minLimit = new Date(2026, 4, 30, 7, 15);
    equal(axis.minLimit, new Date(2026, 4, 30, 7, 15), 'minLimit');
  },

  async 'a mapping receives the object and its index'() {
    const { chart } = await load({
      series: [{
        type: 'line', id: 's', mapping: '@map',
        values: [{ city: 'a', people: 5, day: new Date(2026, 0, 2) }, { city: 'b', people: null }, { city: 'c', people: 7 }]
      }],
      yAxes: [y]
    }, { map: (city, index) => city.people === null ? null : { x: index * 10, y: city.people + 1 } });

    let points = [];
    await until(() => (points = pointsAt(chart, { x: 20, y: 8 }, 'compareAll')).length === 1);
    equal(points[0], { value: 8, index: 2, model: { city: 'c', people: 7 } });
    equal(chart.get('s').values[0].day, new Date(2026, 0, 2), 'the date of the object');
  },

  async 'a mapping can return dates and financial points'() {
    const [first, second] = [new Date(2026, 0, 2), new Date(2026, 0, 3)];
    const { chart } = await load({
      xAxes: [{ type: 'dateTimeAxis', interval: '1.00:00:00' }],
      series: [{ type: 'candlesticks', mapping: '@map', values: [{ day: first, prices: [9, 5, 7, 3] }, { day: second, prices: [9, 5, 7, 3] }] }]
    }, { map: ({ day, prices: [high, open, close, low] }) => ({ x: day, high, open, close, low }) });

    await until(() => pointsAt(chart, { x: second, y: 6 })[0]?.index === 1);
  },

  async 'pointMeasured paints a point'() {
    const { chart, canvas } = await load(
      { series: [{ ...columns, pointMeasured: '@paint' }], yAxes: [y] },
      { paint: point => { point.visual.fill = point.value > 5 ? '#ff0000' : null; } });

    await isReady(chart);
    await until(() => colorAt(canvas, column(chart, 1)) === RED);
    equal(colorAt(canvas, column(chart, 0)), BLUE);

    const { visual } = chart.getPointsAt(column(chart, 1))[0];
    equal(visual.fill.color, '#ff0000');
    close(visual.width, column(chart, 1).x - column(chart, 0).x, 5, 'the width');
  },

  async 'a point has its values, its series and its label'() {
    let last;
    await load({
      series: [{ ...columns, name: 'Ana', dataLabelsPaint: '#000', dataLabelsFormatter: '@text', pointMeasured: '@measured' }]
    }, { text: point => `<${point.value}>`, measured: point => { last = point; } });

    await until(() => last?.index === 2 && last.label);
    equal([last.value, last.index, last.model, last.series.name, last.label.text], [4, 2, 4, 'Ana', '<4>']);
  },

  async 'a function turns on a visual state'() {
    const { chart, canvas } = await load(
      { series: [{ ...columns, visualStates: { Danger: { set: { fill: '#ff0000' } } } }], yAxes: [y] });
    await isReady(chart);

    const { visual } = chart.getPointsAt(column(chart, 1))[0];
    visual.setState('Danger');
    await until(() => colorAt(canvas, column(chart, 1)) === RED);
    visual.clearState('Danger');
    await until(() => colorAt(canvas, column(chart, 1)) === BLUE);
    await fails(() => visual.setState('Other'), 'Other');
  },

  async 'setTransition uses an easing of LiveCharts, or a function'() {
    const { chart } = await load({ series: [columns], yAxes: [y] });
    await isReady(chart);

    const { visual } = chart.getPointsAt(column(chart, 1))[0];
    const { height } = visual;
    const calls = [];
    visual.setTransition({ duration: 200, easing: progress => (calls.push(progress), progress) }, 'height');
    visual.height = 10;
    await until(() => calls.length > 2 && visual.height === 10);

    visual.setTransition({ duration: 50, easing: 'bounceOut' });
    visual.height = height;
    await until(() => visual.height === height);

    visual.setTransition(null);
    await fails(() => visual.setTransition({ duration: 50, easing: 'bounce' }), 'bounce');
    await fails(() => visual.setTransition({ duration: 50 }, 'other'), 'other');
  },

  async 'easingFunction can be a function'() {
    let calls = 0;
    await load(
      { series: [{ ...columns, animationsSpeed: '00:00:00.2', easingFunction: '@easing' }] },
      { easing: progress => (calls++, progress) });

    await until(() => calls > 3);
  },

  async 'the events of the pointer'() {
    const last = {};
    const names = ['pointerPressed', 'pointerMove', 'pointerReleased', 'dataPointerDown', 'hoveredPointsChanged', 'updateStarted'];
    const { chart, canvas } = await load(
      { series: [columns], yAxes: [y], ...Object.fromEntries(names.map(name => [name, `@${name}`])) },
      Object.fromEntries(names.map(name => [name, args => { last[name] = args; }])));
    await isReady(chart);
    equal(last.updateStarted.chart === chart, true, 'the chart');

    send(canvas, 'pointermove', column(chart, 1));
    await until(() => last.hoveredPointsChanged);
    equal(last.hoveredPointsChanged.newPoints.map(point => point.index), [1], 'newPoints');

    const place = column(chart, 2);
    send(canvas, 'pointermove', place);
    await until(() => last.hoveredPointsChanged.oldPoints.length === 1);
    equal(last.hoveredPointsChanged.newPoints[0].index, 2);
    equal(last.hoveredPointsChanged.oldPoints[0].index, 1);
    close(last.pointerMove.pointerPosition.y, place.y, 1, 'y');

    send(canvas, 'pointerdown', place);
    send(canvas, 'pointerup', place);
    await until(() => last.dataPointerDown && last.pointerReleased);
    equal(last.dataPointerDown[0].value, 4, 'the point');
    close(last.pointerPressed.pointerPosition.x, place.x, 1, 'x');
    equal(last.pointerPressed.chart === chart, true, 'the chart');
  },

  async 'an event can change the chart'() {
    const { chart, canvas } = await load({ series: [columns], yAxes: [y], pointerPressed: '@add' }, {
      add: ({ chart, pointerPosition }) => chart.get('s').values.add(Math.round(chart.scalePixelsToData(pointerPosition).y))
    });
    await isReady(chart);

    send(canvas, 'pointerdown', chart.scaleDataToPixels({ x: 1, y: 7 }));
    equal([...chart.get('s').values], [2, 8, 4, 7]);
  },

  async 'a visual has its own click'() {
    const clicks = [];
    const { chart, canvas } = await load({
      series: [columns], visualElementsPointerDown: '@click',
      visualElements: [{
        type: 'visual', id: 'v', x: 100, y: 50, pointerDown: '@click',
        element: { type: 'rectangleGeometry', width: 100, height: 50, fill: '#00ff00' }
      }]
    }, { click: args => { clicks.push(args); } });

    await until(() => colorAt(canvas, { x: 150, y: 75 }) === GREEN);
    send(canvas, 'pointerdown', { x: 150, y: 75 });
    await until(() => clicks.length === 2);

    const one = clicks.find(args => args.visualElement), all = clicks.find(args => args.visualElements);
    equal(one.pointerLocation, { x: 150, y: 75 });
    equal([one.visualElement.x, all.visualElements.length, all.closestToPointerVisualElement.x], [100, 1, 100]);
    equal(one.chart === chart, true, 'the chart');
  },

  async 'the functions of a tooltip can use the chart'() {
    const { chart, canvas, draws, colorOf } = await load({
      series: [{ ...columns, name: 'Ana' }], yAxes: [y],
      tooltip: {
        content: { type: 'stackLayout', orientation: 'vertical', children: [{ type: 'labelGeometry', text: '@total', paint: '#000' }, { type: 'items' }] },
        itemTemplate: { type: 'labelGeometry', text: '@row', paint: '@tone' }
      }
    }, {
      total: points => `total=${points.reduce((sum, point) => sum + point.value, 0)}`,
      row: point => `${chart.get('s').name}:${point.value}`,
      tone: point => point.value > 5 ? '#ff0000' : { type: 'solid', color: '#00ff00' }
    });
    await isReady(chart);

    send(canvas, 'pointermove', column(chart, 1));
    await draws('total=8');
    await draws('Ana:8');
    equal(colorOf('Ana:8'), '#ff0000');

    send(canvas, 'pointermove', column(chart, 2));
    await draws('Ana:4');
    equal(colorOf('Ana:4'), '#00ff00');
  },

  async 'a function that fails is printed once, and the chart is drawn'() {
    const { chart, canvas } = await load(
      { series: [{ ...columns, pointMeasured: '@broken' }], yAxes: [y] },
      { broken: point => point.visual.nothing });
    await isReady(chart);

    await until(() => colorAt(canvas, column(chart, 1)) === BLUE);
    equal(errors.filter(error => error.includes('"broken"')).length, 1, 'the number of errors');
  },

  async 'the properties are read and written'() {
    const { chart } = await load({ series: [columns], xAxes: [{ id: 'x' }], yAxes: [y] });
    const x = chart.get('x');
    x.minLimit = -0.5;
    x.labelsRotation = 45;
    x.labelsPaint = { type: 'solid', color: '#123456' };
    equal([x.minLimit, x.labelsRotation, x.labelsPaint.color, x.name], [-0.5, 45, '#123456', null]);
    x.minLimit = null;
    equal(x.minLimit, null);

    chart.view.tooltipPosition = 'hidden';
    equal([chart.view.tooltipPosition, chart.view.series[0].values[1]], ['hidden', 8]);
    equal(chart.apply([{ op: 'set', target: 'x', path: 'minLimit', value: 1 }, { op: 'get', target: 'x', path: 'minLimit' }]), 1);
  },

  async 'a list has the methods of C#, and it is read as an array'() {
    const { chart } = await load({ series: [columns], yAxes: [y] });
    const { values } = chart.get('s');
    values.add(5);
    values.insert(0, 1);
    values.removeAt(1);
    values[1] = 9;
    equal([values.length, [...values], values.map(value => value * 2), values.at(-1)], [4, [1, 9, 4, 5], [2, 18, 8, 10], 5]);
    equal(values[9] === undefined, true, 'an item that does not exist is undefined');
    await fails(() => values.push(1), 'use add');
    await fails(() => values.insert(50, 1), 'position 50');

    values.clear();
    equal(values.length, 0);
    values.add(3);
    equal([...chart.get('s').values], [3]);

    const { series } = chart.view;
    series.add({ type: 'line', id: 'l', values: [1, 2] });
    equal([series.length, chart.get('l').values[1]], [2, 2]);
    series.removeAt(0);
    await fails(() => chart.get('s'), '"s"');
  },

  async 'the objects of the data can change'() {
    const { chart } = await load({
      series: [
        { type: 'column', id: 's', modelType: 'observableValue', values: [1, 2] },
        { type: 'column', id: 'c', mapping: { y: 'model.people' }, values: [{ city: 'a', people: 5, tags: ['x'] }] }
      ]
    });

    const [first] = chart.get('s').values;
    first.value = 7;
    equal([first.value, chart.get('s').values[0].value], [7, 7]);

    const [city] = chart.get('c').values;
    equal(city, { city: 'a', people: 5, tags: ['x'] });
    city.people = 6;
    equal(chart.get('c').values[0].people, 6);
    await fails(() => { city.people = 'many'; }, 'people');
    await fails(() => city.tags.push('y'), '');
  },

  async 'the cultures are the ones of the browser'() {
    const { chart, draws } = await load({ culture: 'es-ES', series: [columns], yAxes: [{ ...y, labeler: '{value:N2}' }] });
    await draws('10,00');
    chart.view.culture = 'en-US';
    await draws('10.00');
    await fails(() => load({ culture: 'xx-nothing', series: [] }), 'xx-nothing');

    const [spanish, polish, hindi, arabic, greek] = ['es-ES', 'pl', 'hi-IN', 'ar-EG', 'el-GR'].map(getCulture);
    equal([spanish.months[2], spanish.days[0], spanish.group], ['marzo', 'domingo', '.']);
    equal([polish.months[2], polish.monthsWithDay[2]], ['marzec', 'marca']);
    equal([hindi.groupSizes, arabic.rightToLeft, spanish.rightToLeft], [[3, 2], true, false]);
    equal(greek.monthsWithDay[0], 'Ιανουαρίου');
  },

  async 'the events of a map'() {
    const last = {};
    const names = ['dataPointerDown', 'hoveredPointsChanged'];
    const square = {
      type: 'Feature', properties: { name: 'Square', shortName: 'sq', setOf: 'x' },
      geometry: { type: 'MultiPolygon', coordinates: [[[[-90, -45], [90, -45], [90, 45], [-90, 45], [-90, -45]]]] }
    };
    const { chart, canvas } = await load({
      chart: 'map', activeMap: { type: 'geoJson', data: { type: 'FeatureCollection', features: [square] } },
      ...Object.fromEntries(names.map(name => [name, `@${name}`]))
    }, Object.fromEntries(names.map(name => [name, args => {
      last[name] = name === 'dataPointerDown' ? args.map(point => point.model) : { ...args, name: args.newPoints[0]?.model.name };
    }])));

    const place = { x: 300, y: 200 };
    await until(() => chart.getPointsAt(place).length === 1, 'the map is drawn');

    send(canvas, 'pointermove', place);
    await until(() => last.hoveredPointsChanged);
    equal([last.hoveredPointsChanged.name, last.hoveredPointsChanged.oldPoints], ['square', []]);

    send(canvas, 'pointerdown', place);
    send(canvas, 'pointerup', place);
    await until(() => last.dataPointerDown);
    equal(last.dataPointerDown, [{ name: 'square', shortName: 'sq' }]);
    equal(last.hoveredPointsChanged.chart === chart, true, 'the chart');
  },

  async 'the functions of a sankey receive its nodes and its links'() {
    const links = [];
    const { canvas, draws } = await load({
      chart: 'sankey',
      series: [{
        type: 'sankey', dataLabelsPaint: '#000', labelMapper: '@text', nodeColorMapper: '@node', linkColorMapper: '@link',
        values: [{ name: 'Bills' }, { name: 'Needs' }], links: [{ source: 'Bills', target: 'Needs', weight: 320 }]
      }]
    }, {
      text: node => `<${node.name}>`,
      node: node => node.name === 'Bills' ? '#ff0000' : '#0000ff',
      link: link => { links.push(link); return '#00ff00'; }
    });

    await draws('<Bills>');
    await draws('<Needs>');
    equal(links[0], { source: { name: 'Bills' }, target: { name: 'Needs' }, weight: 320 });

    const colors = () => new Set(Array.from({ length: 600 }, (_, x) => colorAt(canvas, { x, y: 200 })));
    await until(() => colors().has(GREEN), 'the color of the link');
    equal([colors().has(RED), colors().has(BLUE)], [true, true], 'the colors of the nodes');
  },

  async 'a map rotates'() {
    const { chart } = await load({
      chart: 'map', mapProjection: 'orthographic', series: [{ type: 'heatLand', lands: [{ name: 'mex', value: 5 }] }]
    });
    chart.rotateTo(100, 20, 50);

    const { chart: other } = await load({ series: [columns] });
    await fails(() => other.rotateTo(1, 1), 'only a map can rotate');
  },

  async 'two charts share their axes'() {
    const json = { series: [columns], zoomMode: 'x', xAxes: [{ id: 'x' }], yAxes: [y] };
    const [a, b] = [await load(json), await load(json)];
    SharedAxes.set(a.chart.get('x'), b.chart.get('x'));
    await isReady(a.chart);
    await isReady(b.chart);

    const { left, top } = a.canvas.getBoundingClientRect();
    a.canvas.dispatchEvent(new WheelEvent('wheel', { clientX: left + 300, clientY: top + 200, deltaY: -100 }));
    await until(() => b.chart.get('x').minLimit !== null && b.chart.get('x').minLimit === a.chart.get('x').minLimit);
    await fails(() => SharedAxes.set(a.chart.get('s')), 'it is not an axis');
    await fails(() => SharedAxes.set('x'), 'it is not an object of a chart');
  },

  async 'the wheel scrolls the page when the zoom is off'() {
    // true when the chart used it, then the page does not scroll
    const isUsed = canvas => {
      const { left, top } = canvas.getBoundingClientRect();
      return !canvas.dispatchEvent(new WheelEvent('wheel', { clientX: left + 300, clientY: top + 200, deltaY: -100, cancelable: true }));
    };
    const lands = [{ type: 'heatLand', lands: [{ name: 'mex', value: 5 }] }];

    for (const [json, expected] of [
      [{ series: [columns] }, false],
      [{ series: [columns], zoomMode: 'panX' }, false],
      [{ series: [columns], zoomMode: 'zoomX' }, true],
      [{ chart: 'pie', series: [{ type: 'pie', values: [1] }] }, false],
      [{ chart: 'map', series: lands }, false],
      [{ chart: 'map', series: lands, interactionMode: 'pan' }, false],
      [{ chart: 'map', series: lands, interactionMode: 'both' }, true]
    ]) {
      const { chart, canvas } = await load(json);
      equal(isUsed(canvas), expected, `the wheel in ${JSON.stringify(json)}`);
      chart.unload();
    }

    // it can change later
    const { chart, canvas } = await load({ series: [columns] });
    chart.view.zoomMode = 'x';
    equal(isUsed(canvas), true, 'the wheel after a change');
  },

  async 'a finger scrolls the page when the zoom and the pan are off'() {
    // true when the chart used it, then the page does not scroll
    const isUsed = canvas => !canvas.dispatchEvent(new TouchEvent('touchmove', { cancelable: true }));
    const lands = [{ type: 'heatLand', lands: [{ name: 'mex', value: 5 }] }];

    for (const [json, expected] of [
      [{ series: [columns] }, false],
      [{ series: [columns], zoomMode: 'panX' }, true],
      [{ series: [columns], zoomMode: 'zoomY' }, true],
      [{ chart: 'pie', series: [{ type: 'pie', values: [1] }] }, false],
      [{ chart: 'map', series: lands }, false],
      [{ chart: 'map', series: lands, interactionMode: 'pan' }, true]
    ]) {
      const { chart, canvas } = await load(json);
      equal(isUsed(canvas), expected, `the finger in ${JSON.stringify(json)}`);
      equal(canvas.style.touchAction, 'pan-y pinch-zoom', 'touchAction');
      chart.unload();
    }

    // it can change later
    const { chart, canvas } = await load({ series: [columns] });
    chart.view.zoomMode = 'x';
    equal(isUsed(canvas), true, 'the finger after a change');
  },

  async 'two fingers zoom'() {
    const { chart, canvas } = await load({ series: [columns], zoomMode: 'x', xAxes: [{ id: 'x' }], yAxes: [y] });
    await isReady(chart);

    const touch = (type, pointerId, x) => send(canvas, type, { x, y: 200 }, { pointerId, pointerType: 'touch' });
    touch('pointerdown', 1, 250);
    touch('pointerdown', 2, 350);
    touch('pointermove', 2, 450);
    await until(() => chart.get('x').minLimit !== null);
    touch('pointerup', 2, 450);
    touch('pointerup', 1, 250);
  }
};
