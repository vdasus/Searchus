# Decisions

## 2026-12-15 Package split

Core `Searchus` is UI-independent. Separate packages: `Searchus.WinForms` and `Searchus.Wpf` (adapters for standard controls), `Searchus.Avalonia` (ready-made control plus an `ItemFilter` for `AutoCompleteBox`), `Searchus.Blazor` (ready-made control). **Why:** consumers take only the UI they use; the core stays free of UI dependencies.

## 2026-12-15 Matching algorithm: port of fzf

Port fzf v2 (Smith-Waterman variant) with v1 as the fast path. Subsequence match with bonuses for word start, separators `\ / - _ .`, camelCase and consecutive characters. Credit fzf (MIT, junegunn) in the README and the ported file header. **Why:** abbreviations and paths (`drobs` finds `d:\temt\dir-obs\`) are the main use; Levenshtein-based matching (FuzzySharp) handles them poorly.

## 2026-12-15 No typo tolerance in v1

Strict subsequence matching only. The API leaves room for a later fallback that retries with one allowed error when the strict search finds nothing. **Why:** typo tolerance is slower and adds noise to the results.

## 2026-12-15 Query syntax

Space means AND (terms in any order); smart case. The extended fzf syntax (`'exact`, `^prefix`, `suffix$`, `!negation`, `a | b`) is out of v1, but the query parser must allow it without an API change. **Why:** covers the UI case; the rest can come later.

## 2026-12-15 Diacritic folding on by default

`ą`→`a`, `ė`→`e`, `ё`→`е`; an option turns it off. Transliteration (Latin input matching Cyrillic) is out of v1. **Why:** Lithuanian and Russian data.

## 2026-12-15 Search over objects

Search over `T` with one or more `Func<T, string>` selectors. Item score is the best score across fields; the result carries the matched field index and matched character positions for highlighting. No field weights in v1. **Why:** data grids search several columns.

## 2026-12-15 Ranking tie-break

Equal score: shorter string first; equal length: original order (stable sort). Not configurable in v1. **Why:** same as fzf.

## 2026-12-15 Performance target

Up to ~100k items, at most ~16 ms per keystroke, no per-item allocations, no parallelism; incremental filtering (an extended query searches only the previous results). Verified with BenchmarkDotNet. **Why:** one frame per keystroke keeps the UI responsive.

## 2026-12-15 Target frameworks

Core: `netstandard2.0` + `net10.0`. WinForms and WPF: `net462` + `net10.0-windows`. Avalonia and Blazor: `net10.0`. Originally `net8.0`; replaced with `net10.0` (current LTS) before 0.1.0 because .NET 8 support ended in November 2026. **Why:** existing .NET Framework 4.x desktop applications must be able to use the packages.

## 2026-12-15 Ready-made controls (Avalonia, Blazor)

Input with a drop-down list sorted by score, highlighted matches, keyboard Up/Down/Enter/Esc, `ItemsSource` of `T` with a text selector, two-way `SelectedItem`, overridable item template, list virtualization. Out of v1: multi-select, free-text values, async or server-side sources. **Why:** minimal useful control; virtualization is required for 100k items.

## 2026-12-15 Blazor control hosting and styling

Works in Server, WebAssembly and Auto render modes; no JS interop where avoidable. Own styles only (CSS isolation plus CSS variables), no third-party UI library dependency. **Why:** usable in any Blazor application.

## 2026-12-15 Repository, versioning, CI

Repository `github.com/vdasus/Searchus`, MIT license, author `vdasus`. One solution; all packages share one version. Demo apps for every UI package. Tests: xUnit v3, AutoFixture, FluentAssertions 7.x, NSubstitute, with traits. GitHub Actions builds and tests on push and PR and publishes to nuget.org on tag `vX.Y.Z`. **Why:** one release cadence for a small package family.

## 2026-12-15 Versioning

Semantic Versioning 2.0. Pre-release line `0.y.z` until the API is stable; `1.0.0` marks the first stable API. One version for all packages, set in one place (planned: `Directory.Build.props`), released by tag `vX.Y.Z`. The agent bumps the version itself with each change that is released, without being asked: patch for fixes, minor for features or (while `0.y.z`) breaking changes, major for breaking changes after `1.0.0`. **Why:** the user asked not to be reminded about versions.

## 2026-12-15 NuGet publishing through Trusted Publishing

Publish from GitHub Actions with nuget.org Trusted Publishing (OIDC, `NuGet/login`), not a long-lived API key. Fallback: an API key scoped to `Searchus*`, stored only as the repository secret `NUGET_API_KEY`. **Why:** no secret to leak or rotate; the key never passes through the chat.

## 2026-12-15 Ranking: packed sort keys, lazy result objects

Search collects matches as value entries in a pooled array, sorts packed `ulong` keys (score, length, index) and returns a list that creates `FuzzyResult<T>` objects only when a row is read. **Why:** with one object per match and a comparer-based sort, a one-character query over 100 000 items took 30-45 ms; now 13-16 ms. Measured with BenchmarkDotNet (short job) on a 4-core WSL machine: `drobs` 16.4 ms, `x` 13.5 ms, `src cfg` (two terms) 23.8 ms over 100 000 paths. Typing further characters searches only the previous results (`FuzzyFilter<T>`).

## 2026-12-15 Tests run on Microsoft.Testing.Platform

`global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`; test projects reference only `xunit.v3` (no `Microsoft.NET.Test.Sdk`, no `xunit.runner.visualstudio`). Run with `dotnet test --solution Searchus.slnx` or `dotnet test --project <path>`. **Why:** the .NET 10 SDK no longer runs xUnit v3 (MTP) projects through VSTest.

## 2026-12-15 First release 0.1.0 on nuget.org

All five packages are published as 0.1.0 (not a prerelease suffix); the README states the project is not ready for use. **Why:** the user chose it; nuget.org versions cannot be deleted, only unlisted.

## 2026-12-15 Query length cap and repeated terms

`FuzzyQuery.Parse` cuts the query to `FuzzyQuery.MAX_LENGTH` (256) characters and scores a repeated term once. **Why:** each term costs a pass over every item; a 10 000-character query of one-letter terms took 1.6 s over 10 000 items, and in Blazor Server the query text comes from the client (up to the 32 KB SignalR message limit). The cap is in the core so that every UI package gets it.

## 2026-12-15 UI packages: no leaks, no lost application state

Avalonia `FuzzyComboBox` listens to `ItemsSource` collection changes only while it is in the visual tree and reloads on attach. Blazor `FuzzyComboBox` rereads `Items` on every parameter update, so in-place changes are seen. WPF `FuzzyCollectionView` keeps the application's view filter (combined with the fuzzy filter), restores its `CustomSort`/`SortDescriptions` on an empty query, and shows matching items added while a query is active. WinForms adapters skip null items. GitHub Actions are pinned by commit SHA, kept current by Dependabot. **Why:** findings of the 0.1.0 audit (`/devcheck`); released as 0.1.1.

## 2026-12-15 MudBlazor: a sample, not a package

MudBlazor users call the core from `MudAutocomplete.SearchFunc`; the README shows it and `samples/Searchus.Demo.MudBlazor` (in `Searchus.slnx`, built by CI) shows it with match highlighting. The sample references the core only, not `Searchus.Blazor`. **Why:** `FuzzyComboBox` is not a MudBlazor component and would not match the look of MudBlazor fields; a separate sample keeps MudBlazor's theme and CSS out of the `Searchus.Blazor` demo, and building it in CI keeps the README snippet from going stale.

## 2026-12-29 WinForms: the searched grid does not add or delete rows

The list given to `BindingSource` is a `List<T>` that reports a fixed size: rows can be edited, but not added or deleted through the grid. **Why:** it is a temporary list of matches, so the next search discarded such rows without a message. `BindingList<T>` was rejected: it subscribes to `PropertyChanged` of every item on each search and is never released by long-lived items.

## 2026-12-29 WPF: a search during a row edit waits for the end of the edit

`FuzzyCollectionView.Apply` keeps the last query and applies it when the edit ends. **Why:** the view throws when it is filtered during an edit, and committing the edit from the helper loses the text typed in the cell.
