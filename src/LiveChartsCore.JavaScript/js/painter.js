// Paints a frame on a canvas. A frame is a list of numbers: a command, then its arguments. The commands are documented in
// src/LiveChartsCore.DrawCommands/Drawing/DrawCommand.cs, the painter knows nothing about series or axes.
import { getCssFont } from './texts.js';

// DrawCommand.cs
const BEGIN = 1, SAVE = 2, RESTORE = 3, TRANSFORM = 4, CLIP = 5, CLEAR = 6;
const LINEAR_GRADIENT = 10, RADIAL_GRADIENT = 11, DROP_SHADOW = 12, BLUR = 13, MERGE_FILTERS = 14, DASH = 15, PATH = 16,
  FONT = 17, ROUND_CORNERS = 18, PAINT = 20;
const RECTANGLE = 50, ROUNDED_RECTANGLE = 51, OVAL = 52, CIRCLE = 53, LINE = 54, DRAW_PATH = 55, TEXT = 56;

// PathCommand.cs
const MOVE_TO = 1, LINE_TO = 2, QUAD_TO = 3, CUBIC_TO = 4, CLOSE = 5, ARC = 6, ARC_TO_TANGENT = 7;

// GradientTileMode.cs, StrokeCap.cs and StrokeJoin.cs
const REPEAT = 1, MIRROR = 2, DECAL = 3;
const CAPS = ['butt', 'round', 'square'], JOINS = ['miter', 'round', 'bevel'];

const VERSION = 1;
const RADIANS = Math.PI / 180;
const TRANSPARENT = 'rgba(0,0,0,0)';

/**
 * Paints a frame.
 * @param {CanvasRenderingContext2D} context The context of the canvas.
 * @param {Float32Array} frame The frame.
 * @param {number} [pixelRatio] The pixels of the canvas for each unit of the frame.
 */
export function paint(context, frame, pixelRatio = 1) {
  new Painter(context, frame, pixelRatio).paint();
}

class Painter {
  constructor(context, frame, pixelRatio) {
    this.context = context;
    this.frame = frame;
    this.position = 0;
    this.pixelRatio = pixelRatio;

    // what the frame defines, by id
    this.resources = [];
    this.style = null;

    // the canvas forgets the paint and the font in each restore
    this.isPaintSet = false;
    this.font = null;
    this.saves = 0;
  }

  next() { return this.frame[this.position++]; }

  // the numbers of the colors are from 0 to 255
  nextColor() { return `rgba(${this.next()},${this.next()},${this.next()},${this.next() / 255})`; }

  nextNumbers(count) { return this.frame.subarray(this.position, this.position += count); }

  // the id is -1 when there is none
  nextResource() { return this.resources[this.next()]; }

  paint() {
    const { context, frame, pixelRatio } = this;

    context.save();
    context.setTransform(pixelRatio, 0, 0, pixelRatio, 0, 0);
    try {
      while (this.position < frame.length) this.run(this.next());
    } finally {
      for (; this.saves > 0; this.saves--) context.restore();
      context.restore();
    }
  }

