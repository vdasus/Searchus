namespace Searchus;

/// <summary>One matched item of a search.</summary>
/// <typeparam name="T">The item type.</typeparam>
public sealed class FuzzyResult<T>
{
    private readonly FuzzyQuery _query;
    private IReadOnlyList<int>? _positions;

    internal FuzzyResult(T item, int index, int score, int fieldIndex, string text, FuzzyQuery query)
    {
        Item = item;
        Index = index;
        Score = score;
        FieldIndex = fieldIndex;
        Text = text;
        _query = query;
    }

    /// <summary>The matched item.</summary>
    public T Item { get; }

    /// <summary>The position of the item in the searched sequence.</summary>
    public int Index { get; }

    /// <summary>The score; higher is better. Zero for an empty query.</summary>
    public int Score { get; }

    /// <summary>The index of the text selector whose text matched best.</summary>
    public int FieldIndex { get; }

    /// <summary>The text of the best-matching field.</summary>
    public string Text { get; }

    /// <summary>Indexes of the matched characters in <see cref="Text"/>, ascending. Computed on first access.</summary>
    public IReadOnlyList<int> Positions => _positions ??= _query.GetPositions(Text) ?? [];

    /// <summary><see cref="Text"/> split into matched and unmatched runs, for highlighting.</summary>
    public IReadOnlyList<HighlightSegment> Segments => HighlightSegment.Split(Text, Positions);

    /// <inheritdoc />
    public override string ToString() => Text;
}
