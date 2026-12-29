using System.Diagnostics;
using System.Net;

namespace JavaScriptTests;

/// <summary>
/// Opens a page in a browser: it is a small web server, the page sends its results back.
/// </summary>
internal static class Browser
{
    private static readonly string[] s_paths =
    [
        "/usr/bin/google-chrome",
        "/usr/bin/chromium",
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
        "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge",
        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
        @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
    ];

    /// <summary>Opens a page of the folder Page.</summary>
    /// <param name="page">The name of the file.</param>
    /// <param name="respond">The response of an address with the content that the page sent, null when it is a file of the folder.</param>
    /// <returns>What the page sends to the address "end".</returns>
    public static async Task<byte[]> Open(string page, Func<string, byte[], byte[]?> respond)
    {
        var browser = Environment.GetEnvironmentVariable("LIVECHARTS_BROWSER") ?? s_paths.FirstOrDefault(File.Exists) ??
            throw new Exception("There is no Chrome, set the path of a browser in the variable LIVECHARTS_BROWSER");

        using var server = new HttpListener();
        var url = $"http://localhost:{Random.Shared.Next(20000, 60000)}/";
        server.Prefixes.Add(url);
        server.Start();

        var profile = Directory.CreateTempSubdirectory("livecharts-browser").FullName;
        using var process = Process.Start(browser,
            ["--headless=new", "--no-first-run", "--no-sandbox", $"--user-data-dir={profile}", $"{url}{page}"]);

        try
        {
            return await Serve(server, respond).WaitAsync(TimeSpan.FromMinutes(2));
        }
        finally
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            Directory.Delete(profile, true);
        }
    }

    private static async Task<byte[]> Serve(HttpListener server, Func<string, byte[], byte[]?> respond)
    {
        while (true)
        {
            var context = await server.GetContextAsync();
            var path = Uri.UnescapeDataString(context.Request.Url!.AbsolutePath).TrimStart('/');

            using var body = new MemoryStream();
            await context.Request.InputStream.CopyToAsync(body);

            var file = Path.Combine(AppContext.BaseDirectory, "Page", Path.GetFileName(path));
            var response = path == "end" ? [] : respond(path, body.ToArray());
            if (response is null && File.Exists(file)) response = await File.ReadAllBytesAsync(file);
            if (response is null) context.Response.StatusCode = 404;

            context.Response.ContentType = Path.GetExtension(path) switch
            {
                ".html" => "text/html",
                ".js" or ".mjs" => "text/javascript",
                ".json" => "application/json",
                ".wasm" => "application/wasm",
                _ => "application/octet-stream"
            };
            context.Response.KeepAlive = false;
            context.Response.ContentLength64 = response?.Length ?? 0;
            await context.Response.OutputStream.WriteAsync(response ?? []);
            context.Response.Close();

            if (path == "end") return body.ToArray();
        }
    }
}
