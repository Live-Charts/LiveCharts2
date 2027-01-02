# _Shared.Exports

What another language can do with the charts: load a JSON, change a value, move the pointer, get the frame to draw. It knows nothing
about that language, so each project that exports LiveCharts compiles these files and adds its door:

- the functions that the language calls, each one calls the function of [Charts.cs](Charts.cs) with the same name.
- `Host`, a static class with what LiveCharts asks to the app: a frame, the size of a text, or to call a function.

[LiveChartsCore.JavaScript](../LiveChartsCore.JavaScript) is the one of the browser, and [LiveChartsCore.Native](../LiveChartsCore.Native)
the one of the apps.
