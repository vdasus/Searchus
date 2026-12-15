# Searchus

> **Status: under development. Not ready for use.**
> There is no working code and no published package yet. The API, package names and behaviour
> may change at any time without notice. Do not use it in production.

fzf-style fuzzy search for .NET user interfaces: combo boxes, lists, data grids — anywhere a UI
has a search field. Typing `drobs` finds `d:\temt\dir-obs\`.

## Planned packages

| Package | Contents |
|---------|----------|
| `Searchus` | UI-independent core: matching, scoring, ranking, match positions for highlighting |
| `Searchus.WinForms` | Adapters for ComboBox, ListBox, `DataGridView` / `BindingSource` |
| `Searchus.Wpf` | ComboBox behavior, `ICollectionView` filtering and sorting |
| `Searchus.Avalonia` | Ready-made fuzzy combo box; `ItemFilter` for `AutoCompleteBox` |
| `Searchus.Blazor` | Ready-made fuzzy combo box (Server, WebAssembly, Auto) |

## Credits

The matching algorithm is planned as a port of the one in [fzf](https://github.com/junegunn/fzf)
by Junegunn Choi, MIT license. Searchus is not affiliated with or endorsed by the fzf project.

## Disclaimer

This software is provided "as is", without warranty of any kind, express or implied, including
but not limited to the warranties of merchantability, fitness for a particular purpose and
non-infringement. The author accepts no responsibility or liability for any damage, data loss or
other consequences arising from its use. You use it entirely at your own risk. See [LICENSE](LICENSE).

## License

[MIT](LICENSE) © vdasus
