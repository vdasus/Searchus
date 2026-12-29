using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;

namespace Searchus.Blazor.Tests;

public sealed class FuzzyComboBoxTests : BunitContext
{
    private static readonly string[] Fruits = ["xaxxp", "apple", "banana"];

    private sealed record Person(string Name, string City);

    private IRenderedComponent<FuzzyComboBox<string>> RenderFruits(Action<string?>? onChanged = null) =>
        Render<FuzzyComboBox<string>>(ps => ps
            .Add(p => p.Items, Fruits)
            .Add(p => p.ValueChanged, (string? v) => onChanged?.Invoke(v)));

    private static string[] OptionTexts(IRenderedComponent<FuzzyComboBox<string>> cut) =>
        cut.FindAll("[role=option]").Select(o => o.TextContent.Trim()).ToArray();

    private static IElement Input(IRenderedComponent<FuzzyComboBox<string>> cut) => cut.Find("input");

    [Fact]
    [Trait("Category", "Filtering")]
    public void Typing_filters_and_orders_by_score()
    {
        var cut = RenderFruits();

        Input(cut).Input("ap");

        OptionTexts(cut).Should().Equal("apple", "xaxxp");
    }

    [Fact]
    [Trait("Category", "Filtering")]
    public void Empty_query_shows_all_items_in_original_order()
    {
        var cut = RenderFruits();

        Input(cut).Click();

        OptionTexts(cut).Should().Equal(Fruits);
    }

    [Fact]
    [Trait("Category", "Filtering")]
    public void Search_fields_are_searched_and_best_field_is_shown()
    {
        Person[] people = [new("Ona", "Vilnius"), new("Petras", "Kaunas")];
        var cut = Render<FuzzyComboBox<Person>>(ps => ps
            .Add(p => p.Items, people)
            .Add(p => p.TextSelector, p => p.Name)
            .Add(p => p.SearchFields, [p => p.City]));

        cut.Find("input").Input("kaun");

        cut.FindAll("[role=option]").Select(o => o.TextContent.Trim()).Should().Equal("Kaunas");
    }

    [Fact]
    [Trait("Category", "Rendering")]
    public void Matched_characters_are_highlighted()
    {
        var cut = RenderFruits();

        Input(cut).Input("ap");

        var apple = cut.FindAll("[role=option]")[0];
        apple.QuerySelectorAll("mark.searchus-match").Select(m => m.TextContent).Should().Equal("ap");
        apple.TextContent.Trim().Should().Be("apple");
    }

    [Fact]
    [Trait("Category", "Rendering")]
    public void Custom_item_template_is_used()
    {
        var cut = Render<FuzzyComboBox<string>>(ps => ps
            .Add(p => p.Items, Fruits)
            .Add(p => p.ItemTemplate, r => $"<b class=\"custom\">{r.Item}:{r.Positions.Count}</b>"));

        Input(cut).Input("ap");

        cut.FindAll("b.custom").Select(b => b.TextContent).Should().Equal("apple:2", "xaxxp:2");
        cut.FindAll("mark").Should().BeEmpty();
    }

    [Fact]
    [Trait("Category", "Keyboard")]
    public void Arrow_keys_move_active_option_and_enter_selects()
    {
        string? selected = null;
        var cut = RenderFruits(v => selected = v);
        var input = Input(cut);

        input.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        input.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        input.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        input.KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });

        var active = cut.Find("[role=option][aria-selected=true]");
        active.TextContent.Trim().Should().Be("apple");
        Input(cut).GetAttribute("aria-activedescendant").Should().Be(active.Id);

        Input(cut).KeyDown(new KeyboardEventArgs { Key = "Enter" });

        selected.Should().Be("apple");
        Input(cut).GetAttribute("value").Should().Be("apple");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
    }

    [Fact]
    [Trait("Category", "Keyboard")]
    public void Escape_closes_the_list()
    {
        var cut = RenderFruits();
        Input(cut).Input("a");
        Input(cut).GetAttribute("aria-expanded").Should().Be("true");

        Input(cut).KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.FindAll("[role=listbox]").Should().BeEmpty();
        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    [Trait("Category", "Mouse")]
    public void Mouse_down_on_option_selects_it()
    {
        string? selected = null;
        var cut = RenderFruits(v => selected = v);
        Input(cut).Input("a");

        cut.FindAll("[role=option]").Single(o => o.TextContent.Trim() == "banana").MouseDown();

        selected.Should().Be("banana");
        Input(cut).GetAttribute("value").Should().Be("banana");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
    }

    [Fact]
    [Trait("Category", "Binding")]
    public void Value_sets_text_and_focus_out_restores_it()
    {
        var cut = Render<FuzzyComboBox<string>>(ps => ps
            .Add(p => p.Items, Fruits)
            .Add(p => p.Value, "banana"));
        Input(cut).GetAttribute("value").Should().Be("banana");

        Input(cut).Input("xyz-typed");
        cut.Find(".searchus-combobox").FocusOut();

        Input(cut).GetAttribute("value").Should().Be("banana");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
    }

    [Fact]
    [Trait("Category", "Filtering")]
    [Trait("Priority", "High")]
    public void Items_added_to_the_same_collection_are_found_after_rerender()
    {
        var items = new List<string> { "apple", "banana" };
        var cut = Render<FuzzyComboBox<string>>(ps => ps.Add(p => p.Items, items));

        items.Add("cherry");
        cut.Render(ps => ps.Add(p => p.Items, items));
        Input(cut).Input("cher");

        OptionTexts(cut).Should().Equal("cherry");
    }

    [Fact]
    [Trait("Category", "Filtering")]
    [Trait("Priority", "High")]
    public void Items_changed_while_the_list_is_open_are_shown_and_enter_selects_the_highlighted_row()
    {
        string? selected = null;
        var cut = RenderFruits(v => selected = v);
        Input(cut).Click();
        Input(cut).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        string[] items = ["zero", .. Fruits];
        cut.Render(ps => ps.Add(p => p.Items, items));

        OptionTexts(cut).Should().Equal(items);
        cut.Find("[role=option][aria-selected=true]").TextContent.Trim().Should().Be("apple");
        Input(cut).KeyDown(new KeyboardEventArgs { Key = "Enter" });
        selected.Should().Be("apple");
    }

    [Fact]
    [Trait("Category", "Keyboard")]
    [Trait("Priority", "High")]
    public void Parent_render_keeps_the_active_row_among_equal_items()
    {
        string[] items = ["same", "same", "other"];
        var cut = Render<FuzzyComboBox<string>>(ps => ps.Add(p => p.Items, items));
        Input(cut).Click();
        Input(cut).KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        var activeId = Input(cut).GetAttribute("aria-activedescendant");

        cut.Render(ps => ps.Add(p => p.Items, items));

        activeId.Should().EndWith("-1");
        Input(cut).GetAttribute("aria-activedescendant").Should().Be(activeId);
    }
}
