# Docs states demos Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Section 12 of the sample's Documentation page shows the grid's built-in empty state, and live loading
indicators with a way to replay them.

**Architecture:** Both demos live in `StatesSection.razor`, next to the section's existing empty, error and denied
demos. Their code snippets are constants in `DocSnippets.cs`. The loading demo slows its own fetch with `Task.Delay`,
and **Load again** re-creates it through `@key`. Task 4, added after the final review, fixes two grid library
problems the review found.

**Tech Stack:** Blazor (interactive server with prerendering), MaviGrid, Maviray.Blazor.Components.Material 1.1.0
(`MaviButton`), Tailwind classes through `DocStyles`.

**Spec:** `docs/superpowers/specs/2026-12-13-docs-states-demos-design.md`

## Global Constraints

- Tasks 1 to 3 change only files under `src/Maviray.Blazor.Components.Pro.Grid.Sample/`, plus this plan and the spec.
  Task 4 changes the grid library and its tests, test first, in commits of their own.
- Demo titles, verbatim: `No rows: built-in` and `Loading: each fetch in this demo waits 2 s`. Button: `Load again`.
- Loading demo values: wait `TimeSpan.FromSeconds(2)`, `PageSize = 5`, `FetchWhilePrerendering = false`.
- The snippets show the grid's API only, as the section's existing snippets do. The demo's `Task.Delay` never
  appears in a snippet.
- The sample app has no test project, and adding one is outside this change. Each task proves itself by building
  the solution and by the run-and-look checks it lists. This is a deliberate departure from test-first.
- Nothing is committed until the maintainer has checked the page in a browser (Task 3).

## Review Focus

1. **Prerender waiting for the slow demo:** `/docs` must answer at its usual speed. That proves the 2 s fetch didn't
   run during the prerender (checked in Task 2, Step 4).
2. **Cancelled waits:** paging twice within 2 s, or pressing Load again mid-load, cancels a fetch inside `Task.Delay`.
   The grid must not show "Data could not be loaded" (Task 3, Step 1).
3. **Replay:** Load again must show the circular indicator again, not the thin bar. A new grid instance has never
   shown a page (Task 3, Step 1).
4. **Both empty variants:** in the built-in demo, a filter that matches nothing shows "No rows match the filters" and
   Clear filters. Clearing it returns to "No data available to display" and Reload (Task 3, Step 1).
5. **Narrow screens:** below `lg`, the four state demos stack in one column and each grid scrolls inside its frame
   (Task 3, Step 1).

---

### Task 1: The built-in empty state demo

**Files:**
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.Sample/Components/Docs/StatesSection.razor`
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.Sample/Components/Docs/DocSnippets.cs` (section 12 block)

**Interfaces:**
- Consumes: the section's existing `FetchNothingAsync(MaviGridQuery, CancellationToken)`.
- Produces: `DocSnippets.BuiltInEmpty` (`public const string`).

- [ ] **Step 1: Change the demo row to two columns and add the built-in demo first**

  In `StatesSection.razor`, change the row's class from `grid gap-6 lg:grid-cols-3` to `grid gap-6 lg:grid-cols-2`.
  Add a first cell in the same shape as the existing ones: an `h3` with `@DocStyles.Label mb-2` reading
  `No rows: built-in`, then a `@DocStyles.Demo` frame containing
  `<MaviGrid TKey="int" FetchData="FetchNothingAsync" Parameters="_emptyParameters" />`.
  Add the field `private readonly MaviGridParameters _emptyParameters = new() { EnableFilters = true };`.

- [ ] **Step 2: Add the snippet and show it**

  Add `DocSnippets.BuiltInEmpty` before `NoData`. It is the bare grid with `Parameters="_parameters"` and a `@code`
  block declaring `new() { EnableFilters = true }`. Its comment says that without `NoDataContent` the grid shows
  `NoDataAvailableTitle` and a Reload button, or "No rows match the filters" and Clear filters once a filter is
  applied. In the markup, add `<DocCode Caption="No rows, built-in" Code="@DocSnippets.BuiltInEmpty" />` before the
  `No rows` caption. Rename that caption to `No rows, NoDataContent`.

