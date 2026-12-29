using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Searchus.Avalonia;

/// <summary>
/// A text box with a drop-down list of fuzzy matches (fzf-style), best match first, with the matched characters
/// highlighted. Up/Down move through the list, Enter selects, Esc closes the list or restores the selected item's text.
/// </summary>
/// <remarks>
/// The default theme lives in <c>avares://Searchus.Avalonia/Themes/Generic.axaml</c>; merge it into the application
/// resources. Only items from <see cref="ItemsSource"/> can be selected: there are no free-text values.
/// </remarks>
[TemplatePart(PART_TEXT_BOX, typeof(TextBox))]
[TemplatePart(PART_LIST_BOX, typeof(ListBox))]
public class FuzzyComboBox : TemplatedControl
{
    /// <summary>Name of the text box template part.</summary>
    public const string PART_TEXT_BOX = "PART_TextBox";

    /// <summary>Name of the list box template part.</summary>
    public const string PART_LIST_BOX = "PART_ListBox";

    // Declared before ItemTemplateProperty, which uses it as the default value.
    /// <summary>
    /// The default item template: the result text with the matched characters in bold. Its data context is a
    /// <see cref="FuzzyResult{T}"/> of <see cref="object"/>.
    /// </summary>
    public static IDataTemplate DefaultItemTemplate { get; } = new FuncDataTemplate<FuzzyResult<object>>((_, _) =>
        new FuzzyHighlightTextBlock { [!FuzzyHighlightTextBlock.SegmentsProperty] = new Binding(nameof(FuzzyResult<object>.Segments)) });

    /// <summary>Defines the <see cref="ItemsSource"/> property.</summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<FuzzyComboBox, IEnumerable?>(nameof(ItemsSource));

    /// <summary>Defines the <see cref="TextSelector"/> property.</summary>
    public static readonly StyledProperty<Func<object?, string?>?> TextSelectorProperty =
        AvaloniaProperty.Register<FuzzyComboBox, Func<object?, string?>?>(nameof(TextSelector));

    /// <summary>Defines the <see cref="TextMemberPath"/> property.</summary>
    public static readonly StyledProperty<string?> TextMemberPathProperty =
        AvaloniaProperty.Register<FuzzyComboBox, string?>(nameof(TextMemberPath));

    /// <summary>Defines the <see cref="SelectedItem"/> property.</summary>
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<FuzzyComboBox, object?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="Text"/> property.</summary>
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<FuzzyComboBox, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="PlaceholderText"/> property.</summary>
    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<FuzzyComboBox, string?>(nameof(PlaceholderText));

    /// <summary>Defines the <see cref="MaxDropDownHeight"/> property.</summary>
    public static readonly StyledProperty<double> MaxDropDownHeightProperty =
        AvaloniaProperty.Register<FuzzyComboBox, double>(nameof(MaxDropDownHeight), 300);

