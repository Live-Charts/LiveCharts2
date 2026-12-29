// Measures the texts with the fonts of the page. The painter draws them with the same fonts, so both agree.

// LabelFont.cs, the sizes that the engine asks for
const METRICS_SIZE = 2048, ADVANCES_SIZE = 512;

// the names that are not a font, the browser chooses one
const GENERIC_FAMILIES = new Set(['serif', 'sans-serif', 'monospace', 'cursive', 'fantasy', 'system-ui', 'ui-serif',
  'ui-sans-serif', 'ui-monospace', 'ui-rounded', 'math', 'emoji']);

/** Gets the font of a text, as it is written in CSS. The slant is 0 for a normal font, 1 for italic and 2 for oblique. */
export function getCssFont(family, weight, slant, size) {
  const style = slant === 1 ? 'italic ' : slant === 2 ? 'oblique ' : '';
  return `${style}${weight} ${size}px ${getCssFamily(family)}, sans-serif`;
}

const getCssFamily = family =>
  GENERIC_FAMILIES.has(family) ? family : `"${family.replace(/["\\]/g, '\\$&')}"`;

/**
 * Measures the texts for the engine, these are the functions of ITextMeasurer.cs.
 */
export class Texts {
  #context;
  #defaultFamily;

  /** @param {string} [defaultFamily] The font of the texts that do not have one, by default it is the one of the system. */
  constructor(defaultFamily) {
    this.#context = document.createElement('canvas').getContext('2d');
    this.#defaultFamily = defaultFamily;
  }

  getDefaultFamily = () => this.#defaultFamily ??= this.#findDefaultFamily();

  // a text has other width when the browser finds the font
  hasFamily = family => GENERIC_FAMILIES.has(family) || ['monospace', 'serif'].some(other =>
    this.#getWidth(`72px ${other}`, 'mmmlli1WQ@#') !== this.#getWidth(`72px ${getCssFamily(family)}, ${other}`, 'mmmlli1WQ@#'));

  /** Gets the ascent, the descent, the leading, and the height of the capital letters. */
  getMetrics = (family, weight, slant) => {
    const font = getCssFont(family, weight, slant, METRICS_SIZE);
    this.#context.font = font;
    const { fontBoundingBoxAscent, fontBoundingBoxDescent, actualBoundingBoxAscent } = this.#context.measureText('H');
    const leading = getLineHeight(font) - fontBoundingBoxAscent - fontBoundingBoxDescent;

    return [
      getRealAscent(family, fontBoundingBoxAscent, fontBoundingBoxDescent), fontBoundingBoxDescent,
      Math.max(0, Math.round(leading)), actualBoundingBoxAscent
    ];
  };

  /**
   * Gets the width of each character (a unicode code point): what the text grows with it, so the sum is always the width of the
   * whole text, also when the letters are joined.
   */
  getAdvances = (family, weight, slant, text) => {
    const font = getCssFont(family, weight, slant, ADVANCES_SIZE);
    let start = '', width = 0;

    return Array.from(text, character => {
      const before = width;
      start += character;
      width = Math.round(this.#getWidth(font, start));
      return width - before;
    });
  };

  #getWidth(font, text) {
    this.#context.font = font;
    return this.#context.measureText(text).width;
  }

  // the default fonts of SkiaSharp in each system
  #findDefaultFamily() {
    const system = navigator.userAgent;
    const families = /Mac|iPhone|iPad/.test(system) ? ['Helvetica', 'Arial']
      : /Windows/.test(system) ? ['Segoe UI', 'Arial']
        : /Android/.test(system) ? ['Roboto', 'Noto Sans']
          : ['Noto Sans', 'DejaVu Sans', 'Liberation Sans', 'Arial'];

    return families.find(this.hasFamily) ?? 'sans-serif';
  }
}

// a canvas does not know the space between the lines, an element does
function getLineHeight(font) {
  const element = document.createElement('div');
  element.style.cssText = 'position:absolute;visibility:hidden;margin:0;padding:0;border:0';
  element.style.font = font;
  element.style.lineHeight = 'normal';
  element.textContent = 'H';
  document.body.append(element);
  const { height } = element.getBoundingClientRect();
  element.remove();
  return height;
}

// Chrome and Safari add 15% of the height to the ascent of these fonts of Apple, the other platforms do not.
function getRealAscent(family, ascent, descent) {
  const isAdded = /Mac|iPhone|iPad/.test(navigator.userAgent) && !/Firefox/.test(navigator.userAgent) &&
    ['times', 'helvetica', 'courier'].includes(family.toLowerCase());

  return isAdded ? Math.round((ascent - descent * 0.15) / 1.15) : ascent;
}
