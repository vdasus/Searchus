using System.Buffers;
using Searchus.Internal;

namespace Searchus;

/// <summary>
/// Searches items by one or more text fields. Results are ordered by score (descending), then by the length of the
/// matched text (shorter first), then by the original order.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <remarks>Instances are immutable and thread-safe.</remarks>
public sealed class FuzzySearcher<T>
{
    private readonly Func<T, string?>[] _selectors;

    /// <summary>Creates a searcher with default options.</summary>
    /// <param name="selectors">Text fields to search; at least one. An item's score is its best field's score.</param>
    public FuzzySearcher(params Func<T, string?>[] selectors)
        : this(FuzzyOptions.Default, selectors)
    {
    }

    /// <summary>Creates a searcher.</summary>
    /// <param name="options">Matching options.</param>
    /// <param name="selectors">Text fields to search; at least one. An item's score is its best field's score.</param>
    public FuzzySearcher(FuzzyOptions options, params Func<T, string?>[] selectors)
    {
        if (selectors is null || selectors.Length == 0)
        {
            throw new ArgumentException("At least one text selector is required.", nameof(selectors));
        }

        Options = options ?? throw new ArgumentNullException(nameof(options));
        _selectors = (Func<T, string?>[])selectors.Clone();
    }

    /// <summary>The matching options.</summary>
    public FuzzyOptions Options { get; }

    /// <summary>Parses <paramref name="query"/> with this searcher's options.</summary>
    public FuzzyQuery Parse(string? query) => FuzzyQuery.Parse(query, Options);

    /// <summary>Returns the items that match <paramref name="query"/>, best first. An empty query returns every item in original order.</summary>
    public IReadOnlyList<FuzzyResult<T>> Search(IEnumerable<T> items, string? query) => Search(items, Parse(query));

    /// <summary>Returns the items that match <paramref name="query"/>, best first. An empty query returns every item in original order.</summary>
    /// <remarks>The returned list creates its <see cref="FuzzyResult{T}"/> objects on first access, so reading only the visible rows is cheap.</remarks>
    public IReadOnlyList<FuzzyResult<T>> Search(IEnumerable<T> items, FuzzyQuery query)
    {
        if (items is null)
        {
            throw new ArgumentNullException(nameof(items));
        }

        if (query is null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        return SearchCore(items as IReadOnlyList<T> ?? items.ToList(), null, query);
    }

    /// <summary>Scores one item. Returns null when it does not match.</summary>
    /// <param name="item">The item.</param>
    /// <param name="query">The query.</param>
    /// <param name="index">The value for <see cref="FuzzyResult{T}.Index"/>.</param>
    public FuzzyResult<T>? Match(T item, FuzzyQuery query, int index = 0)
    {
        if (query is null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        return TryMatch(item, index, query, out var e) ? new FuzzyResult<T>(e.Item, e.Index, e.Score, e.Field, e.Text, query) : null;
    }

    /// <summary>Searches <paramref name="items"/>, or only the items at <paramref name="candidates"/> when given.</summary>
    internal ResultList<T> SearchCore(IReadOnlyList<T> items, ResultEntry<T>[]? candidates, int candidateCount, FuzzyQuery query)
    {
        var count = candidates is null ? items.Count : candidateCount;
        var pool = ArrayPool<ResultEntry<T>>.Shared;
        var scratch = pool.Rent(Math.Max(count, 1));
        try
        {
            var found = 0;
            for (var i = 0; i < count; i++)
            {
                var index = candidates is null ? i : candidates[i].Index;
                var item = candidates is null ? items[i] : candidates[i].Item;
                if (TryMatch(item, index, query, out var entry))
                {
                    scratch[found++] = entry;
                }
            }

            var sorted = new ResultEntry<T>[found];
            if (query.IsEmpty || found < 2)
            {
                Array.Copy(scratch, sorted, found);
                return new ResultList<T>(sorted, found, query);
            }

            // Sorting packed primitive keys is several times faster than sorting the entries with a comparer.
            var keys = ArrayPool<ulong>.Shared.Rent(found);
            var slots = ArrayPool<int>.Shared.Rent(found);
            for (var i = 0; i < found; i++)
            {
                keys[i] = ResultEntry<T>.SortKey(scratch[i]);
                slots[i] = i;
            }

            Array.Sort(keys, slots, 0, found);
            for (var i = 0; i < found; i++)
            {
                sorted[i] = scratch[slots[i]];
            }

            ArrayPool<ulong>.Shared.Return(keys);
            ArrayPool<int>.Shared.Return(slots);
            return new ResultList<T>(sorted, found, query);
        }
        finally
        {
            pool.Return(scratch, clearArray: true);
        }
    }

    private ResultList<T> SearchCore(IReadOnlyList<T> items, ResultEntry<T>[]? candidates, FuzzyQuery query) =>
        SearchCore(items, candidates, 0, query);

    private bool TryMatch(T item, int index, FuzzyQuery query, out ResultEntry<T> entry)
    {
        if (query.IsEmpty)
        {
            entry = new ResultEntry<T>(item, _selectors[0](item) ?? string.Empty, index, 0, 0);
            return true;
        }

        var bestScore = int.MinValue;
        var bestField = -1;
        string? bestText = null;
        for (var f = 0; f < _selectors.Length; f++)
        {
            var text = _selectors[f](item) ?? string.Empty;
            if (query.TryScore(text, out var score) && score > bestScore)
            {
                bestScore = score;
                bestField = f;
                bestText = text;
            }
        }

        entry = bestField < 0 ? default : new ResultEntry<T>(item, bestText!, index, bestScore, bestField);
        return bestField >= 0;
    }
}
