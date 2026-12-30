/** A chart in JSON, see the README of LiveChartsCore.Json. A Date can be used in any place that takes a date. */
export type Json = Record<string, any>;

/** The functions that a JSON names, { money: value => `$${value}` } is "@money" there. */
export type Functions = Record<string, (...args: any[]) => any>;

/** A place in the canvas, in pixels of CSS. */
export interface Position {
  x: number;
  y: number;
}

/** A chart. The names are the ones of C#. */
export class JsonChart {
  private constructor();

  /**
   * Creates a chart, it fails when the JSON has an error.
   * @param canvas Where it is drawn, its size is the one that it has in the page. A chart without a canvas is not drawn.
   * @param json The chart, an object or a text.
   * @param functions The functions that the JSON names.
   */
  static load(canvas: HTMLCanvasElement | null, json: Json | string, functions?: Functions): Promise<JsonChart>;

  /** The chart itself: chart.view.series.add({ ... }), chart.view.zoomMode = 'x'. */
  readonly view: ChartElement;

  /** Gets the object that has an "id" in the JSON: chart.get('x').minLimit = 5. */
  get(id: string): ChartElement;

  /** Applies operations, { op: 'set', target: 'x', path: 'minLimit', value: 5 }. It returns the value of the last "get". */
  apply(operations: Operation | Operation[]): any;

  /** Gets the points in a place, the strategies are the ones of FindingStrategy: 'automatic', 'compareAll', 'exactMatch'... */
  getPointsAt(position: Position, strategy?: string, findPointFor?: 'hoverEvent' | 'pointerDownEvent'): ChartPoint[];

  /** Gets the values of the axes in a place, the one of a date axis is a Date. The chart must be drawn. */
  scalePixelsToData(position: Position, xAxisIndex?: number, yAxisIndex?: number): { x: any; y: any };

  /** Gets the place of the values of the axes. The chart must be drawn. */
  scaleDataToPixels(data: { x: number | Date; y: number | Date }, xAxisIndex?: number, yAxisIndex?: number): Position;

  /** Turns a globe to a place. */
  rotateTo(longitude: number, latitude: number, durationMs?: number): void;

  /** Removes the chart, call it when the canvas is removed from the page. */
  unload(): void;
}

/** Axes that have always the same limits, they can be in different charts: SharedAxes.set(a.get('x'), b.get('x')). */
export const SharedAxes: {
  set(...axes: ChartElement[]): void;
};

export interface Operation {
  op: 'get' | 'set' | 'add' | 'insert' | 'removeAt' | 'clear';
  /** The "id" of an object, the chart when it is missing. */
  target?: string;
  path: string;
  index?: number;
  value?: any;
}

/**
 * An object of the chart: an axis, a series, a visual, a paint... Its properties are the ones of the JSON, they can be read and
 * written. A property that is a list is a ChartList.
 */
export type ChartElement = Record<string, any>;

/** A list of the chart, as the values of a series. It is read as an array, and list[2] = item replaces an item. */
export interface ChartList<T = any> extends ReadonlyArray<T> {
  [index: number]: T;
  add(item: T): void;
  insert(index: number, item: T): void;
  removeAt(index: number): void;
  clear(): void;
}

/** A point of a series, what the functions receive. */
export interface ChartPoint {
  /** The value in the main axis: a Date in a date axis, and milliseconds in an axis of times. */
  readonly value: any;
  /** Its position in the values of the series. */
  readonly index: number;
  /** The item of the values: a number, or an object. */
  readonly model: any;
  /** The series, null in a map. */
  readonly series: ChartElement | null;
  /** The shape: point.visual.fill = '#f00', and null is the paint of the series again. */
  readonly visual: PointElement | null;
  /** The data label, null when the series does not show them. */
  readonly label: PointElement | null;
}

/** The shape, or the label, of a point. */
export type PointElement = ChartElement & {
  /** Turns on one of the "visualStates" of the series. */
  setState(name: string): void;
  clearState(name: string): void;
  /** Sets how some properties move, all of them when there are no names. Without an animation they do not move. */
  setTransition(animation: Animation | null, ...properties: string[]): void;
};

export interface Animation {
  /** Milliseconds. */
  duration: number;
  /** The name of an easing of LiveCharts, 'bounceOut', or a function: it receives a number from 0 to 1, and returns the progress. */
  easing?: string | ((progress: number) => number);
  repeatTimes?: number;
}

/** What "pointerPressed", "pointerMove" and "pointerReleased" receive. */
export interface PointerCommandArgs {
  chart: JsonChart;
  pointerPosition: Position;
}

/** What "hoveredPointsChanged" receives. */
export interface HoverCommandArgs {
  chart: JsonChart;
  newPoints: ChartPoint[];
  oldPoints: ChartPoint[];
}

/** What "updateStarted" receives. */
export interface ChartCommandArgs {
  chart: JsonChart;
}

/** What "visualElementsPointerDown" receives. */
export interface VisualElementsEventArgs {
  chart: JsonChart;
  pointerLocation: Position;
  closestToPointerVisualElement: ChartElement | null;
  visualElements: ChartElement[];
}

/** What the "pointerDown" of a visual receives. */
export interface VisualElementEventArgs {
  chart: JsonChart;
  pointerLocation: Position;
  visualElement: ChartElement;
}

/** A node of a sankey, what its "labelMapper" and its "nodeColorMapper" receive. */
export interface SankeyNode {
  name: string | null;
}

/** A link of a sankey, what its "linkColorMapper" receives. */
export interface SankeyLink {
  source: SankeyNode;
  target: SankeyNode;
  weight: number;
}

/** The place of a point, what a "mapping" returns: x is the index when it is missing, and null is a gap. */
export type Coordinate =
  | { x?: number | Date; y: number | Date | null; weight?: number }
  | { x?: number | Date; high: number; open: number; close: number; low: number };

/** The texts of a culture of the browser, as the "culture" of a JSON, for example to change some of them. */
export function getCulture(name: string): Json;
