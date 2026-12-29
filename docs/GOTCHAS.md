# Gotchas

## `dotnet test` fails: "Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later"

**Cause:** xUnit v3 projects run on Microsoft.Testing.Platform; the .NET 10 SDK refuses to run them through the old VSTest `dotnet test`. **Fix:** in `global.json` add `"test": { "runner": "Microsoft.Testing.Platform" }` and drop `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio`. Then use `dotnet test --project <path>` or `dotnet test --solution <sln>`.

## `[AvaloniaFact]` tests fail at discovery: `MissingMethodException: ... TestIntrospectionHelper.GetTestCaseDetails`

**Cause:** `Avalonia.Headless.XUnit` 12.2.1 is built against `xunit.v3.extensibility.core` 3.2.2 and does not work with xUnit v3 4.x. **Fix:** reference `Avalonia.Headless` only and drive the headless session from plain `[Fact]` tests through the `Ui.Run(...)` helper in `tests/Searchus.Avalonia.Tests/TestApp.cs`.

## Windows test run fails: "This program is blocked by group policy. (0x800704EC)"

**Cause:** on this machine group policy blocks executables under `C:\_TEMP`; test projects are executables (Microsoft.Testing.Platform). **Fix:** put Windows build output inside the repo, e.g. `--artifacts-path 'C:\REPO\vdasus\Searchus\artifacts\win'` (`/artifacts/` is git-ignored).

## Razor build in `Searchus.Demo.MudBlazor`: "The name 'Typo' does not exist in the current context"

**Cause:** the project's root namespace `Searchus.Demo.MudBlazor` ends in `MudBlazor`; Razor emits `@using` directives inside the component's namespace, so `@using MudBlazor` resolves to `Searchus.Demo.MudBlazor`. **Fix:** in `_Imports.razor` write `@using global::MudBlazor`.

## Avalonia: clicking a row of the `FuzzyComboBox` list closes the list without selecting

**Cause:** the pressed `ListBoxItem` takes the focus, and `OnLostFocus` closes the list before `Tapped`. A nested style in the control theme (`^ /template/ ListBox#PART_ListBox ListBoxItem`) cannot prevent it: list rows are not template children of the themed control, so the selector never matches. **Fix:** set `Focusable = false` on each row in `ListBox.ContainerPrepared`.

## WPF: `InvalidOperationException: 'DeferRefresh' is not allowed during an AddNew or EditItem transaction`

**Cause:** a `DataGrid` row stays in edit while the user types in a search box that is in a `ToolBar`, or while a cell has a validation error. **Fix:** wait for the end of the edit (`PropertyChanged` of the view), then filter. Do not call `CommitEdit()` on the view: it ends the transaction but discards the text typed in the cell.
