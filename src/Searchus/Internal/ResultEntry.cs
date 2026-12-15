namespace Searchus.Internal;

/// <summary>A match kept as a value, so that a search allocates one array instead of one object per match.</summary>
internal readonly struct ResultEntry<T>(T item, string text, int index, int score, int field)
{
    public T Item { get; } = item;

    public string Text { get; } = text;

    public int Index { get; } = index;

    public int Score { get; } = score;

    public int Field { get; } = field;

    /// <summary>
    /// A key whose ascending order is: score descending, then text length ascending, then original index ascending.
    /// Bits: 21 for the score (clamped to ±2^20), 16 for the length (clamped), 27 for the index.
    /// </summary>
    public static ulong SortKey(ResultEntry<T> e)
    {
        const int SCORE_LIMIT = 1 << 20;
        var score = Math.Max(-SCORE_LIMIT, Math.Min(SCORE_LIMIT - 1, e.Score));
        var length = Math.Min(e.Text.Length, ushort.MaxValue);
        return ((ulong)(SCORE_LIMIT - 1 - score) << 43) | ((ulong)length << 27) | ((ulong)e.Index & ((1UL << 27) - 1));
    }
}
