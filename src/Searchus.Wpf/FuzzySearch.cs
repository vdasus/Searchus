using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace Searchus.Wpf;

/// <summary>
/// Attached behavior that adds fzf-style fuzzy search to an editable <see cref="ComboBox"/>:
/// <c>&lt;ComboBox IsEditable="True" ItemsSource="{Binding Items}" searchus:FuzzySearch.IsEnabled="True" /&gt;</c>
/// with <c>xmlns:searchus="https://github.com/vdasus/Searchus"</c>.
/// </summary>
/// <remarks>
/// As the user types, the default view of <see cref="ItemsControl.ItemsSource"/> is filtered and sorted by score with
/// <see cref="FuzzyCollectionView.Apply"/>, and the drop-down opens. The source must be an <see cref="System.Collections.IList"/>
/// (its default view is a <see cref="ListCollectionView"/>); other controls bound to the same source share that view.
/// The item text comes from <see cref="ItemsControl.DisplayMemberPath"/>, else <see cref="TextSearch.TextPathProperty"/>,
/// else <see cref="object.ToString"/>. Built-in <see cref="ItemsControl.IsTextSearchEnabled"/> is turned off.
/// </remarks>
public static class FuzzySearch
{
    /// <summary>Identifies the <c>IsEnabled</c> attached property.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(FuzzySearch), new PropertyMetadata(false, OnIsEnabledChanged));

    private static readonly DependencyProperty IsUpdatingProperty = DependencyProperty.RegisterAttached(
        "IsUpdating", typeof(bool), typeof(FuzzySearch), new PropertyMetadata(false));

    /// <summary>Gets whether fuzzy search is on for <paramref name="comboBox"/>.</summary>
    public static bool GetIsEnabled(ComboBox comboBox) =>
        (bool)(comboBox ?? throw new ArgumentNullException(nameof(comboBox))).GetValue(IsEnabledProperty);

    /// <summary>Turns fuzzy search on or off for <paramref name="comboBox"/>. Off restores the unfiltered view.</summary>
    public static void SetIsEnabled(ComboBox comboBox, bool value) =>
        (comboBox ?? throw new ArgumentNullException(nameof(comboBox))).SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ComboBox comboBox)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            comboBox.IsTextSearchEnabled = false;
            comboBox.AddHandler(TextBoxBase.TextChangedEvent, (TextChangedEventHandler)OnTextChanged);
        }
        else
        {
            comboBox.RemoveHandler(TextBoxBase.TextChangedEvent, (TextChangedEventHandler)OnTextChanged);
            if (GetView(comboBox) is { } view)
            {
                FuzzyCollectionView.Apply(view, null);
            }
        }
    }

    private static void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var comboBox = (ComboBox)sender;
        if (e.OriginalSource is not TextBox textBox || (bool)comboBox.GetValue(IsUpdatingProperty) || GetView(comboBox) is not { } view)
        {
            return;
        }

        var text = textBox.Text;
        // The text was set by picking an item: keep the list as it is.
        if (comboBox.SelectedItem is { } selected && GetText(comboBox, selected) == text)
        {
            return;
        }

        var caret = textBox.CaretIndex;
        comboBox.SetValue(IsUpdatingProperty, true);
        try
        {
            FuzzyCollectionView.Apply(view, text, item => GetText(comboBox, item));
            // Filtering out the selected item can change the text; keep what the user typed.
            if (textBox.Text != text)
            {
                textBox.Text = text;
            }

            if (text.Length > 0 && view.Count > 0 && comboBox.IsKeyboardFocusWithin)
            {
                comboBox.IsDropDownOpen = true;
            }

            textBox.Select(Math.Min(caret, text.Length), 0);
        }
        finally
        {
            comboBox.SetValue(IsUpdatingProperty, false);
        }
    }

    private static ListCollectionView? GetView(ComboBox comboBox) =>
        comboBox.ItemsSource is null ? null : CollectionViewSource.GetDefaultView(comboBox.ItemsSource) as ListCollectionView;

    private static string? GetText(ComboBox comboBox, object? item)
    {
        var path = comboBox.DisplayMemberPath;
        if (string.IsNullOrEmpty(path))
        {
            path = TextSearch.GetTextPath(comboBox);
        }

        if (string.IsNullOrEmpty(path))
        {
            return item?.ToString();
        }

        // shortcut: plain dotted property paths only (no indexers or attached properties); use a Binding when needed.
        var value = item;
        foreach (var name in path.Split('.'))
        {
            if (value is null)
            {
                return null;
            }

            value = TypeDescriptor.GetProperties(value)[name]?.GetValue(value);
        }

        return value?.ToString();
    }
}
