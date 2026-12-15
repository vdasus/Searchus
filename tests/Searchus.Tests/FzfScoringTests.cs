namespace Searchus.Tests;

[Trait("Category", "Unit")]
[Trait("Area", "Algorithm")]
public class FzfScoringTests
{
    private static readonly FuzzyOptions IgnoreCase = new() { CaseSensitivity = CaseSensitivity.Ignore };

    // Expected scores and match spans from fzf's algo_test.go (FuzzyMatchV2, case-insensitive, forward).
    [Theory]
    [Trait("Priority", "High")]
    [InlineData("fooBarbaz1", "oBZ", 2, 8, 49)]
    [InlineData("foo bar baz", "fbb", 0, 8, 78)]
    [InlineData("/AutomatorDocument.icns", "rdoc", 9, 12, 79)]
    [InlineData("/man1/zshcompctl.1", "zshc", 6, 9, 109)]
    [InlineData("/.oh-my-zsh/cache", "zshc", 8, 12, 102)]
    [InlineData("ab0123 456", "12356", 3, 9, 88)]
    [InlineData("abc123 456", "12356", 3, 9, 108)]
    [InlineData("foo/bar/baz", "fbb", 0, 8, 76)]
    [InlineData("fooBarBaz", "fbb", 0, 6, 74)]
    [InlineData("foo barbaz", "fbb", 0, 7, 69)]
    [InlineData("fooBar Baz", "foob", 0, 3, 114)]
    [InlineData("xFoo-Bar Baz", "foo-b", 1, 5, 124)]
    public void Score_and_span_match_fzf(string text, string pattern, int first, int last, int expectedScore)
    {
        var query = FuzzyQuery.Parse(pattern, IgnoreCase);

        query.TryScore(text, out var score).Should().BeTrue();
        var positions = query.GetPositions(text)!;

        score.Should().Be(expectedScore);
        positions.Should().HaveCount(pattern.Length);
        positions[0].Should().Be(first);
        positions[positions.Count - 1].Should().Be(last);
    }

    [Theory]
    [InlineData(@"d:\temt\dir-obs\", "drobs")]
    [InlineData("fooBarBaz", "fbb")]
    [InlineData("/.oh-my-zsh/cache", "zshc")]
    public void Matched_positions_spell_the_pattern(string text, string pattern)
    {
        var positions = FuzzyQuery.Parse(pattern).GetPositions(text)!;

        new string(positions.Select(i => char.ToLowerInvariant(text[i])).ToArray()).Should().Be(pattern);
        positions.Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void Prefers_word_boundaries_over_first_occurrence()
    {
        // "obs" also appears as a subsequence earlier, but the boundary after '-' scores higher.
        var positions = FuzzyQuery.Parse("obs").GetPositions("bobsled-obs")!;

        positions.Should().Equal(8, 9, 10);
    }

    [Fact]
    public void Long_text_falls_back_to_greedy_matching_and_still_matches()
    {
        var text = "x" + new string('a', 120_000) + "yz";
        var query = FuzzyQuery.Parse("xyz");

        query.IsMatch(text).Should().BeTrue();
        query.GetPositions(text).Should().Equal(0, 120_001, 120_002);
    }
}