  run(command) {
    const { context, resources } = this;

    switch (command) {
      case BEGIN: {
        const version = this.next();
        if (version !== VERSION) throw new Error(`Unknown version ${version}.`);
        this.position += 2; // the size, the canvas already has it
        break;
      }

      case SAVE:
        context.save();
        this.saves++;
        break;

      case RESTORE:
        context.restore();
        this.saves--;
        this.isPaintSet = false;
        this.font = null;
        break;

      case TRANSFORM:
        context.transform(this.next(), this.next(), this.next(), this.next(), this.next(), this.next());
        this.isPaintSet = false; // a gradient that repeats covers what the canvas shows
        break;

      case CLIP: {
        const area = new Path2D();
        area.rect(...this.toPixels(this.next(), this.next(), this.next(), this.next()));
        context.clip(area);
        break;
      }

      case CLEAR:
        context.save();
        context.setTransform(1, 0, 0, 1, 0, 0);
        context.globalCompositeOperation = 'copy';
        context.globalAlpha = 1;
        context.fillStyle = this.nextColor();
        context.fillRect(0, 0, context.canvas.width, context.canvas.height);
        context.restore();
        break;

      case LINEAR_GRADIENT:
        resources[this.next()] = {
          x0: this.next(), y0: this.next(), x1: this.next(), y1: this.next(), tile: this.next(), stops: this.nextStops()
        };
        break;

      case RADIAL_GRADIENT:
        resources[this.next()] = {
          x0: this.next(), y0: this.next(), radius: this.next(), tile: this.next(), stops: this.nextStops()
        };
        break;

      case DROP_SHADOW:
        resources[this.next()] = [{
          isShadow: true, x: this.next(), y: this.next(), blur: (this.next() + this.next()) / 2, color: this.nextColor()
        }];
        break;

      case BLUR:
        resources[this.next()] = [{ isShadow: false, blur: (this.next() + this.next()) / 2 }];
        break;

      case MERGE_FILTERS: {
        const id = this.next();
        const filters = [];
        for (let count = this.next(); count > 0; count--) filters.push(...this.nextResource());
        resources[id] = filters;
        break;
      }

      case DASH: {
        const [id, phase, count] = [this.next(), this.next(), this.next()];
        const lengths = Array.from(this.nextNumbers(count));
        // a line needs its space, without it there are no dashes
        resources[id] = { lengths: count % 2 === 0 ? lengths : [], phase };
        break;
      }

      case ROUND_CORNERS:
        resources[this.next()] = { radius: this.next() };
        break;

      case PATH: {
        const id = this.next();
        resources[id] = { numbers: this.nextNumbers(this.next()), path: null };
        break;
      }

      case FONT: {
        const [id, weight, slant, size] = [this.next(), this.next(), this.next(), this.next()];
        const family = String.fromCharCode(...this.nextNumbers(this.next()));
        resources[id] = getCssFont(family, weight, slant, size);
        break;
      }

      case PAINT:
        this.style = {
          isStroke: this.next() === 1, color: `rgb(${this.next()},${this.next()},${this.next()})`, alpha: this.next() / 255,
          thickness: this.next(), cap: this.next(), join: this.next(), miter: this.next(), isSmooth: this.next() === 1,
          gradient: this.nextResource(), filters: this.nextResource(), effect: this.nextResource()
        };
        this.isPaintSet = false;
        break;

      case RECTANGLE: {
        const [left, top, right, bottom] = [this.next(), this.next(), this.next(), this.next()];
        const { isStroke, isSmooth } = this.style;
        const area = isStroke || isSmooth ? [left, top, right - left, bottom - top] : this.toPixels(left, top, right, bottom);
        this.draw(() => isStroke ? context.strokeRect(...area) : context.fillRect(...area));
        break;
      }

      case ROUNDED_RECTANGLE: {
        const [left, top, right, bottom] = [this.next(), this.next(), this.next(), this.next()];
        const radius = { x: Math.max(0, this.next()), y: Math.max(0, this.next()) };
        const path = new Path2D();
        path.roundRect(left, top, right - left, bottom - top, radius);
        this.drawPath(path);
        break;
      }

      case OVAL: {
        const path = new Path2D();
        addArc(path, this.next(), this.next(), this.next(), this.next(), 0, 360);
        path.closePath();
        this.drawPath(path);
        break;
      }

      case CIRCLE: {
        const path = new Path2D();
        path.arc(this.next(), this.next(), Math.max(0, this.next()), 0, 2 * Math.PI);
        path.closePath();
        this.drawPath(path);
        break;
      }

      case LINE: {
        const path = new Path2D();
        path.moveTo(this.next(), this.next());
        path.lineTo(this.next(), this.next());
        this.drawPath(path, true);
        break;
      }

      case DRAW_PATH:
        this.drawPath(this.getPath(this.nextResource(), this.next(), this.next(), this.next(), this.next()));
        break;

      case TEXT: {
        const font = this.nextResource();
        const [x, y, isRightToLeft] = [this.next(), this.next(), this.next() === 1];
        let text = '';
        for (let count = this.next(); count > 0; count--) {
          text += String.fromCodePoint(this.next());
          this.position++; // its width, the browser places the characters
        }

        if (font !== this.font) context.font = this.font = font;
        context.textAlign = 'left';
        context.direction = isRightToLeft ? 'rtl' : 'ltr';

        const { isStroke } = this.style;
        this.draw(() => isStroke ? context.strokeText(text, x, y) : context.fillText(text, x, y));
        break;
      }

      default:
        throw new Error(`Unknown command ${command}.`);
    }
  }