    /// <summary>Defines the <see cref="IsDropDownOpen"/> property.</summary>
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<FuzzyComboBox, bool>(nameof(IsDropDownOpen), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Defines the <see cref="ItemTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<FuzzyComboBox, IDataTemplate?>(nameof(ItemTemplate), DefaultItemTemplate);

    /// <summary>Defines the <see cref="Results"/> property.</summary>
    public static readonly DirectProperty<FuzzyComboBox, IReadOnlyList<FuzzyResult<object>>> ResultsProperty =
        AvaloniaProperty.RegisterDirect<FuzzyComboBox, IReadOnlyList<FuzzyResult<object>>>(nameof(Results), o => o.Results);

    private readonly FuzzyFilter<object> _filter;
    private IReadOnlyList<FuzzyResult<object>> _results = [];
    private INotifyCollectionChanged? _observedSource;
    private bool _isAttached;
    private TextBox? _textBox;
    private ListBox? _listBox;
    private int _highlightedIndex = -1;
    private bool _syncingText;

    /// <summary>Creates the control.</summary>
    public FuzzyComboBox()
    {
        _filter = new FuzzyFilter<object>(new FuzzySearcher<object>(GetItemText));
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>The items to search. An <see cref="INotifyCollectionChanged"/> source is followed.</summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Returns the text of an item to search and show. Takes precedence over <see cref="TextMemberPath"/>.</summary>
    public Func<object?, string?>? TextSelector
    {
        get => GetValue(TextSelectorProperty);
        set => SetValue(TextSelectorProperty, value);
    }

    /// <summary>The name of the item property that holds the text. When neither this nor <see cref="TextSelector"/> is set, <see cref="object.ToString"/> is used.</summary>
    public string? TextMemberPath
    {
        get => GetValue(TextMemberPathProperty);
        set => SetValue(TextMemberPathProperty, value);
    }

    /// <summary>The selected item (two-way by default). Setting it shows the item's text.</summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>The text in the input box; it is the fuzzy query (two-way by default).</summary>
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>The text shown while the input box is empty.</summary>
    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>The maximum height of the drop-down list.</summary>
    public double MaxDropDownHeight
    {
        get => GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    /// <summary>Whether the drop-down list is open.</summary>
    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>The template of a drop-down row; its data context is a <see cref="FuzzyResult{T}"/> of <see cref="object"/>.</summary>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>The matches for the current <see cref="Text"/>, best first.</summary>
    public IReadOnlyList<FuzzyResult<object>> Results
    {
        get => _results;
        private set => SetAndRaise(ResultsProperty, ref _results, value);
    }

    /// <summary>The index in <see cref="Results"/> of the row that Enter selects, or -1.</summary>
    public int HighlightedIndex => _highlightedIndex;

    /// <summary>Selects the result at <paramref name="index"/> in <see cref="Results"/> and closes the drop-down list.</summary>
    /// <returns>False when <paramref name="index"/> is out of range.</returns>
    public bool Commit(int index)
    {
        if ((uint)index >= (uint)Results.Count)
        {
            return false;
        }

        var item = Results[index].Item;
        IsDropDownOpen = false;
        if (Equals(SelectedItem, item))
        {
            ShowSelectedItemText();
        }
        else
        {
            SelectedItem = item;
        }

        return true;
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_listBox is not null)
        {
            _listBox.Tapped -= OnListTapped;
            _listBox.ContainerPrepared -= OnRowPrepared;
        }

        _textBox = e.NameScope.Find<TextBox>(PART_TEXT_BOX);
        _listBox = e.NameScope.Find<ListBox>(PART_LIST_BOX);
        if (_listBox is not null)
        {
            _listBox.Tapped += OnListTapped;
            _listBox.ContainerPrepared += OnRowPrepared;
            _listBox.ItemsSource = new ResultsView(Results);
            _listBox.SelectedIndex = _highlightedIndex;
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty)
        {
            ObserveSource(change.GetNewValue<IEnumerable?>());
            ReloadItems();
        }
        else if (change.Property == TextSelectorProperty || change.Property == TextMemberPathProperty)
        {
            ReloadItems();
            ShowSelectedItemText();
        }
        else if (change.Property == SelectedItemProperty)
        {
            ShowSelectedItemText();
        }
        else if (change.Property == TextProperty)
        {
            UpdateResults();
            if (!_syncingText && (_textBox?.IsKeyboardFocusWithin ?? false))
            {
                IsDropDownOpen = true;
            }
        }
        else if (change.Property == IsDropDownOpenProperty && change.GetNewValue<bool>() && _highlightedIndex < 0)
        {
            Highlight(Results.Count > 0 ? 0 : -1);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// The control listens to <see cref="INotifyCollectionChanged"/> of <see cref="ItemsSource"/> only while it is in the
    /// visual tree, so a long-lived collection does not keep a closed window alive. Changes made meanwhile are picked up on attach.
    /// </remarks>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        Subscribe();
        ReloadItems();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Unsubscribe();
        _isAttached = false;
    }

    /// <inheritdoc />
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        if (!IsKeyboardFocusWithin)
        {
            IsDropDownOpen = false;
            ShowSelectedItemText();
        }
    }

    /// <summary>Returns the text of <paramref name="item"/> as searched and shown.</summary>
    protected virtual string? GetItemText(object? item)
    {
        if (item is null)
        {
            return null;
        }

        if (TextSelector is { } selector)
        {
            return selector(item);
        }

        // shortcut: reflection on a single property name, no nested paths; switch to compiled bindings if paths are needed.
        return TextMemberPath is { Length: > 0 } path
            ? item.GetType().GetProperty(path)?.GetValue(item)?.ToString()
            : item.ToString();
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down:
                e.Handled = true;
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                }
                else
                {
                    Highlight(Math.Min(_highlightedIndex + 1, Results.Count - 1));
                }

                break;
            case Key.Up:
                e.Handled = true;
                if (IsDropDownOpen)
                {
                    Highlight(Math.Max(_highlightedIndex - 1, Math.Min(0, Results.Count - 1)));
                }

                break;
            case Key.Enter when IsDropDownOpen:
                e.Handled = Commit(_highlightedIndex);
                break;
            case Key.Escape:
                e.Handled = true;
                if (IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                }
                else
                {
                    ShowSelectedItemText();
                }

                break;
        }
    }

