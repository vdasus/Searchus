namespace Searchus.Tests;

[Trait("Category", "Unit")]
[Trait("Area", "Search")]
public class FuzzySearcherTests
{
    private sealed record Person(string Name, string City);

    [Fact]
    [Trait("Priority", "High")]
    public void Results_are_sorted_by_score_then_length_then_index()
    {
        string[] items = ["xx-foo-bar", "foobar", "f_o_o", "fooBar", "foo"];

        var results = Fuzzy.Search(items, "foo");

        // "foobar", "fooBar" and "foo" score the same (prefix match); the shortest comes first, then original order.
        results.Select(r => r.Item).Should().Equal("foo", "foobar", "fooBar", "xx-foo-bar", "f_o_o");
        results.Select(r => r.Score).Should().BeInDescendingOrder();
    }

    [Fact]
    public void Non_matching_items_are_excluded()
    {
        Fuzzy.Search(["alpha", "beta", "gamma"], "ga").Select(r => r.Item).Should().Equal("gamma");
    }

    [Fact]
    public void Empty_query_returns_all_items_in_original_order()
    {
        string[] items = ["c", "a", "b"];

        var results = Fuzzy.Search(items, "");

        results.Select(r => r.Item).Should().Equal(items);
        results.Select(r => r.Index).Should().Equal(0, 1, 2);
    }

    [Fact]
    [Trait("Priority", "High")]
    public void Best_field_wins_and_is_reported()
    {
        var searcher = new FuzzySearcher<Person>(p => p.Name, p => p.City);
        Person[] people = [new("Jonas", "Vilnius"), new("Vilma", "Kaunas")];

        var results = searcher.Search(people, "viln");

        results.Should().HaveCount(1);
        results[0].Item.Name.Should().Be("Jonas");
        results[0].FieldIndex.Should().Be(1);
        results[0].Text.Should().Be("Vilnius");
        results[0].Positions.Should().Equal(0, 1, 2, 3);
    }

    [Fact]
    public void Null_field_text_does_not_match_and_does_not_throw()
    {
        var searcher = new FuzzySearcher<Person>(p => null, p => p.City);

        searcher.Search([new Person("A", "Riga")], "rig").Should().ContainSingle(r => r.FieldIndex == 1);
    }

    [Fact]
    public void Searcher_requires_a_selector()
    {
        var act = () => new FuzzySearcher<string>();

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Segments_split_text_into_matched_runs()
    {
        var result = Fuzzy.Search([@"d:\temt\dir-obs\"], "drobs").Single();

        result.Segments.Should().Equal(
            new HighlightSegment(@"d:\temt\", false),
            new HighlightSegment("d", true),
            new HighlightSegment("i", false),
            new HighlightSegment("r", true),
            new HighlightSegment("-", false),
            new HighlightSegment("obs", true),
            new HighlightSegment(@"\", false));
    }
}
