using LiveChartsCore.Win2D.InMemory;
using LiveChartsGeneratedCode;
using Microsoft.Graphics.Canvas;

namespace SnapshotTests;

/// <summary>
/// The Win2D version of tests/SnapshotTests/Extensions.cs: renders the chart, saves it to SnapshotsNew
/// and compares its pixels with the baseline in Snapshots.
/// </summary>
public static class Extensions
{
    extension(SourceGenSKChart chart)
    {
        public void PointerAt(double x, double y)
        {
            chart.CoreChart._isPointerIn = true;
            chart.CoreChart._isToolTipOpen = true;
            chart.CoreChart._pointerPosition = new(x, y);
        }
    }

    extension(InMemoryWin2DChart chart)
    {
        public void AssertSnapshotMatches(string name)
        {
            _ = Directory.CreateDirectory("SnapshotsNew");
            _ = Directory.CreateDirectory("SnapshotsDiff");

            var newPath = Path.GetFullPath(Path.Combine("SnapshotsNew", $"{name}.png"));
            var referencePath = Path.GetFullPath(Path.Combine("Snapshots", $"{name}.png"));

            CanvasDevice device;
            try { device = LiveChartsCore.Win2D.LiveChartsWin2D.SharedDevice; }
            catch (Exception ex)
            {
                // 0x887A0022 (DXGI_ERROR_NOT_CURRENTLY_AVAILABLE): the process runs in session 0 (a service
                // or SSH), where Direct3D cannot create a device, run the tests in a desktop session.
                throw new InvalidOperationException($"Could not create the Win2D device (0x{ex.HResult:X8}).", ex);
            }
            using var image = chart.GetImage(device);
            image.SaveAsync(newPath, CanvasBitmapFileFormat.Png).AsTask().GetAwaiter().GetResult();

            if (!File.Exists(referencePath))
            {
                File.Copy(newPath, Path.Combine("SnapshotsDiff", $"{name}[NEW].png"), overwrite: true);
                Assert.Fail(
                    $"Reference snapshot not found for '{name}'. A new snapshot was generated at '{newPath}'. " +
                    $"Review it and commit it to the Snapshots folder as '{referencePath}'.");
                return;
            }

            using var expected = CanvasBitmap.LoadAsync(device, referencePath).AsTask().GetAwaiter().GetResult();
            var result = Compare(expected.GetPixelBytes(), image.GetPixelBytes(),
                (int)expected.SizeInPixels.Width, (int)expected.SizeInPixels.Height,
                (int)image.SizeInPixels.Width, (int)image.SizeInPixels.Height,
                perChannelTolerance: 2, maxDifferentPixelsRatio: 0.001);

            if (!result.Success)
            {
                File.Copy(referencePath, Path.Combine("SnapshotsDiff", $"{name}[EXPECTED].png"), overwrite: true);
                File.Copy(newPath, Path.Combine("SnapshotsDiff", $"{name}[RESULT].png"), overwrite: true);
            }

            Assert.IsTrue(result.Success, result.Message);
        }
    }

    private static (bool Success, string Message) Compare(
        byte[] expected, byte[] actual, int ew, int eh, int aw, int ah,
        int perChannelTolerance, double maxDifferentPixelsRatio)
    {
        if (ew != aw || eh != ah)
            return (false, $"Image sizes differ, expected {ew}x{eh}, got {aw}x{ah}.");

        var different = 0;
        for (var i = 0; i < expected.Length; i += 4)
        {
            if (Math.Abs(expected[i] - actual[i]) > perChannelTolerance ||
                Math.Abs(expected[i + 1] - actual[i + 1]) > perChannelTolerance ||
                Math.Abs(expected[i + 2] - actual[i + 2]) > perChannelTolerance ||
                Math.Abs(expected[i + 3] - actual[i + 3]) > perChannelTolerance)
                different++;
        }

        var ratio = different / (double)(ew * eh);
        return ratio <= maxDifferentPixelsRatio
            ? (true, "Images match.")
            : (false, $"{different} pixels differ ({ratio:P3}), the limit is {maxDifferentPixelsRatio:P3}.");
    }
}
