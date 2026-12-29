using System.Collections;

namespace Searchus.WinForms;

/// <summary>
/// Attaches fzf-style fuzzy search to standard Windows Forms controls. Each method returns a binding;
/// dispose it to detach the search from the controls.
/// </summary>
public static class FuzzySearch
{
    /// <summary>
    /// Filters and sorts the drop-down of an editable <paramref name="comboBox"/> (<see cref="ComboBoxStyle.DropDown"/>)
    /// as the user types. The typed text and caret are kept, and the drop-down opens.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="comboBox">The combo box; its items are replaced by <paramref name="items"/>.</param>
    /// <param name="items">The items to search.</param>
    /// <param name="selectors">Text fields to search. None: the item's <see cref="object.ToString"/>.</param>
    public static FuzzyComboBoxBinding<T> Attach<T>(ComboBox comboBox, IEnumerable<T> items, params Func<T, string?>[] selectors) =>
        new(comboBox, CreateSearcher(selectors), items);

    /// <summary>Fills <paramref name="listBox"/> with the items that match the text of <paramref name="textBox"/>, best first.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="textBox">The search box.</param>
    /// <param name="listBox">The list box; its items are replaced by the matches.</param>
    /// <param name="items">The items to search.</param>
    /// <param name="selectors">Text fields to search. None: the item's <see cref="object.ToString"/>.</param>
    public static FuzzyTextBinding<T> Attach<T>(TextBoxBase textBox, ListBox listBox, IEnumerable<T> items, params Func<T, string?>[] selectors)
    {
        if (listBox is null)
        {
            throw new ArgumentNullException(nameof(listBox));
        }

        return new(textBox, CreateSearcher(selectors), items, matches =>
        {
            listBox.BeginUpdate();
            try
            {
                listBox.Items.Clear();
                listBox.Items.AddRange(matches.Cast<object?>().Where(item => item is not null).ToArray()!); // WinForms item collections reject null.
            }
            finally
            {
                listBox.EndUpdate();
            }
        });
    }

    /// <summary>
    /// Sets <see cref="BindingSource.DataSource"/> of <paramref name="bindingSource"/> to a <see cref="List{T}"/> of the items
    /// that match the text of <paramref name="textBox"/>, best first. Bind a <see cref="DataGridView"/> to the binding source
    /// and pass one selector per searched column. The list has a fixed size: rows can be edited but not added or deleted
    /// through the grid, because the next search would discard the change. Change your own list and set
    /// <see cref="FuzzyTextBinding{T}.Items"/> instead.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="textBox">The search box.</param>
    /// <param name="bindingSource">The binding source that receives the matches.</param>
    /// <param name="items">The items to search.</param>
    /// <param name="selectors">Text fields to search. None: the item's <see cref="object.ToString"/>.</param>
    public static FuzzyTextBinding<T> Attach<T>(TextBoxBase textBox, BindingSource bindingSource, IEnumerable<T> items, params Func<T, string?>[] selectors)
    {
        if (bindingSource is null)
        {
            throw new ArgumentNullException(nameof(bindingSource));
        }

        return new(textBox, CreateSearcher(selectors), items, matches => bindingSource.DataSource = new MatchList<T>(matches));
    }

    private static FuzzySearcher<T> CreateSearcher<T>(Func<T, string?>[]? selectors) =>
        selectors is null || selectors.Length == 0 ? new FuzzySearcher<T>(item => item?.ToString()) : new FuzzySearcher<T>(selectors);

    /// <summary>Tells <see cref="BindingSource"/> not to add or remove rows, while the rows themselves stay editable.</summary>
    private sealed class MatchList<T>(IEnumerable<T> matches) : List<T>(matches), IList
    {
        bool IList.IsFixedSize => true;
    }
}
