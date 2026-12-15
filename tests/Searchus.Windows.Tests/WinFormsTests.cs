using System.Windows.Forms;
using Searchus.WinForms;

namespace Searchus.Windows.Tests;

[Trait("Category", "UI")]
[Trait("Area", "WinForms")]
public sealed class WinFormsTests
{
    [Fact]
    [Trait("Priority", "High")]
    public void Typing_in_combo_box_filters_and_sorts_items_and_keeps_text_and_caret() => Sta.Run(() =>
    {
        using var form = new Form();
        var combo = AddCombo(form);
        using var binding = FuzzySearch.Attach(combo, TestData.Strings);

        combo.Items.Cast<string>().Should().Equal(TestData.Strings);

        combo.Type("abc", caret: 1);

        combo.Items.Cast<string>().Should().Equal(TestData.AbcOrder);
        combo.Text.Should().Be("abc");
        combo.SelectionStart.Should().Be(1);
        combo.SelectionLength.Should().Be(0);
    });

    [Fact]
    public void Combo_box_searches_selected_fields() => Sta.Run(() =>
    {
        using var form = new Form();
        var combo = AddCombo(form);
        using var binding = FuzzySearch.Attach(combo, TestData.Rows, r => r.Name, r => r.Path);

        combo.Type("drobs", caret: 5);

        combo.Items.Cast<Row>().Select(r => r.Name).Should().Equal("drobs", "report");
    });

    [Fact]
    public void Setting_combo_items_refilters_for_current_text() => Sta.Run(() =>
    {
        using var form = new Form();
        var combo = AddCombo(form);
        using var binding = FuzzySearch.Attach(combo, TestData.Strings);
        combo.Type("abc", caret: 3);

        binding.Items = ["a_b_c", "none", "abc"];

        combo.Items.Cast<string>().Should().Equal("abc", "a_b_c");
        combo.Text.Should().Be("abc");
    });

    [Fact]
    public void Disposed_combo_binding_stops_filtering() => Sta.Run(() =>
    {
        using var form = new Form();
        var combo = AddCombo(form);
        var binding = FuzzySearch.Attach(combo, TestData.Strings);

        binding.Dispose();
        combo.Type("zzz", caret: 3);

        combo.Items.Cast<string>().Should().Equal(TestData.Strings);
    });

    [Fact]
    public void Typing_in_text_box_fills_list_box_with_sorted_matches() => Sta.Run(() =>
    {
        using var textBox = new TextBox();
        using var listBox = new ListBox();
        using var binding = FuzzySearch.Attach(textBox, listBox, TestData.Strings);

        listBox.Items.Cast<string>().Should().Equal(TestData.Strings);

        textBox.Text = "abc";

        listBox.Items.Cast<string>().Should().Equal(TestData.AbcOrder);
    });

    [Fact]
    [Trait("Priority", "High")]
    public void Typing_in_text_box_sets_binding_source_to_sorted_matches_across_fields() => Sta.Run(() =>
    {
        using var textBox = new TextBox();
        using var bindingSource = new BindingSource();
        using var binding = FuzzySearch.Attach(textBox, bindingSource, TestData.Rows, r => r.Name, r => r.Path);

        textBox.Text = "drobs";

        bindingSource.DataSource.Should().BeOfType<List<Row>>();
        bindingSource.Cast<Row>().Select(r => r.Name).Should().Equal("drobs", "report");

        binding.Items = [new Row("other", "o"), new Row("dir", @"x:\drobs")];

        bindingSource.Cast<Row>().Select(r => r.Name).Should().Equal("dir");
    });

    [Fact]
    public void Disposed_text_binding_stops_filtering() => Sta.Run(() =>
    {
        using var textBox = new TextBox();
        using var listBox = new ListBox();
        var binding = FuzzySearch.Attach(textBox, listBox, TestData.Strings);

        binding.Dispose();
        textBox.Text = "zzz";

        listBox.Items.Cast<string>().Should().Equal(TestData.Strings);
    });

    private static TypingComboBox AddCombo(Form form)
    {
        var combo = new TypingComboBox { DropDownStyle = ComboBoxStyle.DropDown };
        form.Controls.Add(combo);
        _ = combo.Handle;
        return combo;
    }

    private sealed class TypingComboBox : ComboBox
    {
        /// <summary>Simulates user input: sets the text and caret, then raises TextUpdate as a keystroke would.</summary>
        public void Type(string text, int caret)
        {
            Text = text;
            Select(caret, 0);
            OnTextUpdate(EventArgs.Empty);
        }
    }

    [Fact]
    public void Null_items_are_skipped_instead_of_throwing() => Sta.Run(() =>
    {
        using var form = new Form();
        var combo = AddCombo(form);
        var textBox = new TextBox();
        var listBox = new ListBox();
        form.Controls.Add(textBox);
        form.Controls.Add(listBox);
        string?[] items = ["abc", null, "abd"];

        using var comboBinding = FuzzySearch.Attach(combo, items);
        using var listBinding = FuzzySearch.Attach(textBox, listBox, items);

        combo.Items.Cast<string>().Should().Equal("abc", "abd");
        listBox.Items.Cast<string>().Should().Equal("abc", "abd");
    });
}
