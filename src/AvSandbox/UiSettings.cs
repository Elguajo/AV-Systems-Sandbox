using System.Text.Json;

namespace AvSandbox;

// Per-user shell preferences only; the stand topology is never persisted here.
public sealed record UiSettings(double Scale = 1)
{
    public static readonly double[] Scales = { .75, .8, .9, 1, 1.1, 1.25 };
    private static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AvSandbox", "settings.json");

    public static double Snap(double scale) => Scales.MinBy(s => Math.Abs(s - scale));

    public static UiSettings Load()
    {
        try
        {
            var settings = File.Exists(FilePath) ? JsonSerializer.Deserialize<UiSettings>(File.ReadAllText(FilePath)) : null;
            return settings is null ? new() : settings with { Scale = Snap(settings.Scale) };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
