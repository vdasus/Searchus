using Searchus.Internal;

namespace Searchus;

/// <summary>
/// Keeps a list of items and the results of the current query. When a new query extends the previous one
/// (the user typed more characters), only the previous results are searched again.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <remarks>Not thread-safe: use one instance per search box.</remarks>
public sealed class FuzzyFilter<T>
{
    private IReadOnlyList<T> _items;
    private FuzzyQuery? _query;
    private ResultList<T> _results = ResultList<T>.Empty;

    /// <summary>Creates a filter over <paramref name="items"/>.</summary>
    public FuzzyFilter(FuzzySearcher<T> searcher, IEnumerable<T>? items = null)
    {
        Searcher = searcher ?? throw new ArgumentNullException(nameof(searcher));
        _items = items?.ToList() ?? [];
    }

    /// <summary>The searcher used for matching.</summary>
    public FuzzySearcher<T> Searcher { get; }

    /// <summary>The items to search. Setting it clears the cached results; call <see cref="Apply"/> again.</summary>
    public IReadOnlyList<T> Items
    {
        get => _items;
        set
        {
            _items = value?.ToList() ?? [];
            _query = null;
            _results = ResultList<T>.Empty;
        }
    }

    /// <summary>The last applied query text, or an empty string.</summary>
    public string Query => _query?.Text ?? string.Empty;

    /// <summary>The results of the last applied query.</summary>
    public IReadOnlyList<FuzzyResult<T>> Results => _results;

    /// <summary>Applies <paramref name="query"/> and returns the results, best first.</summary>
    public IReadOnlyList<FuzzyResult<T>> Apply(string? query)
    {
        var parsed = Searcher.Parse(query);
        var previous = _query;
        _results = previous is not null && !previous.IsEmpty && parsed.IsRefinementOf(previous)
            ? Searcher.SearchCore(_items, _results.Entries, _results.Count, parsed)
            : Searcher.SearchCore(_items, null, 0, parsed);
        _query = parsed;
        return _results;
    }
}
