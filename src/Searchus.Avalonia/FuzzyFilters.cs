using Avalonia.Controls;

namespace Searchus.Avalonia;

/// <summary>Fuzzy filters for the built-in <see cref="AutoCompleteBox"/>.</summary>
public static class FuzzyFilters
{
    /// <summary>
    /// Creates a predicate for <see cref="AutoCompleteBox.ItemFilter"/> that keeps the items whose text matches the
    /// search text as an fzf-style fuzzy query. It filters only: <see cref="AutoCompleteBox"/> keeps the source order.
    /// </summary>
    /// <param name="textSelector">Returns an item's text; null uses <see cref="object.ToString"/>.</param>
    /// <param name="options">Matching options; null uses <see cref="FuzzyOptions.Default"/>.</param>
    /// <remarks>Each predicate caches the last parsed query; create one predicate per <see cref="AutoCompleteBox"/>.</remarks>
    public static AutoCompleteFilterPredicate<object?> Create(Func<object?, string?>? textSelector = null, FuzzyOptions? options = null)
    {
        textSelector ??= static item => item?.ToString();
        options ??= FuzzyOptions.Default;
        var last = FuzzyQuery.Parse(null, options);
        return (search, item) =>
        {
            if (!string.Equals(last.Text, search ?? string.Empty, StringComparison.Ordinal))
            {
                last = FuzzyQuery.Parse(search, options);
            }

            return last.IsMatch(textSelector(item));
        };
    }
}
