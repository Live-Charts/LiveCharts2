// The function of the red square: a click on it writes the position in the browser's console.
export const functions = {
  onPointerDown({ pointerLocation }) {
    console.log(`Pointer down at ${pointerLocation.x}, ${pointerLocation.y}`);
  },
};
