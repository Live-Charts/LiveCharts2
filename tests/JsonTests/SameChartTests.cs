using LiveChartsCore.Json;
using LiveChartsCore.Motion;

namespace JsonTests;

/// <summary>
/// A chart is written in C# and in a JSON, see <see cref="Charts"/>, both must write the same drawing commands.
/// </summary>
[TestClass]
public class SameChartTests
{
    public static IEnumerable<object[]> Names => Charts.All.Keys.Select(x => new object[] { x });

    [TestMethod]
    [DynamicData(nameof(Names))]
    public void TheJsonDrawsTheSameAsCSharp(string name)
    {
        var (create, json) = Charts.All[name];

        try
        {
            var expected = Frames.Get(create);
            var actual = Frames.Get(() => JsonChart.Load(json).View);

            for (var i = 0; i < expected.Length; i++)
                CollectionAssert.AreEqual(expected[i], actual[i], $"frame {i}");

            // a chart that draws nothing only has the size of the frame, its colors and its fonts
            Assert.IsGreaterThan(70, expected[^1].Length, "the chart is not empty");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }
}