- [ ] **Step 3: Build**

  Run: `dotnet build -c Release` (from the repository root)
  Expected: `0 Warning(s)`, `0 Error(s)`

### Task 2: The loading demo

**Files:**
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.Sample/Components/Docs/StatesSection.razor`
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.Sample/Components/Docs/DocSnippets.cs` (section 12 block)

**Interfaces:**
- Consumes: the injected `GridData` (`IGridDataFactory<DbSampleItemOne, DocItemModel, int>`), and its
  `BuildPageAsync(query, cancellationToken: cancellationToken)` as used in `SelectionSection.razor`.
- Produces: `DocSnippets.Loading` (`public const string`).

- [ ] **Step 1: Add the demo below the OnFetchError note**

  Add a block with `mt-6`. Its header row (`flex items-center justify-between gap-4 mb-2`) holds an `h3` with
  `@DocStyles.Label` reading `Loading: each fetch in this demo waits 2 s`, and a `MaviButton` titled `Load again`
  with the same theme, variant and size as the buttons in `SelectionSection.razor`, wired to `LoadAgain`. Below the
  header goes a `@DocStyles.Demo` frame containing
  `<MaviGrid @key="_loadingDemoRun" TKey="int" FetchData="FetchSlowlyAsync" Parameters="_slowParameters" />`.

- [ ] **Step 2: Add the demo's code**

  - `private static readonly TimeSpan SlowServiceWait = TimeSpan.FromSeconds(2);`
  - `private readonly MaviGridParameters _slowParameters = new() { PageSize = 5, FetchWhilePrerendering = false };`
  - `private int _loadingDemoRun;`
  - `private async Task<MaviGridCollection<int>> FetchSlowlyAsync(MaviGridQuery query, CancellationToken cancellationToken)`:
    `await Task.Delay(SlowServiceWait, cancellationToken)`, then `GridData.BuildPageAsync`. Comment it like
    `FetchFailingAsync`: it stands in for a slow service, and real code doesn't wait.
  - `private void LoadAgain() => _loadingDemoRun++;`, with a comment that a new key gives a new grid, which has never
    shown a page, so it shows the circular indicator again.

- [ ] **Step 3: Add the snippet, show it, and update the bullet**

  Add `DocSnippets.Loading` after `Prerender`. It is a grid with `Parameters="_parameters"`, and a `@code` block
  declaring `new() { LoadingIndicatorDelayMilliseconds = 0 }`. Its comment says the markup needs nothing: a fetch
  that runs longer shows `MaviProgressCircular` over the empty grid on the first page and `MaviProgressLinear` above
  the rows after that, the default, 200, keeps quick fetches from flashing them, and 0 shows them at once. Add
  `<DocCode Caption="Loading indicator" Code="@DocSnippets.Loading" />` after the `While prerendering` block. In the
  last bullet, after "after that.", add "The Loading demo above waits 2 s on every fetch so you can see both."
  Rename the snippet block's comment header to `// 12. Empty, error, denied, prerender and loading states`.

- [ ] **Step 4: Build, run, and check that the prerender doesn't wait**

  Run: `dotnet build -c Release`. Expected: `0 Warning(s)`, `0 Error(s)`.
  Start: `dotnet run --project src/Maviray.Blazor.Components.Pro.Grid.Sample -c Release --no-build --urls http://localhost:5296`
  (in the background), then:
  `curl -s -o <scratch>/docs.html -w "%{http_code} %{time_total}\n" http://localhost:5296/docs`, where `<scratch>`
  is a temporary folder outside the repository.
  Expected: `200`, and a time well under 2 s (warm up with one request first).
  `grep -c "No rows: built-in\|Loading: each fetch in this demo waits 2 s\|No data available to display" <scratch>/docs.html`
  Expected: `3` or more. Leave the app running for Task 3.

