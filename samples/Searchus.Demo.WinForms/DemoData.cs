namespace Searchus.Demo.WinForms;

/// <summary>A row of the demo grid.</summary>
public sealed record FileRow(string Name, string Path);

internal static class DemoData
{
    private static readonly string[] Words =
    [
        "src", "docs", "temp", "dir-obs", "projects", "reports", "backup", "assets", "build", "config",
        "users", "shared", "archive", "images", "scripts", "tests", "release", "vendor", "data", "logs",
    ];

    private static readonly string[] Extensions = [".cs", ".md", ".json", ".xml", ".txt", ".png"];

    /// <summary>Generates <paramref name="count"/> path-like strings; the same every run.</summary>
    public static List<string> Paths(int count)
    {
        var random = new Random(42);
        var paths = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var depth = random.Next(2, 6);
            var parts = new string[depth];
            for (var d = 0; d < depth; d++)
            {
                parts[d] = Words[random.Next(Words.Length)];
            }

            paths.Add($"{(char)('c' + random.Next(3))}:\\{string.Join("\\", parts)}\\file{i}{Extensions[random.Next(Extensions.Length)]}");
        }

        return paths;
    }

    public static List<FileRow> Rows(IEnumerable<string> paths) =>
        paths.Select(p => new FileRow(System.IO.Path.GetFileName(p), System.IO.Path.GetDirectoryName(p) ?? string.Empty)).ToList();
}
