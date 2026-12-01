---
task: 20261201-1748-reviewed
address: SAL-TK-100
workflow: reviewed
stopped: gate
started: 2026-12-01T06:48:49Z
ended: 2026-12-01T06:55:20Z
branch: sal/tk-100
base: 3d7acd64843e86f717fc94a9756b6c6a1551d5c0
tokens: 155121
budget: 0
---

# Task 20261201-1748-reviewed

## Task

> Wanted: at the top left of every page, next to the `salon` header, show the commit hash of the build that is serving the page, in slightly darker (more subdued) text than the header.
>
> Where (check against your checkout):
> - `src/Salon.UI/Layout/MainLayout.razor`: `<header class="top">` holds `<a class="brand">salon</a>` and `<CommandBar />`. The header is a grid (see `.top`, `.brand` and `.bar-wrap` in `src/Salon.UI/wwwroot/salon.css`; the bar is in column 2), so keep the brand and the hash together in the first column without moving the bar, also at narrow widths.
> - An installed build already knows its commit: `src/Salon.Cli/Installer.cs` publishes with `-p:SalonVersion=<12 characters of the hash>`, `src/Salon.Cli/Salon.Cli.csproj` writes it as assembly metadata (default `dev`), and `Program.Version` in `src/Salon.Cli/Program.cs` reads it. The installer builds from a `git archive` export with no `.git` folder, so do not rely on git being there at build or run time for an installed copy. Use this one source for the page, so the page and `salon version` cannot differ for an installed build.
> - A build from the source tree (`dotnet run`, `serve --mock`) says `dev`. Make such a build show its commit too where git can tell it at build time (the .NET SDK's `SourceRevisionId` may already provide it; verify rather than assume, including in a git worktree), cut to 12 characters, and show `dev` where it cannot. A build must not fail for lack of git. Do not change what `salon version` prints, which the installer checks against the version name. A source build may hold uncommitted changes, so the page must not present its commit as exact: mark it as a development build (for example `dev 3d7acd64843e`).
>
> Bounds: `Salon.UI` is given the value through the host (`src/Salon.Host/HostApp.cs` builds the app, for both the real and the mock server); it does not read another assembly's metadata or run git. Where no host supplies a value (component tests), show nothing rather than fail. Use the existing theme colours so it reads in light and dark. Write only under `src/` and `tests/`; `Directory.Build.props` and other root files are out of reach.
>
> Done when: first-tier tests render the header with a value and without one, and cover how the shown text is made from an installed version and from a source build; build and tests pass. Call build, then look at one page with the `look` tool (view: a mock scene such as `quiet-task`), light and dark, and say in your closing account what each picture showed and what a source build showed. If `look` is not available, say so.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The header now shows the build's commit next to `salon` at the top left, in the muted theme colour. The final build had no warnings or errors, and the first-tier tests passed.  **Changes** - **Label:** `Program.BuildLabel` shows an installed build's version as it is. A source build shows `dev <12 characters>`, or plain `dev` if no commit is known. `salon version` prints what it did before. - **Source builds:** `Salon.Cli.csproj` stores the SDK's `SourceRevisionId` as extra assembly metadata, only when there is one. In this git worktree it recorded the full commit, `3d7acd64843e86f7…`. - **Passing it to the page:** the host registers a `PageBuild` value for both the real and mock servers. `MainLayout` shows nothing when none is registered. - **Narrow and collapsed layouts:** at 640px or less, or with the sidebar collapsed, the hash moves into the padding under `salon`, so it doesn't push the bar. - **Tests:** new ones cover the header with and without a value, and the label for installed and source builds. I updated one existing header test, because the brand and hash now share a wrapper.  **What the pictures showed** (`quiet-task` scene, a source build)  \| Picture \| Result \| \|---\|---\| \| `/list`, light, 1440px \| `salon` with `dev 3d7acd64843e` beside it, small, grey and monospaced; the command bar sits to the right of the sidebar \| \| `/list`, dark, 1440px \| Same layout; the hash is a readable muted grey, dimmer than `salon` \| \| `/list`, light, 500px \| The hash sits on a small line under `salon`, clear of the command bar \|  I also took `/plane` in light mode but didn't open that picture.  **Not checked** - **Collapsed sidebar:** I took no picture of it, so that placement rests on the CSS alone. - **Installed build:** I didn't install one. Its label is covered only by the label tests. - **Building without git:** I didn't try it. The new metadata is skipped when `SourceRevisionId` is empty, so the page should show `dev`. - **Other tests:** the process and slow tiers weren't run. | 103266 | b21866d9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change is correct and complete. The build passes with no warnings. The 6 BuildLabelTests and 4 HeaderLayoutTests pass, and the full test check also exited with 0. - Header: `MainLayout.razor` wraps the `salon` link and an optional `span.build` in `div.name` in the first grid column. The bar is still the header's second child and keeps `grid-column: 2`. The span takes its colour from the theme's `var(--muted)`. - A missing value shows nothing: `HostApp` registers `PageBuild` only when the host passes a build. `MainLayout` uses `GetService<PageBuild>()`, which returns null when there is none, so component tests render without it. - Source of the value: `Program.BuildLabel` uses the same `SalonVersion` metadata as `salon version`. An installed build shows its 12-character version as it is. A source build shows `dev` and its commit cut to 12 characters, or `dev` alone when the commit is unknown. `Program.Version`, and so what `salon version` prints, is unchanged. - Commit at build time: a `SalonRevision` metadata entry is filled from `SourceRevisionId` after `InitializeSourceControlInformation`, and only when that value is not empty. That target always exists as a hook in the common MSBuild targets, and the SDK already runs it for every project, so the change adds no new way for a build without git to fail. - Seen with look on the `quiet-task` mock scene: in light at 1440 wide, the header shows bold `salon` and then `dev b21866d9cbfe` in smaller, muted monospace. That hash matches this worktree's HEAD (b21866d), so `SourceRevisionId` works in a git worktree. In dark at 600 wide, the label sits in the padding under `salon` in light grey and the bar stays in its own column. - Minor, not blocking: the tests do not check how the label is placed at the collapsed and narrow sizes, which rely on absolute positioning in the CSS. The narrow picture shows it is laid out correctly. | 51855 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 2, `test` 1, `look` 3
- review attempt 1: `build` 1, `look` 2, `test` 1

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/Salon.Cli.csproj`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.UI/Layout/MainLayout.razor`
- `src/Salon.UI/PageBuild.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/BuildLabelTests.cs`
- `tests/Salon.UI.Tests/BarAndArchiveFixTests.cs`