    // A row that takes the focus on mouse down closes the list (see OnLostFocus) before the tap can select it.
    // Set here because styles of the control theme do not reach the rows: they are not its template children.
    private static void OnRowPrepared(object? sender, ContainerPreparedEventArgs e) => e.Container.Focusable = false;

    private void OnListTapped(object? sender, TappedEventArgs e)
    {
        // The scroll bar raises Tapped too: only a tap on a row selects.
        if (_listBox is not null
            && (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null
            && Commit(_listBox.SelectedIndex))
        {
            _textBox?.Focus();
        }
    }

    private void ObserveSource(IEnumerable? source)
    {
        Unsubscribe();
        _observedSource = source as INotifyCollectionChanged;
        Subscribe();
    }

    private void Subscribe()
    {
        if (_isAttached && _observedSource is not null)
        {
            _observedSource.CollectionChanged += OnSourceCollectionChanged;
        }
    }

    private void Unsubscribe()
    {
        if (_isAttached && _observedSource is not null)
        {
            _observedSource.CollectionChanged -= OnSourceCollectionChanged;
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => ReloadItems();

    private void ReloadItems()
    {
        var highlighted = _highlightedIndex >= 0 ? Results[_highlightedIndex].Item : null;
        var previousIndex = _highlightedIndex;
        _filter.Items = ItemsSource?.Cast<object?>().Where(static item => item is not null).ToList()!;
        UpdateResults();
        if (highlighted is not null && _highlightedIndex >= 0)
        {
            RestoreHighlight(highlighted, previousIndex);
        }
    }

    /// <summary>Keeps the row the user moved to when the source changes, so that Enter selects what was highlighted.</summary>
    private void RestoreHighlight(object item, int previousIndex)
    {
        if (previousIndex < Results.Count && Equals(Results[previousIndex].Item, item))
        {
            Highlight(previousIndex);
            return;
        }

        for (var i = 0; i < Results.Count; i++)
        {
            if (Equals(Results[i].Item, item))
            {
                Highlight(i);
                return;
            }
        }
    }

    private void UpdateResults()
    {
        Results = _filter.Apply(Text);
        if (_listBox is not null)
        {
            _listBox.ItemsSource = new ResultsView(Results);
        }

        _highlightedIndex = -1;
        Highlight(IsDropDownOpen && Results.Count > 0 ? 0 : -1);
    }

    private void Highlight(int index)
    {
        _highlightedIndex = index;
        if (_listBox is not null)
        {
            _listBox.SelectedIndex = index;
            if (index >= 0)
            {
                _listBox.ScrollIntoView(index);
            }
        }
    }

    private void ShowSelectedItemText()
    {
        _syncingText = true;
        try
        {
            SetCurrentValue(TextProperty, GetItemText(SelectedItem) ?? string.Empty);
            if (_textBox is not null)
            {
                _textBox.CaretIndex = _textBox.Text?.Length ?? 0;
            }
        }
        finally
        {
            _syncingText = false;
        }
    }
}
