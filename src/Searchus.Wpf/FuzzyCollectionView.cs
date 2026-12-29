using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace Searchus.Wpf;

/// <summary>Fuzzy filter and score sort for a <see cref="ListCollectionView"/>.</summary>
public static class FuzzyCollectionView
{
    private static readonly ConditionalWeakTable<ListCollectionView, State> States = new();

    /// <summary>
    /// Shows only the items of <paramref name="view"/> that match <paramref name="query"/>, best first, by setting
    /// <see cref="CollectionView.Filter"/> and <see cref="ListCollectionView.CustomSort"/>.
    /// A filter the application set on the view is kept and combined with the fuzzy filter; the application's sort
    /// (<see cref="ListCollectionView.CustomSort"/> or <see cref="CollectionView.SortDescriptions"/>) is replaced by the
    /// score order while a query is active. An empty query restores the application's filter and sort.
    /// Items added to the source while a query is active are shown when they match.
    /// While an item of the view is being edited or added (<see cref="ListCollectionView.IsEditingItem"/>,
    /// <see cref="ListCollectionView.IsAddingNew"/>), a view cannot be filtered: the last query is applied when the edit ends.
    /// </summary>
    /// <param name="view">The view, for example <c>(ListCollectionView)CollectionViewSource.GetDefaultView(list)</c>.</param>
    /// <param name="query">The query text.</param>
    /// <param name="selectors">Text fields to search. None: the item's <see cref="object.ToString"/>.</param>
    /// <returns>The number of items the view shows.</returns>
    public static int Apply(ListCollectionView view, string? query, params Func<object?, string?>[] selectors)
    {
        if (view is null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        var state = States.GetValue(view, _ => new State());
        if (view.IsEditingItem || view.IsAddingNew)
        {
            // Ending the edit from here would discard the text typed in a DataGrid cell.
            state.ApplyAfterEdit(view, () => Apply(view, query, selectors!));
            return view.Count;
        }

        state.CancelPending();
        state.CaptureApplicationSettings(view);

        var searcher = selectors is null || selectors.Length == 0
            ? new FuzzySearcher<object?>(item => item?.ToString())
            : new FuzzySearcher<object?>(selectors);
        var parsed = searcher.Parse(query);

        if (parsed.IsEmpty)
        {
            using (view.DeferRefresh())
            {
                view.Filter = state.AppFilter;
                view.CustomSort = state.AppSort;
                foreach (var sort in state.AppSortDescriptions)
                {
                    view.SortDescriptions.Add(sort);
                }
            }

            state.Written(view);
            return view.Count;
        }

        var results = searcher.Search(view.SourceCollection.Cast<object?>().ToList(), parsed);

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

        var appFilter = state.AppFilter;
        using (view.DeferRefresh())
        {
            // An item that was not in the source when the query was applied was added since: match it now.
            view.Filter = item => item is not null
                && (appFilter is null || appFilter(item))
                && (rankByItem.ContainsKey(item) || searcher.Match(item, parsed) is not null);
            view.CustomSort = new RankComparer(rankByItem);
        }

        state.Written(view);
        return view.Count;
    }

    /// <summary>What the application set on a view, and what this class wrote last, to tell them apart.</summary>
    private sealed class State
    {
        private Predicate<object>? _writtenFilter;
        private IComparer? _writtenSort;
        private Action? _pending;
        private bool _waiting;
        private SortDescription[] _writtenSortDescriptions = [];

        public Predicate<object>? AppFilter { get; private set; }

        public IComparer? AppSort { get; private set; }

        public SortDescription[] AppSortDescriptions { get; private set; } = [];

        /// <summary>Runs <paramref name="apply"/> when the current edit of the view ends; a later call replaces it.</summary>
        public void ApplyAfterEdit(ListCollectionView view, Action apply)
        {
            _pending = apply;
            if (_waiting)
            {
                return;
            }

            _waiting = true;
            var source = (INotifyPropertyChanged)view;
            source.PropertyChanged += OnViewPropertyChanged;

            void OnViewPropertyChanged(object? sender, PropertyChangedEventArgs e)
            {
                if (view.IsEditingItem || view.IsAddingNew)
                {
                    return;
                }

                source.PropertyChanged -= OnViewPropertyChanged;
                _waiting = false;
                // The view raises the event in the middle of its commit: filter it only after that has finished.
                view.Dispatcher.BeginInvoke(new Action(() => _pending?.Invoke()));
            }
        }

        public void CancelPending() => _pending = null;

        /// <summary>A filter or sort that differs from what this class wrote last was set by the application.</summary>
        public void CaptureApplicationSettings(ListCollectionView view)
        {
            if (!ReferenceEquals(view.Filter, _writtenFilter))
            {
                AppFilter = view.Filter;
            }

            if (!ReferenceEquals(view.CustomSort, _writtenSort) || (view.CustomSort is null && !view.SortDescriptions.SequenceEqual(_writtenSortDescriptions)))
            {
                AppSort = view.CustomSort;
                AppSortDescriptions = view.CustomSort is null ? view.SortDescriptions.ToArray() : [];
            }
        }

        public void Written(ListCollectionView view)
        {
            _writtenFilter = view.Filter;
            _writtenSort = view.CustomSort;
            _writtenSortDescriptions = view.SortDescriptions.ToArray();
        }
    }

    private sealed class RankComparer(Dictionary<object, int> ranks) : IComparer
    {
        public int Compare(object? x, object? y) => Rank(x).CompareTo(Rank(y));

        private int Rank(object? item) => item is not null && ranks.TryGetValue(item, out var rank) ? rank : int.MaxValue;
    }
}
