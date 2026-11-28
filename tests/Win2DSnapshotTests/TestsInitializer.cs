using LiveChartsCore;
using LiveChartsCore.Motion;
using LiveChartsCore.Win2D;

namespace SnapshotTests;

[TestClass]
public class TestsInitializer
{
    [AssemblyInitialize]
    public static void Initialize(TestContext context)
    {
        // CI machines have no GPU, and the software renderer gives the same pixels on every machine.
        LiveChartsWin2D.ForceSoftwareRenderer = true;
        LiveCharts.Configure(config => config.UseWin2DDefaults());
        CoreMotionCanvas.IsTesting = true;
    }
}
