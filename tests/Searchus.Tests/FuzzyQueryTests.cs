namespace Searchus.Tests;

[Trait("Category", "Unit")]
[Trait("Area", "Query")]
public class FuzzyQueryTests
{
    [Fact]
    [Trait("Priority", "High")]
    public void Abbreviation_finds_path()
    {
        Fuzzy.IsMatch("drobs", @"d:\temt\dir-obs\").Should().BeTrue();
    }

    [Theory]
    [InlineData("sbord", @"d:\temt\dir-obs\")]
    [InlineData("drpbs", @"d:\temt\dir-obs\")]
    [InlineData("abc", "ab")]
    public void Characters_out_of_order_or_missing_do_not_match(string query, string text)
    {
        Fuzzy.IsMatch(query, text).Should().BeFalse();
    }

    [Theory]
    [InlineData("dir", "DIR", true)]
    [InlineData("Dir", "dir", false)]
    [InlineData("Dir", "Dir", true)]
    public void Smart_case_is_sensitive_only_with_uppercase_in_term(string query, string text, bool expected)
    {
        Fuzzy.IsMatch(query, text).Should().Be(expected);
    }

    [Theory]
    [InlineData(CaseSensitivity.Ignore, "Dir", "dir", true)]
    [InlineData(CaseSensitivity.Respect, "dir", "DIR", false)]
    public void Explicit_case_sensitivity_overrides_smart_case(CaseSensitivity mode, string query, string text, bool expected)
    {
        FuzzyQuery.Parse(query, new FuzzyOptions { CaseSensitivity = mode }).IsMatch(text).Should().Be(expected);
    }

    [Theory]
    [InlineData("kaunas", "Kaunąs")]
    [InlineData("zemaitija", "Žemaitija")]
    [InlineData("lodz", "Łódź")]
    [InlineData("ёлка", "елка")]
    [InlineData("елка", "Ёлка")]
    [InlineData("ąžuolas", "azuolas")]
    [InlineData("istanbul", "İstanbul")]
    public void Diacritics_are_folded_by_default(string query, string text)
    {
        Fuzzy.IsMatch(query, text).Should().BeTrue();
    }

    [Fact]
    public void Diacritic_folding_can_be_turned_off()
    {
        FuzzyQuery.Parse("kaunas", new FuzzyOptions { FoldDiacritics = false }).IsMatch("Kaunąs").Should().BeFalse();
    }

    [Fact]
    [Trait("Priority", "High")]
    public void Terms_are_and_in_any_order_and_positions_are_merged()
    {
        var query = FuzzyQuery.Parse("obs dir");

        query.IsMatch(@"d:\temt\dir-obs\").Should().BeTrue();
        query.IsMatch(@"d:\temt\dir-x\").Should().BeFalse();
        query.GetPositions(@"d:\temt\dir-obs\").Should().Equal(8, 9, 10, 12, 13, 14);
    }

    [Fact]
    public void Empty_query_matches_everything_with_zero_score()
    {
        var query = FuzzyQuery.Parse("   ");

        query.IsEmpty.Should().BeTrue();
        query.TryScore("anything", out var score).Should().BeTrue();
        score.Should().Be(0);
        query.GetPositions("anything").Should().BeEmpty();
    }

    [Fact]
    public void Non_matching_text_has_no_positions()
    {
        FuzzyQuery.Parse("xyz").GetPositions("abc").Should().BeNull();
    }

    [Fact]
    public void Null_text_is_treated_as_empty()
    {
        FuzzyQuery.Parse("a").IsMatch(null).Should().BeFalse();
    }

    [Fact]
    [Trait("Priority", "High")]
    [Trait("Area", "Security")]
    public void Query_is_cut_to_max_length()
    {
        var query = FuzzyQuery.Parse(new string(' ', FuzzyQuery.MAX_LENGTH) + "zzz");

        query.Text.Should().HaveLength(FuzzyQuery.MAX_LENGTH);
        query.IsEmpty.Should().BeTrue();
        query.IsMatch("abc").Should().BeTrue();
    }

    [Fact]
    public void Repeated_terms_are_scored_once()
    {
        FuzzyQuery.Parse("dir").TryScore(@"d:\dir-obs", out var once);
        FuzzyQuery.Parse("dir dir dir").TryScore(@"d:\dir-obs", out var repeated);

        repeated.Should().Be(once);
    }
}
