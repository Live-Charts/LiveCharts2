// A chart in a canvas: its size, its frames and the pointer.
import { paint } from './painter.js';

export class View {
  #canvas;
  #context;
  #number;
  #wasm;
  #width = 0;
  #height = 0;
  #frame = null;
  #isWaiting = false;
  #touches = new Map();
  #distance = 0;
  #end = new AbortController();

  constructor(canvas, number, wasm) {
    this.#canvas = canvas;
    this.#context = canvas.getContext('2d');
    this.#number = number;
    this.#wasm = wasm;

    this.#listen();
    this.#observeSize();
    this.#observePixelRatio();
    this.requestFrame();
  }

  /** The chart changed, it is drawn when the screen refreshes, and then until nothing moves. */
  requestFrame() {
    if (this.#isWaiting || this.#end.signal.aborted) return;
    this.#isWaiting = true;

    requestAnimationFrame(() => {
      this.#isWaiting = false;
      if (this.#end.signal.aborted) return;

      const frame = this.#wasm.GetFrame(this.#number);
      if (!frame) return;

      this.#frame = frame;
      this.#paint();
      this.requestFrame();
    });
  }

  unload() {
    this.#end.abort();
  }

  #paint() {
    if (!this.#frame || this.#width === 0) return;

    const pixelRatio = devicePixelRatio;
    const width = Math.max(1, Math.round(this.#width * pixelRatio)), height = Math.max(1, Math.round(this.#height * pixelRatio));

    // it also removes the image
    if (this.#canvas.width !== width || this.#canvas.height !== height) [this.#canvas.width, this.#canvas.height] = [width, height];
    else this.#context.clearRect(0, 0, width, height);

    paint(this.#context, this.#frame, pixelRatio);
  }

  // the size is the one of the page, in CSS
  #observeSize() {
    const observer = new ResizeObserver(() => {
      const { clientWidth, clientHeight } = this.#canvas;
      if (clientWidth === 0 || clientHeight === 0) return; // it is not visible
      if (clientWidth === this.#width && clientHeight === this.#height) return;

      [this.#width, this.#height] = [clientWidth, clientHeight];
      this.#wasm.Resize(this.#number, clientWidth, clientHeight);
      this.#paint(); // the last frame, until the chart has the new size
    });

    observer.observe(this.#canvas);
    this.#end.signal.addEventListener('abort', () => observer.disconnect());
  }

  // the window moved to other screen, or the user changed the zoom of the page
  #observePixelRatio() {
    matchMedia(`(resolution: ${devicePixelRatio}dppx)`).addEventListener('change', () => {
      this.#paint();
      this.#observePixelRatio();
    }, { once: true, signal: this.#end.signal });
  }

  #listen() {
    const canvas = this.#canvas, wasm = this.#wasm, number = this.#number, touches = this.#touches;

    const listen = (names, action, options) => {
      for (const name of names.split(' ')) canvas.addEventListener(name, event => {
        const { left, top } = canvas.getBoundingClientRect();
        action(event, event.clientX - left - canvas.clientLeft, event.clientY - top - canvas.clientTop);
      }, { ...options, signal: this.#end.signal });
    };

    listen('pointerdown', (event, x, y) => {
      if (event.pointerType === 'touch') touches.set(event.pointerId, { x, y });
      if (touches.size > 1) {
        this.#distance = this.#getPinch().distance;
        return;
      }

      canvas.setPointerCapture(event.pointerId);
      wasm.PointerDown(number, x, y, event.button === 2);
    });

    listen('pointermove', (event, x, y) => {
      if (touches.has(event.pointerId)) touches.set(event.pointerId, { x, y });
      if (touches.size < 2) {
        wasm.PointerMove(number, x, y);
        return;
      }

      const pinch = this.#getPinch();
      if (this.#distance > 0 && pinch.distance > 0) wasm.Pinch(number, pinch.x, pinch.y, pinch.distance / this.#distance);
      this.#distance = pinch.distance;
    });

    listen('pointerup pointercancel', (event, x, y) => {
      const isPinch = touches.size > 1;
      touches.delete(event.pointerId);
      if (!isPinch) wasm.PointerUp(number, x, y, event.button === 2);
      if (event.pointerType === 'touch' && touches.size === 0) wasm.PointerLeave(number);
    });

    listen('pointerleave', event => { if (event.pointerType !== 'touch') wasm.PointerLeave(number); });

    listen('wheel', (event, x, y) => {
      // when the zoom is off the wheel is for the page, it scrolls
      if (wasm.Wheel(number, x, y, event.deltaY)) event.preventDefault();
    }, { passive: false });

    // the right button selects an area to zoom
    listen('contextmenu', event => event.preventDefault());

    // a finger that goes up or down scrolls the page, and sideways it moves the tooltip; when the zoom or the pan are on, every
    // gesture is for the chart. That is asked in each move because the browser reads touchAction only when the touch starts.
    canvas.style.touchAction ||= 'pan-y pinch-zoom';
    listen('touchmove', event => { if (event.cancelable && wasm.UsesTouch(number)) event.preventDefault(); }, { passive: false });
  }

  #getPinch() {
    const [a, b] = [...this.#touches.values()];
    return { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2, distance: Math.hypot(a.x - b.x, a.y - b.y) };
  }
}
