using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Data;
using Searchus.Wpf;

namespace Searchus.Windows.Tests;

[Trait("Category", "UI")]
[Trait("Area", "Wpf")]
public sealed class WpfTests
{
    [Fact]
    [Trait("Priority", "High")]
    public void Attached_behavior_filters_and_sorts_combo_box_view_as_user_types() => Sta.Run(() =>
    {
        var items = new ObservableCollection<string>(TestData.Strings);
        var (combo, textBox) = CreateCombo(items);

        combo.IsTextSearchEnabled.Should().BeFalse();

        textBox.Text = "abc";

        CollectionViewSource.GetDefaultView(items).Cast<string>().Should().Equal(TestData.AbcOrder);
        textBox.Text.Should().Be("abc");
    });

    [Fact]
    public void Attached_behavior_uses_display_member_path() => Sta.Run(() =>
    {
        var items = TestData.Rows.ToList();
        var (_, textBox) = CreateCombo(items, nameof(Row.Path));

        textBox.Text = "drobs";

        // "drobs" is only in the Name of one row; by Path only "report" matches.
        CollectionViewSource.GetDefaultView(items).Cast<Row>().Select(r => r.Name).Should().Equal("report");
    });

    [Fact]
    public void Disabling_behavior_restores_view_and_stops_filtering() => Sta.Run(() =>
    {
        var items = TestData.Strings.ToList();
        var (combo, textBox) = CreateCombo(items);
        textBox.Text = "abc";

        FuzzySearch.SetIsEnabled(combo, false);
        textBox.Text = "zzz";

        CollectionViewSource.GetDefaultView(items).Cast<string>().Should().Equal(TestData.Strings);
    });

    [Fact]
    [Trait("Priority", "High")]
    public void Collection_view_helper_filters_and_sorts_by_score_then_clears() => Sta.Run(() =>
    {
        var view = new ListCollectionView(TestData.Strings.ToList());

        FuzzyCollectionView.Apply(view, "abc").Should().Be(3);
        view.Cast<string>().Should().Equal(TestData.AbcOrder);

        FuzzyCollectionView.Apply(view, "").Should().Be(4);
        view.Cast<string>().Should().Equal(TestData.Strings);
    });

    [Fact]
    public void Collection_view_helper_searches_all_selectors() => Sta.Run(() =>
    {
        var view = new ListCollectionView(TestData.Rows.ToList());

        FuzzyCollectionView.Apply(view, "drobs", o => ((Row)o!).Name, o => ((Row)o!).Path);

        view.Cast<Row>().Select(r => r.Name).Should().Equal("drobs", "report");
    });

    private static (ComboBox Combo, TextBox TextBox) CreateCombo(System.Collections.IEnumerable items, string? displayMemberPath = null)
    {
        var combo = new ComboBox { IsEditable = true, ItemsSource = items, DisplayMemberPath = displayMemberPath };
        FuzzySearch.SetIsEnabled(combo, true);
        // Initialization loads the theme style (and the template) without showing a window.
        combo.BeginInit();
        combo.EndInit();
        combo.ApplyTemplate();
        var textBox = combo.Template?.FindName("PART_EditableTextBox", combo) as TextBox;
        textBox.Should().NotBeNull("the default ComboBox template has an editable text box");
        return (combo, textBox!);
    }
}
