using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

namespace Searchus.Benchmarks;

/// <summary>Full search over 100 000 path-like strings: the performance target is at most 16 ms per query.</summary>
[MemoryDiagnoser]
public class SearchBenchmarks
{
    private static readonly string[] Words =
    [
        "src", "temp", "dir", "obs", "docs", "bin", "obj", "Release", "Debug", "packages", "Searchus", "Avalonia",
        "Blazor", "components", "assets", "images", "config", "settings", "users", "data", "cache", "logs",
    ];

    private readonly FuzzySearcher<string> _searcher = new(s => s);
    private string[] _items = [];

    [Params("drobs", "src cfg", "x")]
    public string Query { get; set; } = "";

    [GlobalSetup]
    public void Setup() => _items = CreateItems(100_000);

    [Benchmark]
    public int Search() => _searcher.Search(_items, Query).Count;

    public static string[] CreateItems(int count)
    {
        var random = new Random(42);
        var items = new string[count];
        for (var i = 0; i < count; i++)
        {
            var depth = random.Next(2, 7);
            var parts = new string[depth];
            for (var d = 0; d < depth; d++)
            {
                parts[d] = Words[random.Next(Words.Length)] + (random.Next(4) == 0 ? "-" + Words[random.Next(Words.Length)] : "");
            }

            items[i] = @"d:\" + string.Join(@"\", parts) + @"\file" + i + ".txt";
        }

        return items;
    }

    public static void Main(string[] args) => BenchmarkSwitcher.FromAssembly(typeof(SearchBenchmarks).Assembly).Run(args);
}
