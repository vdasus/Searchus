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

    /// <summary>The items to search. Setting it refills the drop-down for the current text.</summary>
    public IReadOnlyList<T> Items
    {
        get => _filter.Items;
        set
        {
            _filter.Items = value;
            Refresh(open: false);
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
        var items = new object[results.Count];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = results[i].Item!;
        }

        _comboBox.BeginUpdate();
        try
        {
            _comboBox.Items.Clear();
            _comboBox.Items.AddRange(items);
        }
        finally
        {
            _comboBox.EndUpdate();
        }
    }
}
