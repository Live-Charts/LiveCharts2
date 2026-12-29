using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace JavaScriptTests;

[TestClass]
public class ApiTests
{
    private static Dictionary<string, string> s_errors = [];

    /// <summary>The names of the tests, they are in JavaScript.</summary>
    public static IEnumerable<object[]> Tests =>
        Regex.Matches(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Page", "tests.js")), @"^  async '(.*)'\(\)", RegexOptions.Multiline)
            .Select(x => new object[] { x.Groups[1].Value });

    [ClassInitialize]
    public static async Task RunInTheBrowser(TestContext context)
    {
        if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "Page", "LiveCharts.wasm")))
            throw new Exception("The .wasm is missing, run: dotnet publish -c Release -o out, in src/LiveChartsCore.JavaScript");

        var results = await Browser.Open("index.html", (_, _) => null);
        s_errors = JsonSerializer.Deserialize<Dictionary<string, string>>(results)!;

        if (s_errors.TryGetValue("error", out var error)) throw new Exception(error);
    }

    [TestMethod]
    [DynamicData(nameof(Tests))]
    public void ItWorks(string name) => Assert.AreEqual(string.Empty, s_errors[name]);
}
