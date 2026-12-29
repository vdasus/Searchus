using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Searchus.Avalonia.Tests;

public sealed class FuzzyComboBoxTests
{
    private static readonly string[] PATHS =
    [
        @"c:\windows\system32\drivers",
        @"d:\temp\dir-obs\notes.md",
        @"d:\docs\readme.txt",
        @"d:\robots\config.json",
    ];

    private sealed record Person(string Name, string City)
    {
        public override string ToString() => City;
    }

    private static (Window Window, FuzzyComboBox Box) Show(FuzzyComboBox box)
    {
        var window = new Window { Width = 600, Height = 500, Content = box };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, box);
    }

    private static void Type(Window window, FuzzyComboBox box, string text)
    {
        box.GetVisualDescendants().OfType<TextBox>().Single().Focus();
        window.KeyTextInput(text);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    [Trait("Category", "UnitTest")]
    [Trait("Priority", "High")]
    public Task Text_RanksMatchesBestFirstAndDropsNonMatches()
        => Ui.Run(() =>
        {
            var box = new FuzzyComboBox { ItemsSource = PATHS };

            box.Text = "drobs";

            var expected = new FuzzySearcher<string>(p => p).Search(PATHS, "drobs").Select(r => r.Item);
            box.Results.Select(r => r.Item).Should().Equal(expected).And.HaveCount(2).And.NotContain(PATHS[0]);
        });

    [Fact]
    [Trait("Category", "UnitTest")]
    public Task TextSelector_IsUsedForSearchAndSelectedText()
        => Ui.Run(() =>
        {
            var ann = new Person("Ann", "Vilnius");
            var box = new FuzzyComboBox
            {
                ItemsSource = new[] { new Person("Bob", "Kaunas"), ann },
                TextSelector = item => ((Person)item!).Name,
            };

            box.Text = "an";
            box.Results.Select(r => r.Item).Should().Equal(ann);

            box.SelectedItem = ann;
            box.Text.Should().Be("Ann");
        });

    [Fact]
    [Trait("Category", "UnitTest")]
    public Task TextMemberPath_ReadsNamedProperty()
        => Ui.Run(() =>
        {
            var bob = new Person("Bob", "Kaunas");
            var box = new FuzzyComboBox { ItemsSource = new[] { bob, new Person("Ann", "Vilnius") }, TextMemberPath = nameof(Person.Name) };

            box.Text = "bo";

            box.Results.Select(r => r.Text).Should().Equal("Bob");
        });

    [Fact]
    [Trait("Category", "UnitTest")]
    public Task ItemsSource_ObservableCollectionChangesAreFollowed()
        => Ui.Run(() =>
        {
            var items = new ObservableCollection<string> { "alpha" };
            var (window, box) = Show(new FuzzyComboBox { ItemsSource = items, Text = "be" });
            box.Results.Should().BeEmpty();

            items.Add("beta");

            box.Results.Select(r => r.Item).Should().Equal("beta");
            window.Close();
        });

    [Fact]
    [Trait("Category", "UnitTest")]
    [Trait("Priority", "High")]
    public Task ItemsSource_IsObservedOnlyWhileInVisualTree()
        => Ui.Run(() =>
        {
            var items = new CountingCollection { "alpha" };
            var (window, box) = Show(new FuzzyComboBox { ItemsSource = items, Text = "be" });
            items.Subscribers.Should().Be(1);

            window.Content = null;
            Dispatcher.UIThread.RunJobs();
            items.Subscribers.Should().Be(0, "a detached control must not be kept alive by the collection");

            items.Add("beta");
            window.Content = box;
            Dispatcher.UIThread.RunJobs();
            items.Subscribers.Should().Be(1);
            box.Results.Select(r => r.Item).Should().Equal("beta");
            window.Close();
        });

    private sealed class CountingCollection : ObservableCollection<string>
    {
        public int Subscribers { get; private set; }

        public override event System.Collections.Specialized.NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add
            {
                base.CollectionChanged += value;
                Subscribers++;
            }

            remove
            {
                base.CollectionChanged -= value;
                Subscribers--;
            }
        }
    }

    [Fact]
    [Trait("Category", "UnitTest")]
    public Task Commit_SetsSelectedItemTextAndClosesDropDown()
        => Ui.Run(() =>
        {
            var box = new FuzzyComboBox { ItemsSource = PATHS, Text = "drobs", IsDropDownOpen = true };

            var second = (string)box.Results[1].Item;

            box.Commit(1).Should().BeTrue();

            box.SelectedItem.Should().Be(second);
            box.Text.Should().Be(second);
            box.IsDropDownOpen.Should().BeFalse();
            box.Commit(99).Should().BeFalse();
        });

    [Fact]
    [Trait("Category", "IntegrationTest")]
    [Trait("Priority", "High")]
    public Task Keyboard_TypeDownEnter_SelectsSecondMatch()
        => Ui.Run(() =>
        {
            var (window, box) = Show(new FuzzyComboBox { ItemsSource = PATHS });

            Type(window, box, "drobs");
            box.IsDropDownOpen.Should().BeTrue();
            box.HighlightedIndex.Should().Be(0);

            Press(window, Key.Down);
            box.HighlightedIndex.Should().Be(1);
            Press(window, Key.Up);
            Press(window, Key.Down);
            var second = box.Results[1].Item;
            Press(window, Key.Enter);

            box.SelectedItem.Should().Be(second);
            box.IsDropDownOpen.Should().BeFalse();
        });

    [Fact]
    [Trait("Category", "IntegrationTest")]
    [Trait("Priority", "High")]
    public Task ItemsSource_ChangeKeepsTheHighlightedRow()
        => Ui.Run(() =>
        {
            var items = new ObservableCollection<string> { "aa", "ab", "ac" };
            var (window, box) = Show(new FuzzyComboBox { ItemsSource = items });
            Type(window, box, "a");
            Press(window, Key.Down);

            items.Insert(0, "a0");
            Dispatcher.UIThread.RunJobs();
            box.HighlightedIndex.Should().Be(2);
            Press(window, Key.Enter);

            box.SelectedItem.Should().Be("ab");
        });

    [Fact]
    [Trait("Category", "IntegrationTest")]
    [Trait("Priority", "High")]
    public Task Mouse_ClickOnScrollBarDoesNotSelect()
        => Ui.Run(() =>
        {
            var (box, list) = ShowOpenList();

            Click(list.GetVisualDescendants().OfType<ScrollBar>().Single(b => b.Orientation == global::Avalonia.Layout.Orientation.Vertical), 0.7);

            list.Scroll!.Offset.Y.Should().BeGreaterThan(0, "the click must reach the scroll bar");
            box.IsDropDownOpen.Should().BeTrue();
            box.SelectedItem.Should().BeNull();
        });

    [Fact]
    [Trait("Category", "IntegrationTest")]
    [Trait("Priority", "High")]
    public Task Mouse_ClickOnRowSelectsIt()
        => Ui.Run(() =>
        {
            var (box, list) = ShowOpenList();

            Click(list.ContainerFromIndex(1)!, 0.5);

            box.SelectedItem.Should().Be("file1");
            box.IsDropDownOpen.Should().BeFalse();
        });

    private static (FuzzyComboBox Box, ListBox List) ShowOpenList()
    {
        var (window, box) = Show(new FuzzyComboBox { ItemsSource = Enumerable.Range(0, 1000).Select(i => $"file{i}").ToArray() });
        Type(window, box, "file");
        return (box, box.GetVisualDescendants().OfType<Popup>().Single().Child!.GetLogicalDescendants().OfType<ListBox>().Single());
    }

    private static void Click(Control target, double relativeY)
    {
        var root = TopLevel.GetTopLevel(target)!;
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height * relativeY), root)!.Value;
        root.MouseDown(point, MouseButton.Left);
        root.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    [Trait("Category", "IntegrationTest")]
    public Task Keyboard_Escape_ClosesThenRestoresSelectedText()
        => Ui.Run(() =>
        {
            var (window, box) = Show(new FuzzyComboBox { ItemsSource = PATHS, SelectedItem = PATHS[2] });

            Type(window, box, "x");
            box.IsDropDownOpen.Should().BeTrue();

            Press(window, Key.Escape);
            box.IsDropDownOpen.Should().BeFalse();
            box.Text.Should().HaveLength(PATHS[2].Length + 1);

            Press(window, Key.Escape);
            box.Text.Should().Be(PATHS[2]);
            box.SelectedItem.Should().Be(PATHS[2]);
        });

    [Fact]
    [Trait("Category", "IntegrationTest")]
    [Trait("Priority", "High")]
    public Task DropDown_VirtualizesRowsAndHighlightsMatches()
        => Ui.Run(() =>
        {
            var items = Enumerable.Range(0, 10_000).Select(i => $@"src\module{i}\file{i}.cs").ToArray();
            var (window, box) = Show(new FuzzyComboBox { ItemsSource = items });

            Type(window, box, "file");
            box.Results.Should().HaveCount(10_000);

            var rows = box.GetVisualDescendants().OfType<Popup>().Single().Child!.GetLogicalDescendants().OfType<ListBox>().Single()
                .GetLogicalDescendants().OfType<ListBoxItem>().ToList();
            rows.Should().NotBeEmpty().And.HaveCountLessThan(100);

            var text = rows[0].GetVisualDescendants().OfType<FuzzyHighlightTextBlock>().Single();
            var runs = text.Inlines!.OfType<Run>().ToList();
            string.Concat(runs.Where(r => r.FontWeight == FontWeight.Bold).Select(r => r.Text)).Should().Be("file");
            string.Concat(runs.Select(r => r.Text)).Should().Be(box.Results[0].Text);
        });
}