  nextStops() {
    const stops = [];
    for (let count = this.next(); count > 0; count--) stops.push({ color: this.nextColor(), position: this.next() });
    return stops;
  }

  drawPath(path, isStroke = this.style.isStroke) {
    const { context } = this;
    this.draw(() => isStroke ? context.stroke(path) : context.fill(path));
  }

  /** Draws a shape with the current paint, once for each one of its filters. */
  draw(shape) {
    this.setPaint();

    const { filters } = this.style;
    if (!filters) {
      shape();
      return;
    }

    for (const filter of filters) {
      if (filter.isShadow) this.drawWithShadow(shape, filter);
      else this.drawBlurred(shape, filter);
    }
  }

  setPaint() {
    if (this.isPaintSet) return;
    this.isPaintSet = true;

    const { context, style } = this;
    const { thickness, miter, effect } = style;

    // a gradient replaces the color, but it keeps its alpha
    context.fillStyle = context.strokeStyle = style.gradient ? this.getGradient(style.gradient) : style.color;
    context.globalAlpha = style.alpha;

    // the thinnest line is one pixel
    context.lineWidth = thickness > 0 ? thickness : 1 / this.getScale();
    context.lineCap = CAPS[style.cap];
    context.lineJoin = style.join === 0 && miter <= 1 ? 'bevel' : JOINS[style.join];
    if (miter > 1) context.miterLimit = miter;
    context.setLineDash(effect?.lengths ?? []);
    context.lineDashOffset = effect?.phase ?? 0;
  }

  drawWithShadow(shape, { x, y, blur, color }) {
    const { context } = this;
    this.setShadow(x, y, blur, color);
    shape();
    context.shadowColor = TRANSPARENT;
  }

  drawBlurred(shape, { blur }) {
    const { context, style } = this;

    if ('filter' in context) {
      context.filter = `blur(${blur * this.getScale()}px)`;
      shape();
      context.filter = 'none';
      return;
    }

    // Safari has no filters: this is the shadow of the shape, and the shape is out of the canvas. The shadow has one color.
    if (style.gradient) {
      shape();
      return;
    }

    const { a, b, c, d, e, f } = context.getTransform();
    const distance = 10 * context.canvas.width;
    context.save();
    context.setTransform(a, b, c, d, e - distance, f);
    this.setShadow(0, 0, blur, style.color);
    context.shadowOffsetX = distance;
    shape();
    context.restore();
  }

  // the shadows of a canvas are in pixels, they ignore the transform
  setShadow(x, y, blur, color) {
    const { context } = this;
    const { a, b, c, d } = context.getTransform();
    context.shadowOffsetX = a * x + c * y;
    context.shadowOffsetY = b * x + d * y;
    context.shadowBlur = 2 * blur * this.getScale();
    context.shadowColor = color;
  }

  /** Gets the pixels of a unit. */
  getScale() {
    const { a, b, c, d } = this.context.getTransform();
    return Math.sqrt(Math.abs(a * d - b * c)) || 1;
  }

  /** Moves the sides of a rectangle to the closest pixels, as x, y, width and height. */
  toPixels(left, top, right, bottom) {
    const { a, b, c, d, e, f } = this.context.getTransform();
    if (b !== 0 || c !== 0) return [left, top, right - left, bottom - top];

    const x = value => (Math.floor(value * a + e + 0.5) - e) / a;
    const y = value => (Math.floor(value * d + f + 0.5) - f) / d;
    return [x(left), y(top), x(right) - x(left), y(bottom) - y(top)];
  }

