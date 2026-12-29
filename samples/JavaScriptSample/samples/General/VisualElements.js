// The function of the red square (ViewModelsSamples/General/VisualElements/PointerDownAwareVisual.cs): as in the sample, a click
// on it writes the position, here in the browser's console.
export const functions = {
  onPointerDown({ pointerLocation }) {
    console.log(`Pointer down at ${pointerLocation.x}, ${pointerLocation.y}`);
  },
};
