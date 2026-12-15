using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Searchus.Avalonia.Tests;

public sealed class FuzzyFiltersTests
{
    [Fact]
    [Trait("Category", "UnitTest")]
    [Trait("Priority", "High")]
    public void Create_KeepsOnlyFuzzyMatches()
    {
        var filter = FuzzyFilters.Create();

        filter("drobs", @"d:\temp\dir-obs\").Should().BeTrue();
        filter("drobs", @"c:\windows\").Should().BeFalse();
        filter("", "anything").Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "UnitTest")]
    public void Create_UsesTextSelectorAndOptions()
    {
        var filter = FuzzyFilters.Create(item => ((KeyValuePair<int, string>)item!).Value, new FuzzyOptions { FoldDiacritics = false });

        filter("vil", new KeyValuePair<int, string>(1, "Vilnius")).Should().BeTrue();
        filter("vil", new KeyValuePair<int, string>(2, "Kaunas")).Should().BeFalse();
        filter("e", new KeyValuePair<int, string>(3, "ė")).Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "UnitTest")]
    public Task AutoCompleteBox_AcceptsFilter()
        => Ui.Run(() =>
        {
            var box = new AutoCompleteBox { ItemFilter = FuzzyFilters.Create() };

            box.FilterMode.Should().Be(AutoCompleteFilterMode.Custom);
        });

    [Fact]
    [Trait("Category", "UnitTest")]
    public Task HighlightTextBlock_MakesMatchedRunsBoldAndColored()
        => Ui.Run(() =>
        {
            var text = new FuzzyHighlightTextBlock
            {
                MatchForeground = Brushes.Red,
                Segments = HighlightSegment.Split("abcd", [1, 2]),
            };

            var runs = text.Inlines!.OfType<Run>().ToList();
            runs.Select(r => r.Text).Should().Equal("a", "bc", "d");
            runs.Select(r => r.FontWeight).Should().Equal(FontWeight.Normal, FontWeight.Bold, FontWeight.Normal);
            runs[1].Foreground.Should().Be(Brushes.Red);
        });
}
