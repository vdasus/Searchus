using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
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

    [Fact]
    [Trait("Priority", "High")]
    public void Collection_view_helper_keeps_and_restores_application_filter() => Sta.Run(() =>
    {
        var view = new ListCollectionView(TestData.Strings.ToList());
        Predicate<object> appFilter = o => (string)o != "abc";
        view.Filter = appFilter;

        FuzzyCollectionView.Apply(view, "abc").Should().Be(2);
        view.Cast<string>().Should().Equal("abc_x", "xaxbxc");

        FuzzyCollectionView.Apply(view, "abcx");
        FuzzyCollectionView.Apply(view, null).Should().Be(3);
        view.Filter.Should().BeSameAs(appFilter);
        view.Cast<string>().Should().Equal("xaxbxc", "zzz", "abc_x");
    });

    [Fact]
    public void Collection_view_helper_restores_application_sort_descriptions() => Sta.Run(() =>
    {
        var view = new ListCollectionView(TestData.Rows.ToList());
        view.SortDescriptions.Add(new System.ComponentModel.SortDescription(nameof(Row.Name), System.ComponentModel.ListSortDirection.Descending));

        FuzzyCollectionView.Apply(view, "a", o => ((Row)o!).Name);
        FuzzyCollectionView.Apply(view, "");

        view.Cast<Row>().Select(r => r.Name).Should().Equal("report", "drobs", "beta", "alpha");
    });

    [Fact]
    public void Collection_view_helper_restores_the_sort_the_application_set_last() => Sta.Run(() =>
    {
        var view = new ListCollectionView(TestData.Rows.ToList());
        view.SortDescriptions.Add(new System.ComponentModel.SortDescription(nameof(Row.Name), System.ComponentModel.ListSortDirection.Descending));
        FuzzyCollectionView.Apply(view, "a", o => ((Row)o!).Name);
        FuzzyCollectionView.Apply(view, "");

        view.SortDescriptions.Clear();
        view.SortDescriptions.Add(new System.ComponentModel.SortDescription(nameof(Row.Name), System.ComponentModel.ListSortDirection.Ascending));
        FuzzyCollectionView.Apply(view, "a", o => ((Row)o!).Name);
        FuzzyCollectionView.Apply(view, "");

        view.Cast<Row>().Select(r => r.Name).Should().Equal("alpha", "beta", "drobs", "report");
    });

    [Theory]
    [Trait("Priority", "High")]
    [InlineData(false)]
    [InlineData(true)]
    public void Collection_view_helper_waits_for_the_end_of_an_edit_and_applies_the_last_query(bool adding) => Sta.Run(() =>
    {
        var view = new ListCollectionView(new List<EditableRow> { new() { Name = "abc" }, new() { Name = "xyz" } });
        if (adding)
        {
            ((EditableRow)view.AddNew()).Name = "x_new";
        }
        else
        {
            view.EditItem(view.GetItemAt(0));
        }

        FuzzyCollectionView.Apply(view, "abc", o => ((EditableRow)o!).Name);
        FuzzyCollectionView.Apply(view, "x", o => ((EditableRow)o!).Name);
        (view.IsEditingItem || view.IsAddingNew).Should().BeTrue("the search must not end the user's edit");

        if (adding)
        {
            view.CommitNew();
        }
        else
        {
            view.CommitEdit();
        }

        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        view.Cast<EditableRow>().Select(r => r.Name).Should().Equal(adding ? ["xyz", "x_new"] : ["xyz"]);
    });

    [Fact]
    [Trait("Priority", "High")]
    public void A_query_applied_after_the_edit_is_not_replaced_by_the_postponed_one() => Sta.Run(() =>
    {
        var view = new ListCollectionView(new List<EditableRow> { new() { Name = "abc" }, new() { Name = "xyz" } });
        view.EditItem(view.GetItemAt(0));
        FuzzyCollectionView.Apply(view, "abc", o => ((EditableRow)o!).Name);
        view.CommitEdit();

        FuzzyCollectionView.Apply(view, "x", o => ((EditableRow)o!).Name);
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        view.Cast<EditableRow>().Select(r => r.Name).Should().Equal("xyz");
    });

    public sealed class EditableRow
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public void Collection_view_helper_shows_matching_items_added_while_query_is_active() => Sta.Run(() =>
    {
        var items = new ObservableCollection<string>(TestData.Strings);
        var view = new ListCollectionView(items);
        FuzzyCollectionView.Apply(view, "abc");

        items.Add("abc_new");
        items.Add("zzz_new");

        view.Cast<string>().Should().Contain("abc_new").And.NotContain("zzz_new");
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
