using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;
using Searchus.Avalonia.Tests;

[assembly: AvaloniaTestApplication(typeof(TestApp))]

namespace Searchus.Avalonia.Tests;

public sealed class TestApp : Application
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        Resources.MergedDictionaries.Add(new ResourceInclude((Uri?)null) { Source = new Uri("avares://Searchus.Avalonia/Themes/Generic.axaml") });
    }
}

/// <summary>
/// Runs test code on the Avalonia headless UI thread. Avalonia.Headless.XUnit 12.2.1 is built against
/// xUnit v3 3.x and fails test discovery under xUnit v3 4.x, so the session is driven directly.
/// </summary>
internal static class Ui
{
    public static Task Run(Action action) =>
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(Ui).Assembly).Dispatch(action, TestContext.Current.CancellationToken);
}
