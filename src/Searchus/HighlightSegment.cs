namespace Searchus;

/// <summary>A run of text that is either all matched or all unmatched, for highlighting.</summary>
/// <param name="Text">The characters of the run.</param>
/// <param name="IsMatch">True when the query matched these characters.</param>
public readonly record struct HighlightSegment(string Text, bool IsMatch)
{
    /// <summary>Splits <paramref name="text"/> into matched and unmatched runs.</summary>
    /// <param name="text">The text that was matched.</param>
    /// <param name="positions">Matched character indexes in ascending order, as returned by <see cref="FuzzyQuery.GetPositions"/>.</param>
    public static IReadOnlyList<HighlightSegment> Split(string? text, IReadOnlyList<int>? positions)
    {
        text ??= string.Empty;
        if (positions is null || positions.Count == 0)
        {
            return text.Length == 0 ? [] : [new HighlightSegment(text, false)];
        }

        var segments = new List<HighlightSegment>();
        var start = 0;
        var i = 0;
        while (i < positions.Count)
        {
            var runStart = positions[i];
            var runEnd = runStart + 1;
            while (++i < positions.Count && positions[i] == runEnd)
            {
                runEnd++;
            }

            if (runStart > start)
            {
                segments.Add(new HighlightSegment(text.Substring(start, runStart - start), false));
            }

            segments.Add(new HighlightSegment(text.Substring(runStart, runEnd - runStart), true));
            start = runEnd;
        }

        if (start < text.Length)
        {
            segments.Add(new HighlightSegment(text.Substring(start), false));
        }

        return segments;
    }
}
