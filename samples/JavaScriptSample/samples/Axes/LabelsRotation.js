// The sample's slider (ViewModelsSamples/Axes/LabelsRotation/ViewModel.cs): the Y axis labels' rotation, in degrees.
export const functions = {
  // the text of each label of the X axis
  multiLine(value) {
    return `This is \nA multi-line label \nWith a value of \n${value * 100}`;
  },
};

export default function ({ chart, slider }) {
  const axis = chart.get('y');
  slider('Rotation', -360, 720, 15, value => { axis.labelsRotation = value; });
}
