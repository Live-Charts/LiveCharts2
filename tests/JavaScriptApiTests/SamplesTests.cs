using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace JavaScriptTests;

/// <summary>
/// Opens all the samples of samples/JavaScriptSample, in the page samples.html.
/// </summary>
[TestClass]
public class SamplesTests
{
    private static readonly string s_repository = GetRepository();
    private static Dictionary<string, string> s_errors = [];

    public static IEnumerable<object[]> Samples =>
        JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(s_repository, "samples/JavaScriptSample/samples/index.json")))!
            .Select(x => new object[] { x });

    [ClassInitialize]
    public static async Task OpenInTheBrowser(TestContext context)
    {
        // the samples use the files of the repository
        var results = await Browser.Open("samples.html", (path, _) =>
        {
            var file = Path.GetFullPath(Path.Combine(s_repository, path));
            return file.StartsWith(s_repository) && path.Contains('/') && File.Exists(file) ? File.ReadAllBytes(file) : null;
        });

        s_errors = JsonSerializer.Deserialize<Dictionary<string, string>>(results)!;
        if (s_errors.TryGetValue("error", out var error)) throw new Exception(error);
    }

    [TestMethod]
    [DynamicData(nameof(Samples))]
    public void TheSampleHasNoErrors(string name) => Assert.AreEqual(string.Empty, s_errors[name]);

    [TestMethod]
    public void AllTheSamplesAreInTheList()
    {
        var folder = Path.Combine(s_repository, "samples/JavaScriptSample/samples");
        var files = Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories)
            .Select(x => Path.GetRelativePath(folder, x).Replace('\\', '/').Replace(".json", string.Empty))
            .Where(x => x != "index");

        CollectionAssert.AreEquivalent(files.ToArray(), Samples.Select(x => (string)x[0]).ToArray());
    }

    private static string GetRepository([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../.."));
}
