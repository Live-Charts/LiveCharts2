namespace WinUISample;

/// <summary>
/// The samples of the index that this app compiled, the samples that need SkiaSharp only API
/// are excluded in the project file.
/// </summary>
public static class Win2DSamples
{
    public static string[] Available { get; } =
        [.. ViewModelsSamples.Index.Samples.Where(s => Type.GetType($"WinUISample.{s.Replace('/', '.')}.View") is not null)];
}