  getGradient({ x0, y0, x1, y1, radius, tile, stops }) {
    const { context } = this;
    const isRadial = radius !== undefined;
    const isEmpty = isRadial ? radius <= 0 : x0 === x1 && y0 === y1;
    if (isEmpty || stops.length === 1) return tile === DECAL ? TRANSPARENT : stops[stops.length - 1].color;

    // a canvas repeats the first and the last color, the other modes need more colors
    const [first, last] = tile === REPEAT || tile === MIRROR ? this.getRepetitions(x0, y0, x1, y1, radius) : [0, 1];
    const gradient = isRadial
      ? context.createRadialGradient(x0, y0, 0, x0, y0, radius * last)
      : context.createLinearGradient(
        x0 + (x1 - x0) * first, y0 + (y1 - y0) * first, x0 + (x1 - x0) * last, y0 + (y1 - y0) * last);

    if (tile === DECAL && !isRadial) gradient.addColorStop(0, TRANSPARENT);
    for (let i = first; i < last; i++) {
      const isMirrored = tile === MIRROR && i % 2 !== 0;
      for (const { color, position } of isMirrored ? stops.toReversed() : stops) {
        const inPart = Math.min(1, Math.max(0, isMirrored ? 1 - position : position));
        gradient.addColorStop((i + inPart - first) / (last - first), color);
      }
    }
    if (tile === DECAL) gradient.addColorStop(1, TRANSPARENT);

    return gradient;
  }

  /** Gets the first and the last repetition of a gradient that the canvas can show. */
  getRepetitions(x0, y0, x1, y1, radius) {
    const { width, height } = this.context.canvas;
    const inverse = this.context.getTransform().inverse();
    const positions = [[0, 0], [width, 0], [0, height], [width, height]].map(([x, y]) => {
      const point = inverse.transformPoint({ x, y });
      const [dx, dy] = [point.x - x0, point.y - y0];
      if (radius !== undefined) return Math.hypot(dx, dy) / radius;
      const [w, h] = [x1 - x0, y1 - y0];
      return (dx * w + dy * h) / (w * w + h * h);
    });

    // a bound for a gradient that is too small to be seen
    const first = radius !== undefined ? 0 : Math.max(-200, Math.floor(Math.min(...positions)));
    const last = Math.min(200, Math.ceil(Math.max(...positions)));
    return Number.isFinite(first) && last > first ? [first, last] : [0, 1];
  }

  getPath(resource, scaleX, scaleY, x, y) {
    const { effect } = this.style;
    const path = effect?.radius > 0
      ? createRoundedPath(resource.numbers, effect.radius)
      : resource.path ??= createPath(resource.numbers);
    if (scaleX === 1 && scaleY === 1 && x === 0 && y === 0) return path;

    // the path is scaled, and not the canvas, so the outline keeps its thickness
    const scaled = new Path2D();
    scaled.addPath(path, { a: scaleX, b: 0, c: 0, d: scaleY, e: x, f: y });
    return scaled;
  }
}

/** Creates the path of the canvas from the numbers of a path. */
export function createPath(numbers) {
  const path = new Path2D();

  // a map can have a point at the infinite, that land is not drawn. A canvas only ignores the point.
  if (!numbers.every(Number.isFinite)) return path;

  let i = 0;
  const next = () => numbers[i++];

  while (i < numbers.length) {
    const step = next();
    switch (step) {
      case MOVE_TO: path.moveTo(next(), next()); break;
      case LINE_TO: path.lineTo(next(), next()); break;
      case QUAD_TO: path.quadraticCurveTo(next(), next(), next(), next()); break;
      case CUBIC_TO: path.bezierCurveTo(next(), next(), next(), next(), next(), next()); break;
      case CLOSE: path.closePath(); break;
      case ARC: addArc(path, next(), next(), next(), next(), next(), next()); break;
      case ARC_TO_TANGENT: path.arcTo(next(), next(), next(), next(), Math.max(0, next())); break;
      default: throw new Error(`Unknown step ${step}.`);
    }
  }

  return path;
}

