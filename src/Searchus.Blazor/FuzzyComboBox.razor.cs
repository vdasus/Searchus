using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;

namespace Searchus.Blazor;

/// <summary>
/// A text input with a drop-down list of fuzzy matches (fzf-style), best match first, with matched characters
/// highlighted. Keyboard: ArrowDown opens the list and moves down, ArrowUp moves up, Enter selects, Escape closes.
/// </summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <remarks>
/// Works in Server, WebAssembly and Auto render modes without JavaScript interop.
/// Style it with the CSS variables <c>--searchus-bg</c>, <c>--searchus-fg</c>, <c>--searchus-border</c>,
/// <c>--searchus-accent</c>, <c>--searchus-active-bg</c>, <c>--searchus-highlight</c> and <c>--searchus-list-max-height</c>.
/// </remarks>
public partial class FuzzyComboBox<TItem>
{
    private static readonly IReadOnlyList<FuzzyResult<TItem>> NoResults = [];

    private readonly string _listId = $"searchus-{Guid.NewGuid():N}";
    private FuzzyFilter<TItem>? _filter;
    private Func<TItem, string?>? _textSelector;
    private Func<TItem, string?>[]? _searchFields;
    private Virtualize<FuzzyResult<TItem>>? _virtualize;
    private IReadOnlyList<FuzzyResult<TItem>> _results = NoResults;
    private int _active = -1;
    private bool _open;
    private string _text = string.Empty;
    private TItem? _value;
    private bool _valueSeen;

    /// <summary>The items to choose from.</summary>
    [Parameter]
    public IEnumerable<TItem>? Items { get; set; }

    /// <summary>Returns the text that is searched, shown in the list and put into the input after a selection. Default: <see cref="object.ToString"/>.</summary>
    [Parameter]
    public Func<TItem, string?>? TextSelector { get; set; }

    /// <summary>More texts to search besides <see cref="TextSelector"/>. An item matches when any field matches; the list shows the best-matching field.</summary>
    [Parameter]
    public Func<TItem, string?>[]? SearchFields { get; set; }

    /// <summary>The selected item. Use <c>@bind-Value</c> for two-way binding.</summary>
    [Parameter]
    public TItem? Value { get; set; }

    /// <summary>Raised when the user selects an item.</summary>
    [Parameter]
    public EventCallback<TItem?> ValueChanged { get; set; }

    /// <summary>The placeholder text of the input.</summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>Renders one row of the list. Default: the matched text with matched characters in <c>&lt;mark class="searchus-match"&gt;</c>.</summary>
    [Parameter]
    public RenderFragment<FuzzyResult<TItem>>? ItemTemplate { get; set; }

    /// <summary>Disables the input.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Attributes applied to the input element, for example <c>id</c>, <c>aria-label</c> or <c>title</c>.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private bool IsOpen => _open && _results.Count > 0;

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (_filter is null || _textSelector != TextSelector || _searchFields != SearchFields)
        {
            _textSelector = TextSelector;
            _searchFields = SearchFields;
            _filter = new FuzzyFilter<TItem>(new FuzzySearcher<TItem>([TextOf, .. SearchFields ?? []]));
        }

        // Copy the items on every parameter update: the parent may have changed the same collection instance.
        _filter.Items = Items?.ToList() ?? [];
        if (_open)
        {
            var previousIndex = _active;
            var previous = previousIndex >= 0 ? _results[previousIndex] : null;
            Filter();
            if (previous is not null)
            {
                RestoreActive(previous.Item, previousIndex);
            }
        }

        if (!_valueSeen || !EqualityComparer<TItem?>.Default.Equals(_value, Value))
        {
            _valueSeen = true;
            _value = Value;
            _text = _value is null ? string.Empty : TextOf(_value) ?? string.Empty;
        }
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync() =>
        // Virtualize keeps the rows it has already loaded until it is told to read them again.
        _open && _virtualize is not null ? _virtualize.RefreshDataAsync() : Task.CompletedTask;

    /// <summary>Keeps the row the user moved to when the parent renders again, so that Enter selects what was highlighted.</summary>
    private void RestoreActive(TItem item, int previousIndex)
    {
        var comparer = EqualityComparer<TItem>.Default;
        if (previousIndex < _results.Count && comparer.Equals(_results[previousIndex].Item, item))
        {
            _active = previousIndex;
            return;
        }

        for (var i = 0; i < _results.Count; i++)
        {
            if (comparer.Equals(_results[i].Item, item))
            {
                _active = i;
                return;
            }
        }
    }

    private string? TextOf(TItem item) => TextSelector is null ? item?.ToString() : TextSelector(item);

    private string OptionId(FuzzyResult<TItem> result) => $"{_listId}-{result.Index}";

    private bool IsActive(FuzzyResult<TItem> result) => _active >= 0 && _active < _results.Count && _results[_active].Index == result.Index;

    private void Filter()
    {
        _results = _filter!.Apply(_text);
        _active = _results.Count > 0 ? 0 : -1;
    }

    private async Task RefreshListAsync()
    {
        Filter();
        if (_virtualize is not null)
        {
            await _virtualize.RefreshDataAsync();
        }
    }

    private ValueTask<ItemsProviderResult<FuzzyResult<TItem>>> ProvideResults(ItemsProviderRequest request)
    {
        var results = _results;
        var count = Math.Max(0, Math.Min(request.Count, results.Count - request.StartIndex));
        var page = Enumerable.Range(request.StartIndex, count).Select(i => results[i]);
        return ValueTask.FromResult(new ItemsProviderResult<FuzzyResult<TItem>>(page, results.Count));
    }

    private async Task OpenAsync()
    {
        if (Disabled || _open)
        {
            return;
        }

        _open = true;
        await RefreshListAsync();
    }

    private void Close()
    {
        // Free text is not a value: leaving the input restores the text of the selected item.
        _open = false;
        _results = NoResults;
        _active = -1;
        _text = _value is null ? string.Empty : TextOf(_value) ?? string.Empty;
    }

    private async Task OnInputAsync(ChangeEventArgs e)
    {
        _text = e.Value as string ?? string.Empty;
        _open = true;
        await RefreshListAsync();
    }

    private async Task OnKeyDownAsync(KeyboardEventArgs e)
    {
        switch (e.Key)
        {
            case "ArrowDown" when !_open:
                await OpenAsync();
                break;
            case "ArrowDown" when _results.Count > 0:
                _active = Math.Min(_active + 1, _results.Count - 1);
                break;
            case "ArrowUp" when _results.Count > 0:
                _active = Math.Max(_active - 1, 0);
                break;
            case "Enter" when IsOpen:
                await SelectAsync(_results[_active].Item);
                break;
            case "Escape":
                Close();
                break;
        }
    }

    private async Task SelectAsync(TItem item)
    {
        _value = item;
        Close();
        await ValueChanged.InvokeAsync(item);
    }
}
