# Gotchas

## `dotnet test` fails: "Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later"

**Cause:** xUnit v3 projects run on Microsoft.Testing.Platform; the .NET 10 SDK refuses to run them through the old VSTest `dotnet test`. **Fix:** in `global.json` add `"test": { "runner": "Microsoft.Testing.Platform" }` and drop `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio`. Then use `dotnet test --project <path>` or `dotnet test --solution <sln>`.

## `[AvaloniaFact]` tests fail at discovery: `MissingMethodException: ... TestIntrospectionHelper.GetTestCaseDetails`

**Cause:** `Avalonia.Headless.XUnit` 12.2.1 is built against `xunit.v3.extensibility.core` 3.2.2 and does not work with xUnit v3 4.x. **Fix:** reference `Avalonia.Headless` only and drive the headless session from plain `[Fact]` tests through the `Ui.Run(...)` helper in `tests/Searchus.Avalonia.Tests/TestApp.cs`.

## Windows test run fails: "This program is blocked by group policy. (0x800704EC)"

**Cause:** on this machine group policy blocks executables under `C:\_TEMP`; test projects are executables (Microsoft.Testing.Platform). **Fix:** put Windows build output inside the repo, e.g. `--artifacts-path 'C:\REPO\vdasus\Searchus\artifacts\win'` (`/artifacts/` is git-ignored).

## Razor build in `Searchus.Demo.MudBlazor`: "The name 'Typo' does not exist in the current context"

**Cause:** the project's root namespace `Searchus.Demo.MudBlazor` ends in `MudBlazor`; Razor emits `@using` directives inside the component's namespace, so `@using MudBlazor` resolves to `Searchus.Demo.MudBlazor`. **Fix:** in `_Imports.razor` write `@using global::MudBlazor`.