### Task 3: Check in a browser, then commit

**Files:** none new. Commit only the four paths listed in Step 3.

- [ ] **Step 1: Hand the page to the maintainer**

  Ask the maintainer to open `http://localhost:5296/docs#states` and check:
  - Load again shows the circular indicator for about 2 s, then 5 rows.
  - Paging shows the thin bar above the current rows.
  - Paging twice quickly, or Load again mid-load, never shows "Data could not be loaded".
  - In the built-in demo, a filter shows "No rows match the filters" and Clear filters, and clearing it returns to
    "No data available to display" and Reload. Letters in the Id box do the same (Task 4).
  - On a narrow window, the four state demos stack in one column, the fetch-failed message isn't cut off (Task 4),
    and Load again stays on one line.

- [ ] **Step 2: Stop the app**

  Stop the `dotnet run` started in Task 2 by its task id.

- [ ] **Step 3: Commit, once the maintainer approves**

  Three commits, the library fixes first, so the docs commit describes behaviour that is already in place:
  1. `fix(grid-ui): keep the first-page states within a narrow grid`: the `min(20rem,100%)` lines of `MaviGrid.razor`
     and `MaviGridFetchStateTests.cs`.
  2. `fix(grid-ui): say no rows match while any filter box has text`: the rest of `MaviGrid.razor`,
     `MaviGrid.razor.cs` and `MaviGridToolbarAndStateTests.cs`.
  3. `docs(grid): show the built-in empty state and the loading indicators on the docs page`: the spec, this plan,
     `StatesSection.razor`, `DocSnippets.cs` and `tailwind-showcase-min.css`.

### Task 4: Two grid library fixes (added after the final review)

The maintainer asked for these after the final review. They run before Task 3's browser check, which covers them.

**Files:**
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.UI/Components/MaviGrid.razor`
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.UI/Components/MaviGrid.razor.cs`
- Test: `src/Maviray.Blazor.Components.Pro.Grid.UI.Tests/MaviGridFetchStateTests.cs`
- Test: `src/Maviray.Blazor.Components.Pro.Grid.UI.Tests/MaviGridToolbarAndStateTests.cs`

- [ ] **Step 1: Write the failing tests for the narrow grid**

  `FirstPageError_IsNeverWiderThanTheGrid` and `PrerenderPlaceholder_IsNeverWiderThanTheGrid` assert that the
  `fetch-error` and `prerender` states carry `style="min-width:min(20rem,100%)"`.
  Run: `dotnet test --project src/Maviray.Blazor.Components.Pro.Grid.UI.Tests -c Release --filter-method "*IsNeverWiderThanTheGrid*"`
  Expected: 2 fail, with `min-width:20rem`.

- [ ] **Step 2: Cap both minimum widths at 100%, then re-run Step 1's command**

  Expected: 2 pass.

- [ ] **Step 3: Write the failing test for the filter boxes**

  `NoRowsWithTextTheColumnCannotRead_SayNoRowsMatch_AndOfferToClearTheFilters`: an empty filterable grid with "abc"
  typed into the Id box says "No rows match the filters" in the empty state and in `[data-grid-status]`. Its button
  clears the box's `aria-invalid` and brings back `NoDataAvailableTitle`.
  Run: `dotnet test --project src/Maviray.Blazor.Components.Pro.Grid.UI.Tests -c Release --filter-method "*NoRowsWithTextTheColumnCannotRead*"`
  Expected: fails, finding "No data available to display".

- [ ] **Step 4: Add `private bool FiltersInUse => PageIsFiltered || _filterInput.Count > 0;`, use it for the empty
  state and `StatusText()`, then re-run Step 3's command**

  Expected: passes.

- [ ] **Step 5: Run every test, and update the docs text that says when "No rows match" shows**

  Run: `dotnet build -c Release`, then `dotnet test -c Release`. Expected: 0 warnings, and every test passes.
  The section's bullet and the `BuiltInEmpty` snippet comment say "once any filter box has text".
