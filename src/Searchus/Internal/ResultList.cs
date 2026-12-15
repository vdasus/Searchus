using System.Collections;

namespace Searchus.Internal;

/// <summary>Search results that create <see cref="FuzzyResult{T}"/> objects only for the rows that are read.</summary>
internal sealed class ResultList<T>(ResultEntry<T>[] entries, int count, FuzzyQuery query) : IReadOnlyList<FuzzyResult<T>>
{
    private FuzzyResult<T>?[]? _cache;

    public static ResultList<T> Empty { get; } = new([], 0, FuzzyQuery.Parse(null));

    public ResultEntry<T>[] Entries { get; } = entries;

    public FuzzyQuery Query { get; } = query;

    public int Count { get; } = count;

    public FuzzyResult<T> this[int index]
    {
        get
        {
            if ((uint)index >= (uint)Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var cache = _cache ??= new FuzzyResult<T>?[Count];
            if (cache[index] is { } cached)
            {
                return cached;
            }

            var e = Entries[index];
            return cache[index] = new FuzzyResult<T>(e.Item, e.Index, e.Score, e.Field, e.Text, Query);
        }
    }

    public IEnumerator<FuzzyResult<T>> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return this[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
