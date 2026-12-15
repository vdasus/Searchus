namespace Searchus;

/// <summary>How letter case affects matching.</summary>
public enum CaseSensitivity
{
    /// <summary>Case-insensitive unless the query term contains an uppercase letter (fzf "smart case").</summary>
    Smart,

    /// <summary>Always case-insensitive.</summary>
    Ignore,

    /// <summary>Always case-sensitive.</summary>
    Respect,
}

/// <summary>Options for fuzzy matching.</summary>
public sealed record FuzzyOptions
{
    /// <summary>The default options: smart case, diacritics folded.</summary>
    public static FuzzyOptions Default { get; } = new();

    /// <summary>How letter case affects matching. Default: <see cref="Searchus.CaseSensitivity.Smart"/>.</summary>
    public CaseSensitivity CaseSensitivity { get; init; } = CaseSensitivity.Smart;

    /// <summary>
    /// When true (default), letters match regardless of diacritics: <c>a</c> finds <c>ą</c>, <c>e</c> finds <c>ė</c>,
    /// <c>е</c> finds <c>ё</c>.
    /// </summary>
    public bool FoldDiacritics { get; init; } = true;
}
