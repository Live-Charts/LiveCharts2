using System.Diagnostics;
using System.Net;
using System.Text.Json;

namespace JavaScriptPainterTests;

/// <summary>
/// Paints frames in a browser: it is a small web server, and a page that sends the images back.
/// </summary>
public static class Browser
{
    /// <summary>The text that the browser measures.</summary>
    public const string Text = "AV office 12,345.67 é";

    private static readonly JsonSerializerOptions s_json = new(JsonSerializerDefaults.Web);

    private static readonly string[] s_paths =
    [
        "/usr/bin/google-chrome",
        "/usr/bin/chromium",
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
        "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge",
        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
        @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
    ];

    /// <summary>Paints frames and measures a text, the images are PNG.</summary>
    /// <param name="frames">The frames.</param>
    /// <param name="family">The font of the text that it measures.</param>
    public static async Task<Result> Paint(Dictionary<string, byte[]> frames, string family)
    {
        var browser = Environment.GetEnvironmentVariable("LIVECHARTS_BROWSER") ?? s_paths.FirstOrDefault(File.Exists) ??
            throw new Exception("There is no Chrome, set the path of a browser in the variable LIVECHARTS_BROWSER");

        using var server = new HttpListener();
        var url = $"http://localhost:{Random.Shared.Next(20000, 60000)}/";
        server.Prefixes.Add(url);
        server.Start();

        var profile = Directory.CreateTempSubdirectory("livecharts-browser").FullName;
        using var process = Process.Start(browser,
            ["--headless=new", "--no-first-run", "--no-sandbox", $"--user-data-dir={profile}", $"{url}index.html"]);

        try
        {
            return await Serve(server, frames, family).WaitAsync(TimeSpan.FromMinutes(2));
        }
        finally
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            Directory.Delete(profile, true);
        }
    }

    private static async Task<Result> Serve(HttpListener server, Dictionary<string, byte[]> frames, string family)
    {
        var images = new Dictionary<string, byte[]>();

        while (true)
        {
            var context = await server.GetContextAsync();
            var path = Uri.UnescapeDataString(context.Request.Url!.AbsolutePath).TrimStart('/');
            var name = path[(path.IndexOf('/') + 1)..];
            var isEnd = path == "end";

            using var body = new MemoryStream();
            await context.Request.InputStream.CopyToAsync(body);
            if (path.StartsWith("images/")) images[name] = body.ToArray();

            var file = Path.Combine(AppContext.BaseDirectory, "Page", Path.GetFileName(path));
            var response =
                path == "work" ? JsonSerializer.SerializeToUtf8Bytes(new { names = frames.Keys, family, text = Text }, s_json) :
                path.StartsWith("frames/") ? frames[name] :
                File.Exists(file) ? await File.ReadAllBytesAsync(file) : [];

            context.Response.ContentType = Path.GetExtension(path) switch
            {
                ".html" => "text/html",
                ".js" => "text/javascript",
                _ => "application/octet-stream"
            };
            context.Response.KeepAlive = false;
            context.Response.ContentLength64 = response.Length;
            await context.Response.OutputStream.WriteAsync(response);
            context.Response.Close();

            if (!isEnd) continue;

            var end = JsonSerializer.Deserialize<End>(body.ToArray(), s_json)!;
            return end.Error is null ? new(images, end.Texts!, end.Italics!) : throw new Exception(end.Error);
        }
    }

    /// <summary>What the browser did.</summary>
    /// <param name="Images">The image of each frame.</param>
    /// <param name="Texts">The measures of the text, the keys are its weight and its slant.</param>
    /// <param name="Italics">The images that have an italic text.</param>
    public record Result(Dictionary<string, byte[]> Images, Dictionary<string, TextMeasures> Texts, string[] Italics);

    /// <summary>The measures of a text.</summary>
    /// <param name="Metrics">The metrics of the font.</param>
    /// <param name="Advances">The width of each character.</param>
    public record TextMeasures(double[] Metrics, int[] Advances);

    private record End(string? Error, Dictionary<string, TextMeasures>? Texts, string[]? Italics);
}
