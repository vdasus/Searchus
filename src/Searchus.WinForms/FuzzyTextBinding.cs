namespace Searchus.WinForms;

/// <summary>
/// Fuzzy search driven by the text of a text box: on every text change the matches, best first, go to a target
/// (a <see cref="ListBox"/> or a <see cref="BindingSource"/>). Created by <see cref="FuzzySearch"/>; dispose it to detach.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public sealed class FuzzyTextBinding<T> : IDisposable
{
    private readonly TextBoxBase _textBox;
    private readonly FuzzyFilter<T> _filter;
    private readonly Action<List<T>> _show;
    private bool _disposed;

    internal FuzzyTextBinding(TextBoxBase textBox, FuzzySearcher<T> searcher, IEnumerable<T> items, Action<List<T>> show)
    {
        _textBox = textBox ?? throw new ArgumentNullException(nameof(textBox));
        _filter = new FuzzyFilter<T>(searcher, items ?? throw new ArgumentNullException(nameof(items)));
        _show = show;
        Refresh();
        _textBox.TextChanged += OnTextChanged;
    }

    /// <summary>The items to search. Setting it shows the matches for the current text.</summary>
    public IReadOnlyList<T> Items
    {
        get => _filter.Items;
        set
        {
            _filter.Items = value;
            Refresh();
        }
    }

    /// <summary>Stops filtering. The target keeps the current matches.</summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _textBox.TextChanged -= OnTextChanged;
        }
    }

    private void OnTextChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        var results = _filter.Apply(_textBox.Text);
        var matches = new List<T>(results.Count);
        foreach (var result in results)
        {
            matches.Add(result.Item);
        }

        _show(matches);
    }
}
