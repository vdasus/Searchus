using System.Collections;
using System.Windows.Data;

namespace Searchus.Wpf;

/// <summary>Fuzzy filter and score sort for a <see cref="ListCollectionView"/>.</summary>
public static class FuzzyCollectionView
{
    /// <summary>
    /// Shows only the items of <paramref name="view"/> that match <paramref name="query"/>, best first, by setting
    /// <see cref="CollectionView.Filter"/> and <see cref="ListCollectionView.CustomSort"/>. An empty query clears both
    /// and restores the original order.
    /// </summary>
    /// <param name="view">The view, for example <c>(ListCollectionView)CollectionViewSource.GetDefaultView(list)</c>.</param>
    /// <param name="query">The query text.</param>
    /// <param name="selectors">Text fields to search. None: the item's <see cref="object.ToString"/>.</param>
    /// <returns>The number of matching items.</returns>
    public static int Apply(ListCollectionView view, string? query, params Func<object?, string?>[] selectors)
    {
        if (view is null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        var searcher = selectors is null || selectors.Length == 0
            ? new FuzzySearcher<object?>(item => item?.ToString())
            : new FuzzySearcher<object?>(selectors);
        var parsed = searcher.Parse(query);
        var items = view.SourceCollection.Cast<object?>().ToList();

        if (parsed.IsEmpty)
        {
            using (view.DeferRefresh())
            {
                view.Filter = null;
                view.CustomSort = null;
            }

            return items.Count;
        }

        var results = searcher.Search(items, parsed);
        // Equal items (duplicate strings) share the best rank.
        var rankByItem = new Dictionary<object, int>();
        for (var rank = 0; rank < results.Count; rank++)
        {
            var result = results[rank];
            if (result.Item is not null && !rankByItem.ContainsKey(result.Item))
            {
                rankByItem.Add(result.Item, rank);
            }
        }

        using (view.DeferRefresh())
        {
            view.Filter = item => item is not null && rankByItem.ContainsKey(item);
            view.CustomSort = new RankComparer(rankByItem);
        }

        return results.Count;
    }

    private sealed class RankComparer(Dictionary<object, int> ranks) : IComparer
    {
        public int Compare(object? x, object? y) => Rank(x).CompareTo(Rank(y));

        private int Rank(object? item) => item is not null && ranks.TryGetValue(item, out var rank) ? rank : int.MaxValue;
    }
}
