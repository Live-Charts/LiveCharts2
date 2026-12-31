<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Charts as images

A chart is drawn in a normal canvas, so the browser can save it as PNG, JPEG or WEBP. This article shows how to save a chart
that is in the page, and how to make the image of a chart that the user does not see.

## Image from a control

This sample has a cartesian and a pie chart:

{{ render_sample "general/chartToImage" }}

The canvas gives the image of what it shows at that moment, for example when the user clicks a button:

```js
saveButton.onclick = () => {
  canvas.toBlob(blob => {
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = 'chart.png';
    link.click();
    URL.revokeObjectURL(link.href);
  });
};
```

If the chart is still moving, the image has it in the middle of the animation.

`canvas.toDataURL('image/png')` returns the image as a text, to use it in the `src` of an image or to send it to a server.

## Charts without a UI

To make an image without showing the chart, load it in a canvas that is outside of the screen, without animations. The canvas
must be in the page, because its size is the size of the chart. The chart draws after `load` ends, so wait for the first
`updateStarted` and the next frames:

```js
async function createImage(json, width, height) {
  const canvas = document.createElement('canvas');
  canvas.style = `position: fixed; left: -10000px; width: ${width}px; height: ${height}px`;
  document.body.append(canvas);

  let drawn;
  const isDrawn = new Promise(resolve => {
    drawn = () => requestAnimationFrame(() => requestAnimationFrame(resolve));
  });

  const chart = await JsonChart.load(
    canvas, { ...json, animationsSpeed: 0, updateStarted: '@drawn' }, { drawn });
  await isDrawn;

  const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
  chart.unload();
  canvas.remove();
  return blob;
}

const image = await createImage({ series: [{ type: 'line', values: [1, 5, 4, 6] }] }, 900, 600);
```

## Size and background

The size is the one of the canvas in the page, multiplied by the pixels of the screen: in a screen with a
`devicePixelRatio` of 2, a canvas of 900 by 600 is an image of 1800 by 1200.

`background` is the color behind the chart. When it is missing, it is the one of the theme, white, or black with
`isDarkMode`. For an image with a transparent background:

```json
{
  "background": "#00000000",
  "series": [{ "type": "line", "values": [1, 5, 4, 6] }]
}
```

## Formats

The second argument of `toBlob` is the format, and the third one the quality, from `0` to `1`:

```js
canvas.toBlob(save, 'image/jpeg', 0.9);
canvas.toBlob(save, 'image/webp', 0.9); // a browser that can not write it uses PNG
```

A canvas is made of pixels, so it can not be saved as SVG.
