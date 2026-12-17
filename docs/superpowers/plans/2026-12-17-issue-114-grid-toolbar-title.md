# Grid toolbar title Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `MaviGrid` shows its `Title` on the left of the toolbar, followed by a light divider before the selection
summary and the clear buttons, and the samples and docs show it.

**Architecture:** The title and divider are markup in `MaviGrid.razor`'s toolbar, styled by constants on
`MaviGridLayout`, like the rest of the toolbar. No new parameter: `Title` comes from `MaviComponentBase` and already
names the table region for screen readers. The Grid.UI build regenerates `maviray.grid.min.css` from the sources.

**Tech Stack:** Blazor (.NET 10), Tailwind CSS 4 via the projects' post-build `npm run buildcss`, bUnit + xUnit v3.

**Spec:** `docs/superpowers/specs/2026-12-17-grid-toolbar-title-design.md` (issue #114)

## Global Constraints

- No title (null or whitespace): no title and no divider; the toolbar's markup is as before.
- Title style: the kit's `Tailwind.Theme.Typography.TITLE_SMALL` (`text-sm font-semibold leading-snug font-heading`) and
  `text-(--theme-default-ten)`; one line, `truncate`, `min-w-0`; its `title` attribute holds the full title.
- Divider: `aria-hidden="true"`, 1px wide (`w-px`), 20px tall (`h-5`), `bg-(--theme-table-border)`, `shrink-0`; only when
  the title shows and the selection summary or Clear filters shows.
- The region's `aria-label` stays `Title`, or "Table" without one.
- Match each file's line endings (CRLF in the working tree, except `AppearanceSection.razor` and the `.min.css` files: LF).
- Commit only when the maintainer asks; stage explicit paths.

## Review Focus

- A whitespace-only `Title` behaves as no title: no title, no divider, region named "Table" (Task 1 test).
- A long title shortens instead of pushing Columns and ⋯ off the toolbar: the left group needs `min-w-0` too, or the
  title can't shrink (Task 1 test on the classes; browser check in Task 2).
- A `Title` changed after the first render shows the new text (Task 1 test).
- The divider sits between the title and the first item after it, whichever that is: the selection summary, or Clear
  filters when nothing is selected (Task 1 tests).
- Selected rows on other pages ("3 not on this page") change the summary text, not the order (covered by the
  selection-order test; no extra test).

---

### Task 1: Title and divider in the toolbar

**Files:**
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.UI/Components/MaviGridLayout.cs` (constants next to `ToolbarCss`)
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.UI/Components/MaviGrid.razor:78-95` (the toolbar's left group)
- Modify (build output): `src/Maviray.Blazor.Components.Pro.Grid.UI/wwwroot/css/maviray.grid.min.css`
- Test: `src/Maviray.Blazor.Components.Pro.Grid.UI.Tests/MaviGridToolbarAndStateTests.cs`

**Interfaces:**
- Produces: `MaviGridLayout.ToolbarTitleCss` and `MaviGridLayout.ToolbarDividerCss` (both `public const string`; the
  title's interpolates the kit's `TITLE_SMALL` constant); markup `[data-grid-title]` and `[data-grid-title-divider]`.

- [ ] **Step 1: Write the failing tests** in `MaviGridToolbarAndStateTests`:
  - `Title_ShowsAtTheLeftOfTheToolbar`: `Title="Orders"` → `[data-grid-toolbar] [data-grid-title]` text `"Orders"`,
    attribute `title` `"Orders"`; classes include `text-sm`, `font-semibold`, `font-heading`, `text-(--theme-default-ten)`,
    `truncate`, `min-w-0`; its parent (the left group) has `min-w-0`; `[data-grid-region]` `aria-label` is `"Orders"`.
  - `NoTitle_LeavesTheToolbarAsBefore`: with no `Title`, and with `Title="   "` → no `[data-grid-title]`, no
    `[data-grid-title-divider]`, region `aria-label` `"Table"`.
  - `TitleAlone_HasNoDivider`: `Title="Orders"`, nothing selected, no filter text → no `[data-grid-title-divider]`.
  - `Divider_SeparatesTheTitleFromTheSelection`: `DisplaySelectColumn = true`, `Title="Orders"`, check row 1's checkbox →
    the left group's children in order are `[data-grid-title]`, `[data-grid-title-divider]` (with `aria-hidden="true"`,
    classes `w-px`, `h-5`, `bg-(--theme-table-border)`), `[data-selection-summary]`.
  - `Divider_SeparatesTheTitleFromClearFilters`: `Filterable()`, `Title="Orders"`, type into the Name filter → the
    divider comes right after the title and before `[data-clear-filters]`; no `[data-selection-summary]`.
  - `ChangedTitle_ShowsTheNewText`: render with `Title="Orders"`, then `grid.Render(b => b.Add(x => x.Title, "Invoices"))`
    → `[data-grid-title]` text `"Invoices"`.

- [ ] **Step 2: Run them and see them fail**

  Run: `dotnet test --project src/Maviray.Blazor.Components.Pro.Grid.UI.Tests -c Release --filter-class "*MaviGridToolbarAndStateTests"`
  Expected: the title and divider tests fail (no `[data-grid-title]`); `NoTitle_LeavesTheToolbarAsBefore` passes.

- [ ] **Step 3: Implement**
  - `MaviGridLayout`: `ToolbarTitleCss` = `TITLE_SMALL` + `text-(--theme-default-ten) truncate min-w-0`;
    `ToolbarDividerCss` = `"h-5 w-px shrink-0 mx-1 bg-(--theme-table-border)"`.
  - `MaviGrid.razor`: add `min-w-0` to the left group; first in it, when `!string.IsNullOrWhiteSpace(Title)`, the title
    span; then the divider span when a title shows and (`_selectedKeys.Count > 0` or `_filterInput.Count > 0`).

- [ ] **Step 4: Build and run the whole UI test project**

  Run: `dotnet build Maviray.Blazor.Components.Pro.slnx -c Release` then
  `dotnet test --project src/Maviray.Blazor.Components.Pro.Grid.UI.Tests -c Release --no-build`
  Expected: 0 warnings; all tests pass. `maviray.grid.min.css` now has rules for `.font-heading`, `.h-5`, `.w-px`,
  `.bg-\(--theme-table-border\)` (check with `grep -o`).

- [ ] **Step 5: Commit** (when the maintainer asks): the four files above, subject `#114 show the grid's Title in the toolbar`.

### Task 2: Showcase and documentation

**Files:**
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.Sample/Components/Pages/Home.razor` (the `<MaviGrid>`: add `Title`)
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.Sample/Components/Docs/AppearanceSection.razor` (first demo grid
  gets a `Title`; the paragraph after the snippet says what it does)
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.Sample/Components/Docs/DocSnippets.cs` (`Appearance`: the same `Title`)
- Modify: `src/Maviray.Blazor.Components.Pro.Grid.Sample/Components/Docs/DocReference.cs:30` (the `Title` row)
- Modify: `README.md:371` (the `Title` row), `plugins/maviray-grid/skills/mavi-grid/references/api.md:44` (the `Title`
  row), `plugins/maviray-grid/skills/mavi-grid/references/recipes.md` ("Look and texts": the `Title` sentence)
- Modify (build output): `src/Maviray.Blazor.Components.Pro.Grid.Sample/wwwroot/css/tailwind-showcase-min.css`, if the
  build changes it

**Interfaces:**
- Consumes: Task 1's `Title` rendering.

- [ ] **Step 1: Set the titles**: Home `Title="Sample items"`; docs demo `Title="Items"`, in the markup and in
  `DocSnippets.Appearance`.
- [ ] **Step 2: Describe `Title` everywhere it's listed** as "shown at the left of the toolbar, and the table's name for
  screen readers ("Table" when not set)". The docs paragraph and the recipe add: the selection and Clear filters follow
  it after a divider; a long title ends in "…".
- [ ] **Step 3: Build, run all tests, and look**

  Run: `dotnet build Maviray.Blazor.Components.Pro.slnx -c Release`,
  `dotnet test --solution Maviray.Blazor.Components.Pro.slnx -c Release --no-build`, then run the sample
  (`--launch-profile http`) and screenshot the Home grid in headless Chrome: once as loaded, once with rows selected and
  filter text typed, and once with a 200-character title set in the browser's DOM to confirm it truncates and Columns
  and ⋯ stay in place.
  Expected: 0 warnings; all tests pass; the screenshots match the spec's sketch.

- [ ] **Step 4: Commit** (when the maintainer asks): the files above, subject `#114 show the grid title in the samples and docs`.
