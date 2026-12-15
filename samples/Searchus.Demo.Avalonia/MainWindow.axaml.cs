using Avalonia.Controls;
using Searchus.Avalonia;

namespace Searchus.Demo.Avalonia;

public sealed record Person(string Name, string City);

public partial class MainWindow : Window
{
    private static readonly string[] ROOTS = ["src", "docs", "tests", "tools", "assets"];
    private static readonly string[] PARTS = ["core", "config", "render", "net", "io", "parser", "ui", "dir-obs", "cache", "auth"];
    private static readonly string[] FILES = ["index.ts", "main.cs", "readme.md", "settings.json", "notes.txt", "build.yml"];

    public MainWindow()
    {
        InitializeComponent();

        // One text per item: join the fields so that both are searched.
        PeopleBox.TextSelector = item => item is Person p ? $"{p.Name}, {p.City}" : null;
        AutoBox.ItemFilter = FuzzyFilters.Create();
        DataContext = this;
    }

    public IReadOnlyList<string> Paths { get; } = Enumerable.Range(0, 10_000)
        .Select(i => $@"{ROOTS[i % ROOTS.Length]}\{PARTS[i / 7 % PARTS.Length]}\{PARTS[i / 3 % PARTS.Length]}-{i}\{FILES[i % FILES.Length]}")
        .ToArray();

    public IReadOnlyList<Person> People { get; } =
    [
        new("Ona Petraitienė", "Vilnius"),
        new("Jonas Jonaitis", "Kaunas"),
        new("Анна Иванова", "Klaipėda"),
        new("Pierre Dupont", "Lyon"),
        new("Mary Smith", "Leeds"),
    ];
}
