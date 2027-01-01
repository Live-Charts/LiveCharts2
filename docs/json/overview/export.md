<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Charts as images

{{~ if javascript ~}}
A chart is drawn in a normal canvas, so the browser can save it as PNG, JPEG or WEBP. This article shows how to save a chart
that is in the page, and how to make the image of a chart that the user does not see.
{{~ else if python ~}}
In a notebook, `saveImage` saves a chart as PNG, JPEG or WEBP. The page makes the image, so the notebook must be open in a
browser or in VS Code. Streamlit does not have it.
{{~ end ~}}

## Image from a control

This sample has a cartesian and a pie chart:

{{ render_sample "general/chartToImage" }}

{{~ if javascript ~}}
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
{{~ else if python ~}}
```python
chart.saveImage("chart.png")
```

The image has the current data and the zoom of the user, and it is never in the middle of an animation.

Python receives the image **when the cell ends**, so the file does not exist yet in the next line. Use it in another cell, and
run that cell when the file is there: with "Run All" the image comes after the last cell.
{{~ end ~}}

## Charts without a UI

{{~ if javascript ~}}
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
{{~ else if python ~}}
The chart does not need to be in the notebook, do not display it:

```python
from livechartscore import JsonChart

chart = JsonChart({"series": [{"type": "line", "values": [1, 5, 4, 6]}]})
chart.saveImage("chart.png", width=900, height=600)
```

The notebook must be open anyway: a script, or a notebook that runs without a page, does not get the image.
{{~ end ~}}

## Size and background

{{~ if javascript ~}}
The size is the one of the canvas in the page, multiplied by the pixels of the screen: in a screen with a
`devicePixelRatio` of 2, a canvas of 900 by 600 is an image of 1800 by 1200.
{{~ else if python ~}}
`width` and `height` are the size. When they are missing, it is the one of the chart in the page, or 900 by 600 when it is not
there. It is multiplied by the pixels of the screen: in a screen with a scale of 200%, 900 by 600 is an image of 1800 by 1200.
{{~ end ~}}

`background` is the color behind the chart. When it is missing, it is the one of the theme, white, or black with
`isDarkMode`. For an image with a transparent background:

```json
{
  "background": "#00000000",
  "series": [{ "type": "line", "values": [1, 5, 4, 6] }]
}
```

## Formats

{{~ if javascript ~}}
The second argument of `toBlob` is the format, and the third one the quality, from `0` to `1`:

```js
canvas.toBlob(save, 'image/jpeg', 0.9);
canvas.toBlob(save, 'image/webp', 0.9); // a browser that can not write it uses PNG
```

A canvas is made of pixels, so it can not be saved as SVG.
{{~ else if python ~}}
The second argument is the format, and the third one the quality, from `0` to `100`:

```python
chart.saveImage("chart.jpg", "jpeg", 90)
chart.saveImage("chart.webp", "webp", 90)  # an error in a browser that can not write it
```
{{~ end ~}}
