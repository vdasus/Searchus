# Searchus

> **Status: early development (0.x). Not ready for production use.**
> The API, package names and behaviour may change in any 0.x release without notice.
> See the [Disclaimer](#disclaimer).

[![CI](https://github.com/vdasus/Searchus/actions/workflows/ci.yml/badge.svg)](https://github.com/vdasus/Searchus/actions/workflows/ci.yml)

fzf-style fuzzy search for .NET user interfaces: combo boxes, lists, data grids — anywhere a UI
has a search field. Typing `drobs` finds `d:\temt\dir-obs\`.

![Blazor demo: fuzzy search over 10 000 paths and over cities by name or country](https://raw.githubusercontent.com/vdasus/Searchus/main/docs/demo.gif)

## Packages

| Package | Targets | Contents |
|---------|---------|----------|
| `Searchus` | `netstandard2.0`, `net10.0` | UI-independent core: matching, scoring, ranking, match positions for highlighting |
| `Searchus.WinForms` | `net462`, `net10.0-windows` | Fuzzy filtering for `ComboBox`, `ListBox`, `BindingSource` / `DataGridView` |
| `Searchus.Wpf` | `net462`, `net10.0-windows` | Attached behavior for editable `ComboBox`; `ListCollectionView` filter and sort |
| `Searchus.Avalonia` | `net10.0` | `FuzzyComboBox` control; fuzzy `ItemFilter` for `AutoCompleteBox` |
| `Searchus.Blazor` | `net10.0` | `FuzzyComboBox<TItem>` component (Server, WebAssembly, Auto; no JS interop) |

## How matching works

- A query term matches when its characters appear in the text in the same order, gaps allowed.
  Typos are not forgiven: `drpbs` does not find `dir-obs`.
- Scoring is a port of [fzf](https://github.com/junegunn/fzf)'s algorithm: bonuses for the start of a word,
  after separators (`\ / - _ . :`), camelCase humps and consecutive characters.
- Space separates terms; all terms must match, in any order: `obs dir`.
- Smart case: case-insensitive unless the term contains an uppercase letter.
- Diacritics are folded by default: `kaunas` finds `Kaunąs`, `ёлка` finds `елка`.
- Results are ordered by score, then shorter text, then original order.
- Queries are cut to 256 characters (`FuzzyQuery.MAX_LENGTH`); repeated terms count once.

## Usage

### Core

```csharp
using Searchus;

Fuzzy.IsMatch("drobs", @"d:\temt\dir-obs\");                     // true

var searcher = new FuzzySearcher<Person>(p => p.Name, p => p.City); // best field wins
foreach (var r in searcher.Search(people, "viln"))
    Console.WriteLine($"{r.Item.Name} {r.Score} {r.Text}");          // r.Positions / r.Segments for highlighting

var filter = new FuzzyFilter<Person>(searcher, people);              // incremental: typing more searches only previous results
var results = filter.Apply(searchBox.Text);
```

### WinForms

```csharp
using Searchus.WinForms;

using var comboSearch = FuzzySearch.Attach(comboBox, paths);         // DropDownStyle.DropDown
using var gridSearch = FuzzySearch.Attach(searchTextBox, bindingSource, rows,
    r => r.Name, r => r.Path);                                       // dataGridView.DataSource = bindingSource
```

Rows of the searched grid can be edited, but not added or deleted through the grid: it shows a temporary list of matches,
and the next search would discard the change. Change your own list and set `gridSearch.Items`.

### WPF

```xml
<Window xmlns:searchus="https://github.com/vdasus/Searchus">
  <ComboBox IsEditable="True" ItemsSource="{Binding Paths}" searchus:FuzzySearch.IsEnabled="True" />
</Window>
```

```csharp
var view = (ListCollectionView)CollectionViewSource.GetDefaultView(Rows);
FuzzyCollectionView.Apply(view, searchBox.Text, r => ((FileRow)r!).Name, r => ((FileRow)r!).Path);
```

### Avalonia

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceInclude Source="avares://Searchus.Avalonia/Themes/Generic.axaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>

<s:FuzzyComboBox xmlns:s="using:Searchus.Avalonia" ItemsSource="{Binding Paths}"
                 SelectedItem="{Binding SelectedPath}" PlaceholderText="Search paths" />
```

```csharp
peopleBox.TextSelector = item => ((Person)item!).Name;
autoCompleteBox.ItemFilter = FuzzyFilters.Create();                  // filters only; keeps source order
```

### Blazor

```razor
@using Searchus.Blazor

<FuzzyComboBox TItem="Person" Items="people" TextSelector="p => p.Name"
               SearchFields="cityField" @bind-Value="selected"
               Placeholder="Search people..." aria-label="Person" />

@code {
    // Keep SearchFields in a field: a new array on each render rebuilds the searcher.
    // Items may be changed in place (Add/Remove); the component rereads them on every parameter update.
    private static readonly Func<Person, string?>[] cityField = [p => p.City];
}
```

The styles come with the app's CSS isolation bundle (`{YourAssembly}.styles.css`). Theme it with CSS variables:
`--searchus-bg`, `--searchus-fg`, `--searchus-border`, `--searchus-accent`, `--searchus-active-bg`,
`--searchus-highlight`, `--searchus-list-max-height`.

### MudBlazor

`Searchus.Blazor` is not needed: call the core from `MudAutocomplete.SearchFunc`, so the field keeps the MudBlazor look.

```razor
<MudAutocomplete T="Person" @bind-Value="selected" SearchFunc="SearchPeople"
                 ToStringFunc="p => p?.Name" Label="Person" />

@code {
    private readonly FuzzySearcher<Person> searcher = new(p => p.Name, p => p.City);

    private Task<IEnumerable<Person>> SearchPeople(string? text, CancellationToken token) =>
        Task.FromResult(searcher.Search(people, text).Select(r => r.Item));
}
```

To highlight matches, render `r.Segments` in `ItemTemplate`; `samples/Searchus.Demo.MudBlazor` shows how.
`ItemTemplate` gets only the item, so the sample keeps the last results in a dictionary keyed by item.
Equal items (duplicate strings, records with equal values) share a key: build it with `DistinctBy(r => r.Item)` or `TryAdd`, not a bare `ToDictionary`.

## Performance

Full search over 100 000 path-like strings, single thread, BenchmarkDotNet short job on a 4-core machine:
one term 13–17 ms, two terms about 24 ms. Typing more characters searches only the previous results.
Run `dotnet run -c Release --project benchmarks/Searchus.Benchmarks`.

## Known limitations (0.1.0)

- No typo tolerance; no extended fzf syntax (`'exact`, `^prefix`, `suffix$`, `!not`, `|`).
- Controls: single selection only; no free-text values; no asynchronous or server-side item sources.
- Avalonia `FuzzyComboBox` searches one text per item (join fields into one text to search several);
  `TextMemberPath` supports a single property, not a nested path.
- Blazor: the active row is not scrolled into view during keyboard navigation; inside a form, Enter also
  submits the form; no `ValueExpression` (EditForm validation).
- WPF behavior needs an `IList` items source (its default view is a `ListCollectionView`); other controls bound
  to the same source share the filtered view. A filter the application set on the view is kept; its sort is
  replaced by the score order while a query is active and restored afterwards. While a row is being edited or added,
  the search waits and the last query is applied when the edit ends. `DisplayMemberPath` supports
  plain dotted property paths.

## Credits

The matching algorithm is a port of the one in [fzf](https://github.com/junegunn/fzf)
by Junegunn Choi, MIT license. Searchus is not affiliated with or endorsed by the fzf project.

## Disclaimer

This software is provided "as is", without warranty of any kind, express or implied, including
but not limited to the warranties of merchantability, fitness for a particular purpose and
non-infringement. The author accepts no responsibility or liability for any damage, data loss or
other consequences arising from its use. You use it entirely at your own risk. See [LICENSE](LICENSE).

## License

[MIT](LICENSE) © vdasus
