using System.Text.Json;
using JavaScriptTests;

namespace JavaScriptPainterTests;

/// <summary>
/// The page that paints the frames, it sends the images back.
/// </summary>
public static class PainterPage
{
    /// <summary>The text that the browser measures.</summary>
    public const string Text = "AV office 12,345.67 é";

    private static readonly JsonSerializerOptions s_json = new(JsonSerializerDefaults.Web);

    /// <summary>Paints frames and measures a text, the images are PNG.</summary>
    /// <param name="frames">The frames.</param>
    /// <param name="family">The font of the text that it measures.</param>
    public static async Task<Result> Paint(Dictionary<string, byte[]> frames, string family)
    {
        var images = new Dictionary<string, byte[]>();

        var json = await Browser.Open("index.html", (path, body) =>
        {
            var name = path[(path.IndexOf('/') + 1)..];

            if (path == "work") return JsonSerializer.SerializeToUtf8Bytes(new { names = frames.Keys, family, text = Text }, s_json);
            if (path.StartsWith("frames/")) return frames[name];
            if (!path.StartsWith("images/")) return null;

            images[name] = body;
            return [];
        });

        var end = JsonSerializer.Deserialize<End>(json, s_json)!;
        return end.Error is null ? new(images, end.Texts!, end.Italics!) : throw new Exception(end.Error);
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
