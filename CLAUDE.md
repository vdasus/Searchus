# Searchus

.NET library family for fzf-style fuzzy search in user interfaces (combo boxes, lists, data grids), shipped as NuGet packages: `Searchus` (core), `Searchus.WinForms`, `Searchus.Wpf`, `Searchus.Avalonia`, `Searchus.Blazor`. Design brief: `docs/DECISIONS.md`.

## Build, test, run

```bash
dotnet build Searchus.slnx                                   # everything; WPF/WinForms build on Linux via EnableWindowsTargeting
dotnet test --project tests/Searchus.Tests                   # core; also Searchus.Blazor.Tests, Searchus.Avalonia.Tests
"/mnt/c/Program Files/dotnet/dotnet.exe" test --solution Searchus.slnx --artifacts-path 'C:\REPO\vdasus\Searchus\artifacts\win'   # all tests incl. Windows (WinForms/WPF); run from the repo folder
dotnet run -c Release --project benchmarks/Searchus.Benchmarks -- --filter '*' --job short
```

Release: bump `<Version>` in `Directory.Build.props`, commit, push, tag `vX.Y.Z`, push the tag; `.github/workflows/publish.yml` tests, packs `src/*` and pushes to nuget.org. CI: `.github/workflows/ci.yml` (windows-latest).

## Environment

- **Runtime / SDK**: .NET SDK 10.0.400+ (`global.json`, rollForward latestFeature; tests on Microsoft.Testing.Platform). TFMs: core `netstandard2.0` + `net10.0`; WinForms/WPF `net462` + `net10.0-windows`; Avalonia (12.2.1) and Blazor `net10.0`. Package versions: `Directory.Packages.props`
- **Tools**: `dotnet` CLI (WSL) and Windows `dotnet.exe` (WPF/WinForms tests), `git`, `gh`
- **Services**: GitHub `github.com/vdasus/Searchus` (public); nuget.org for publishing
- **Configuration**: nuget.org Trusted Publishing policy (active since 2026-12-15): user `vdasus`, repository `vdasus/Searchus`, workflow `publish.yml`, scope push new packages and versions, glob `Searchus*`; fallback repository secret `NUGET_API_KEY`
- **Deploy target**: nuget.org, published by GitHub Actions on tag `vX.Y.Z`

## Project wiki

This repo keeps its own small wiki so that a fresh session can continue without the old chat.
Read this section first; follow it without being asked.

| File | Holds |
|------|-------|
| `CLAUDE.md` (this file) | What the project is, how to build, test and run it, environment, this section |
| `docs/DECISIONS.md` | Decisions that shape the code: what, why, date. Newest last |
| `docs/GOTCHAS.md` | Traps already hit: symptom, cause, fix. One entry per trap |
| `docs/<yyyy-mm-dd>-handoff-<slug>.md` | State for the next session. Only the newest one is current |
| `temp/` (repo root, always git-ignored) | Unresolved sensitive matters: open security holes, exploitable bugs, incident details. Never committed |

At the start of a session: if a `docs/*-handoff-*.md` exists, read the newest one before anything else,
then every file in `temp/`.

### Commands

Each command also works as a phrase. The slash commands are in `.claude/commands/`.

| Command | Also said as | Do |
|---------|--------------|----|
| `/stash` | `/dev-wiki stash`, `/vhandoff`, "подготовься к запуску с пустым контекстом", "prepare for a fresh session" | First do `/decisions` and `/gotcha` for this session, and `/env` if build files, services or settings changed. Then write `docs/<yyyy-mm-dd>-handoff-<slug>.md`: **Goal**, **State** (done, file paths, branch, last commit), **Decisions** (agreed in this session, with why; link to `docs/DECISIONS.md`), **Dead ends** (tried, failed, why), **Next steps** (numbered; the first one concrete enough to start at once). Delete older handoff files. Anything unresolved and sensitive goes to `temp/<yyyy-mm-dd>-<slug>.md` with the same headings, not to the handoff; the handoff does not mention it. Reply with the path and the line `Read <path> and continue from Next steps.` |
| `/decisions` | "запиши важные решения", "record the decisions" | Add every decision of this session that is not in `docs/DECISIONS.md` yet |
| `/gotcha [what]` | "сохрани gotcha", "запомни грабли", "save this gotcha" | Add the trap to `docs/GOTCHAS.md`; no argument: the last trap hit in this session |
| `/env` | "обнови окружение", "update the environment" | Update **Environment** in this file from the repo (SDKs, tools, services, config) |
| "продолжай" | `/vresume`, "continue", "дальше" — in a session that has not done any work yet | Read the newest handoff and the files it points to; compare its **State** with `git status` and `git log -1` and say in one line what differs. Then start on **Next steps** from the first one not done. No handoff: say so and ask what to do |

Without being asked, at the end of a task: a non-obvious fix after debugging → add a gotcha;
a design choice the user made or confirmed → add a decision. Say so in one line.

### Entry formats

```markdown
## <yyyy-mm-dd> <Decision in a few words>

<What was decided.> **Why:** <reason, constraint, rejected alternative.>
```

```markdown
## <Symptom as seen: error text, wrong behaviour>

**Cause:** <why it happens.> **Fix:** <what to do; command or code verbatim.>
```

### Rules

- Generated files in English, neutral register; chat in the user's language.
- No secrets in any file: name the setting and where it lives, never its value.
- `docs/` holds only what is safe to publish. An open security hole, an exploitable bug or an
  incident in progress goes to `temp/`, never to `docs/`, a commit message or `CLAUDE.md`, not even
  as "security issue, being fixed". Before writing to `temp/`, check `git check-ignore -q temp/`;
  not ignored: add `/temp/` to `.gitignore` first. Once fixed, move to `docs/` only what is safe to
  publish (for example a gotcha without the exploit), then delete the `temp/` file.
- Link, don't copy: the README, `docs/DECISIONS.md` and the code are the sources; a handoff points to them.
- Keep `CLAUDE.md` short: details belong in `docs/`.
