namespace Searchus;

/// <summary>Shortcuts for searching plain strings.</summary>
public static class Fuzzy
{
    private static readonly FuzzySearcher<string> StringSearcher = new(s => s);

    /// <summary>Returns true when <paramref name="text"/> matches <paramref name="query"/> with default options.</summary>
    public static bool IsMatch(string? query, string? text) => FuzzyQuery.Parse(query).IsMatch(text);

    /// <summary>Searches strings with default options, best first.</summary>
    public static IReadOnlyList<FuzzyResult<string>> Search(IEnumerable<string> items, string? query) => StringSearcher.Search(items, query);
}
