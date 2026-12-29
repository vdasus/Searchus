namespace Searchus.WinForms;

/// <summary>
/// Fuzzy search attached to an editable <see cref="ComboBox"/>. Created by
/// <see cref="FuzzySearch.Attach{T}(ComboBox, IEnumerable{T}, Func{T, string?}[])"/>; dispose it to detach.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public sealed class FuzzyComboBoxBinding<T> : IDisposable
{
    private readonly ComboBox _comboBox;
    private readonly FuzzyFilter<T> _filter;
    private bool _disposed;

    internal FuzzyComboBoxBinding(ComboBox comboBox, FuzzySearcher<T> searcher, IEnumerable<T> items)
    {
        _comboBox = comboBox ?? throw new ArgumentNullException(nameof(comboBox));
        _filter = new FuzzyFilter<T>(searcher, items ?? throw new ArgumentNullException(nameof(items)));
        Fill(_filter.Apply(null));
        _comboBox.TextUpdate += OnTextUpdate;
    }

    /// <summary>
    /// The items to search. Setting it refills the drop-down for the current text. A selected item that is also in the
    /// new items stays selected.
    /// </summary>
    public IReadOnlyList<T> Items
    {
        get => _filter.Items;
        set
        {
            var selected = _comboBox.SelectedItem;
            var caret = _comboBox.SelectionStart;
            _filter.Items = value;
            Refresh(open: false);
            if (selected is T item && _filter.Items.Contains(item))
            {
                if (!_comboBox.Items.Contains(selected))
                {
                    // The selectors do not search the text the combo box shows, so that text did not find the item.
                    Fill(_filter.Apply(null));
                }

                _comboBox.SelectedItem = selected;
                _comboBox.Select(Math.Min(caret, _comboBox.Text.Length), 0);
            }
        }
    }

    /// <summary>Stops filtering. The combo box keeps its current items.</summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _comboBox.TextUpdate -= OnTextUpdate;
        }
    }

    private void OnTextUpdate(object? sender, EventArgs e) => Refresh(open: true);

    private void Refresh(bool open)
    {
        var text = _comboBox.Text;
        var caret = _comboBox.SelectionStart;
        var results = _filter.Apply(text);
        Fill(results);

        if (open)
        {
            // Opening the drop-down selects the matching item and its text; the typed text is restored below.
            _comboBox.DroppedDown = results.Count > 0 && text.Length > 0;
            // WinForms hides the mouse cursor while the drop-down opens from the keyboard.
            Cursor.Current = Cursors.Default;
        }

        if (_comboBox.Text != text)
        {
            _comboBox.Text = text;
        }

        _comboBox.SelectionStart = Math.Min(caret, text.Length);
        _comboBox.SelectionLength = 0;
    }

    private void Fill(IReadOnlyList<FuzzyResult<T>> results)
    {
        // WinForms item collections reject null.
        var items = results.Select(r => (object?)r.Item).Where(item => item is not null).ToArray();

        _comboBox.BeginUpdate();
        try
        {
            _comboBox.Items.Clear();
            _comboBox.Items.AddRange(items!);
        }
        finally
        {
            _comboBox.EndUpdate();
        }
    }
}