function addArc(path, left, top, right, bottom, start, sweep) {
  path.ellipse((left + right) / 2, (top + bottom) / 2, Math.abs(right - left) / 2, Math.abs(bottom - top) / 2, 0,
    start * RADIANS, (start + sweep) * RADIANS, sweep < 0);
}

/**
 * Creates a path of lines and arcs with round corners. A corner starts and ends at a distance of it, the radius, or in the
 * middle of the line when the line is short. These are the steps of Skia, the other painters draw the same corners.
 */
function createRoundedPath(numbers, radius) {
  const path = new Path2D();
  let i = 0;
  const next = () => numbers[i++];

  // the start of the shape, the last corner, and where the path really is
  let start, corner, current, isStarted = false, firstStep = null;

  const moveTo = point => path.moveTo(...(current = point));
  const lineTo = point => path.lineTo(...(current = point));

  const addLine = end => {
    const [x, y] = [end[0] - corner[0], end[1] - corner[1]];
    const length = Math.hypot(x, y);
    const isLong = length > radius * 2;
    const scale = isLong ? radius / length : 0.5;
    const step = [x * scale, y * scale];
    const afterCorner = [corner[0] + step[0], corner[1] + step[1]];

    if (isStarted) path.quadraticCurveTo(...corner, ...(current = afterCorner));
    else {
      moveTo(afterCorner);
      firstStep = step;
      isStarted = true;
    }

    if (isLong) lineTo([end[0] - step[0], end[1] - step[1]]);
    corner = end;
  };

  while (i < numbers.length) {
    const command = next();
    switch (command) {
      case MOVE_TO:
        start = corner = [next(), next()];
        [isStarted, firstStep] = [false, null];
        break;

      case LINE_TO:
        addLine([next(), next()]);
        break;

      case ARC: {
        const curves = getCurves(next(), next(), next(), next(), next(), next());
        if (!isStarted) moveTo(corner);
        for (const { control, end, weight } of curves) {
          addCurve(path, current, control, end, weight, 3);
          corner = current = end;
        }
        [isStarted, firstStep] = [true, null];
        break;
      }

      case CLOSE:
        if (Math.hypot(start[0] - corner[0], start[1] - corner[1]) > 0.001) addLine(start);
        if (firstStep) path.quadraticCurveTo(...corner, corner[0] + firstStep[0], corner[1] + firstStep[1]);
        path.closePath();
        break;

      default:
        throw new Error(`A path with the step ${command} can not have round corners.`);
    }
  }

  return path;
}

/** Cuts an arc in curves of 90 degrees or less, each one is a bezier with a weight. */
function getCurves(left, top, right, bottom, start, sweep) {
  const curves = [];
  const getPoint = (angle, distance = 1) => [
    (left + right) / 2 + (right - left) / 2 * distance * Math.cos(angle * RADIANS),
    (top + bottom) / 2 + (bottom - top) / 2 * distance * Math.sin(angle * RADIANS)
  ];

  for (let done = 0; Math.abs(sweep - done) > 0.001;) {
    const part = Math.sign(sweep) * Math.min(90, Math.abs(sweep - done));
    const weight = Math.cos(part / 2 * RADIANS);
    curves.push({
      control: getPoint(start + done + part / 2, 1 / weight), end: getPoint(start + done + part), weight
    });
    done += part;
  }

  return curves;
}

/** Adds a bezier with a weight, a canvas does not have them: it is cut in halves until they are almost normal ones. */
function addCurve(path, start, control, end, weight, cuts) {
  if (cuts === 0) {
    path.quadraticCurveTo(...control, ...end);
    return;
  }

  const scale = 1 / (1 + weight);
  const first = control.map((c, i) => (start[i] + c * weight) * scale);
  const second = control.map((c, i) => (end[i] + c * weight) * scale);
  const middle = first.map((value, i) => (value + second[i]) / 2);
  const halfWeight = Math.sqrt((1 + weight) / 2);
  addCurve(path, start, first, middle, halfWeight, cuts - 1);
  addCurve(path, middle, second, end, halfWeight, cuts - 1);
}
