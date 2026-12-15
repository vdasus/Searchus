using AutoFixture;

namespace Searchus.Tests;

[Trait("Category", "Unit")]
[Trait("Area", "Filter")]
public class FuzzyFilterTests
{
    private static readonly FuzzySearcher<string> Searcher = new(s => s);

    [Fact]
    [Trait("Priority", "High")]
    public void Incremental_results_equal_a_full_search_at_every_keystroke()
    {
        var fixture = new Fixture();
        var items = fixture.CreateMany<string>(500).Concat([@"d:\temt\dir-obs\", "Dir Obs", "drobs"]).ToList();
        var filter = new FuzzyFilter<string>(Searcher, items);

        foreach (var query in new[] { "d", "dr", "dro", "drob", "drobs", "drobs ", "drobs \\", "D", "Dr", "", "a", "ab" })
        {
            var incremental = filter.Apply(query);
            var full = Searcher.Search(items, query);

            incremental.Select(r => (r.Index, r.Score)).Should().Equal(full.Select(r => (r.Index, r.Score)), "query '{0}'", query);
        }
    }

    [Fact]
    public void Narrowing_query_searches_only_previous_results()
    {
        var calls = 0;
        var searcher = new FuzzySearcher<string>(s => { calls++; return s; });
        var filter = new FuzzyFilter<string>(searcher, ["abc", "abd", "xyz"]);

        filter.Apply("a");
        calls = 0;
        filter.Apply("ab");

        calls.Should().Be(2);
        filter.Results.Select(r => r.Item).Should().Equal("abc", "abd");
    }

    [Fact]
    public void Setting_items_resets_results()
    {
        var filter = new FuzzyFilter<string>(Searcher, ["abc"]);
        filter.Apply("a");

        filter.Items = ["xa", "b"];

        filter.Results.Should().BeEmpty();
        filter.Apply("a").Select(r => r.Item).Should().Equal("xa");
    }
}
