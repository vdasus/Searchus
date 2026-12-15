using Searchus.Internal;

namespace Searchus;

/// <summary>
/// A parsed fuzzy query. Terms are separated by white space; a text matches when every term matches it
/// as a subsequence (characters in order, gaps allowed). The score is the sum of the term scores (fzf scoring).
/// </summary>
/// <remarks>Instances are immutable and thread-safe.</remarks>
public sealed class FuzzyQuery
{
    /// <summary>
    /// Queries are cut to this many characters. Longer text is never a real search, and each term costs a pass
    /// over every item, so an unbounded query (for example sent by a client of a server-side UI) costs seconds of CPU.
    /// </summary>
    public const int MAX_LENGTH = 256;

    private static readonly char[] Separators = [' ', '\t', '\r', '\n'];
    private readonly Term[] _terms;

    private FuzzyQuery(string text, FuzzyOptions options, Term[] terms)
    {
        Text = text;
        Options = options;
        _terms = terms;
    }

    /// <summary>The query text as given, cut to <see cref="MAX_LENGTH"/> characters.</summary>
    public string Text { get; }

    /// <summary>The options the query was parsed with.</summary>
    public FuzzyOptions Options { get; }

    /// <summary>True when the query has no terms: it matches every text with score 0.</summary>
    public bool IsEmpty => _terms.Length == 0;

    /// <summary>Parses a query.</summary>
    /// <param name="text">The query; null or white space gives an empty query. Characters after <see cref="MAX_LENGTH"/> are ignored.</param>
    /// <param name="options">Matching options; <see cref="FuzzyOptions.Default"/> when null.</param>
    public static FuzzyQuery Parse(string? text, FuzzyOptions? options = null)
    {
        text ??= string.Empty;
        if (text.Length > MAX_LENGTH)
        {
            text = text.Substring(0, MAX_LENGTH);
        }

        options ??= FuzzyOptions.Default;

        // A repeated term cannot change which texts match; scoring it twice only costs time.
        var parts = text.Split(Separators, StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToArray();
        var terms = new Term[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            var caseSensitive = options.CaseSensitivity switch
            {
                CaseSensitivity.Respect => true,
                CaseSensitivity.Ignore => false,
                _ => HasUpper(part),
            };
            terms[i] = new Term(CharText.Normalize(part, caseSensitive, options.FoldDiacritics), caseSensitive);
        }

        return new FuzzyQuery(text, options, terms);
    }

    /// <summary>Returns true when <paramref name="text"/> matches the query.</summary>
    public bool IsMatch(string? text) => TryScore(text, out _);

    /// <summary>Scores <paramref name="text"/> against the query. Higher is better.</summary>
    /// <returns>False when the text does not match.</returns>
    public bool TryScore(string? text, out int score) => Evaluate(text ?? string.Empty, null, out score);

    /// <summary>
    /// Returns the indexes of the characters of <paramref name="text"/> that the query matched, in ascending order,
    /// or null when the text does not match.
    /// </summary>
    public IReadOnlyList<int>? GetPositions(string? text)
    {
        var positions = new List<int>();
        if (!Evaluate(text ?? string.Empty, positions, out _))
        {
            return null;
        }

        if (_terms.Length > 1)
        {
            positions.Sort();
            positions = positions.Distinct().ToList();
        }

        return positions;
    }

    /// <summary>
    /// True when every text that matches this query also matches <paramref name="previous"/>,
    /// so results of the previous query can be filtered instead of the whole list.
    /// </summary>
    internal bool IsRefinementOf(FuzzyQuery previous) =>
        Options == previous.Options && Text.StartsWith(previous.Text, StringComparison.Ordinal);

    private bool Evaluate(string text, List<int>? positions, out int score)
    {
        score = 0;
        foreach (var term in _terms)
        {
            if (!FzfAlgorithm.Match(text, term.Pattern, term.CaseSensitive, Options.FoldDiacritics, out var termScore, positions))
            {
                score = 0;
                return false;
            }

            score += termScore;
        }

        return true;
    }

    private static bool HasUpper(string s)
    {
        foreach (var c in s)
        {
            if (char.IsUpper(c))
            {
                return true;
            }
        }

        return false;
    }

    private readonly struct Term(string pattern, bool caseSensitive)
    {
        public string Pattern { get; } = pattern;

        public bool CaseSensitive { get; } = caseSensitive;
    }
}
