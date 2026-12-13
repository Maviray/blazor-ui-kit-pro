# Design: MaviGrid UI/UX improvements

Date: 2026-12-13
Status: Implemented on `feature/grid-ux-improvements`, waiting for a hand test before it merges to `develop`
Target release: the next release after the move to Maviray.Blazor.Components 1.0.0

## Principle

MaviGrid should behave like the Material 1.0 components it is built on: usable with the keyboard and a screen
reader, coloured from the theme's role tokens, and drawn with the bundled icons. Where Material 1.0 already ships a
piece the grid needs (the menu button, the pager, the icons, the progress indicators), the grid uses it instead of
its own copy.

## Problem

A UI/UX review of `MaviGrid.razor`, `MaviGrid.razor.cs`, `MaviGridRowView.razor` and `MaviGridLayout.cs` found 21
issues. Five of them leave users stuck or misled:

1. The ⋯ menus are placed at the mouse position. A click made with Enter or Space reports 0,0, so the menu opens
   248px off the left edge. The menus have no Escape, no arrow keys and no focus handling.
2. Hiding a column keeps its filter and sort active, with nothing on screen to show them.
3. Filter text the grid can't read (a word in a number column, a date in another format) is dropped without notice,
   so the grid shows unfiltered rows as if the filter worked.
4. The empty and error states remove the pager, the column chooser, and on an error also the headers and filters.
5. Row checkboxes have no accessible name.

The other sixteen are about structure for assistive technology, keyboard access, consistency with Material 1.0 and
missing everyday features (select all, first and last page, typed filters). Each one is a decision below.

## Goals

1. Every control of the grid works with the keyboard and has an accessible name.
2. What filters, sorts and selects the rows is always visible.
3. The headers, filters, toolbar and page size stay on screen in every state that has columns.
4. The grid takes its colours from the theme and its icons from Material 1.0, so apps no longer need LineIcons for
   the grid.
5. Existing app code compiles. Changed behaviour is listed under "Changes apps can notice".

## Non-goals

- A date picker in the filter row. A `DateTime` column can hold a date, a time or both, and the column doesn't say
  which; that needs a new column property first.
- Formatting numbers and dates for the user's culture. Cells and filters both use the invariant format today, and
  changing one without the other would break filtering.
- Parameters for every new text. New texts are English constants in one internal class (`MaviGridText`), so a later
  change can make them localizable in one place.
- Resizing or reordering columns, editing cells, an interactive (`role="grid"`) keyboard model with arrow keys
  between cells.

## Decisions

### Structure and look

**D1. Table semantics.** The grid renders `role="table"`, with two `role="rowgroup"` groups (header and filter rows;
data rows), `role="row"` on every row and `role="columnheader"` / `role="cell"` on every cell. Rows and row groups
stay `display: contents`, as in Material 1.0's `MaviCssGridTable`. A sortable column header carries
`aria-sort="ascending" | "descending" | "none"`. The actions column header holds visually hidden text "Actions".

**D2. A focusable scroll region.** The table sits in `<div role="region" tabindex="0" aria-label="…">`, which scrolls,
so a keyboard user can tab to it and scroll a wide table with the arrow keys. Its name is the component's `Title`
parameter (inherited from `MaviComponentBase`), else "Table". The table inside has no name of its own, as in
Material 1.0's `MaviCssGridTable`, so a screen reader doesn't announce the name twice.

**D3. Theme colours.** Stock `zinc` classes go. Borders use `--theme-default-two`, cell text `--theme-default-nine`,
stripes and the filter row `--theme-default-one`, row hover `--theme-default-two`, surfaces `--color-white`. Row
dividers are a bottom border on each cell (the old `divide-y` drew nothing on `display: contents` rows).

**D4. The library's focus outline.** The filter inputs, page-size select and page input drop `focus:outline-none` and
their own primary ring, and use `focus:ring-0`, so the 2px outline that Material 1.0 draws for every control shows.

**D5. Bundled icons.** Every icon the grid draws itself is a `MaviIcon`: sort arrows (`ChevronUp`, `ChevronDown`,
`ChevronUpDown`), the ⋯ buttons (`EllipsisHorizontal`), the filter clear buttons (`XMark`) and the pager chevrons
(through `MaviTablePagination`). Row action icons stay strings that the app supplies. The README no longer asks for
the LineIcons stylesheet.

**D6. Numbers line up.** Cells, headers and filter inputs of `Int` and `Decimal` columns are right-aligned, with
`tabular-nums` on the cells.

**D7. Non-sortable headers at full contrast.** They lose `opacity-70`. Sortable headers are marked by their icon (D15)
instead.

### Toolbar, states and loading

**D8. Toolbar.** A toolbar row (`data-grid-toolbar`) sits above the table whenever the columns are known (not while a
prerender placeholder shows). Left: the selection summary (D19) and "Clear filters" (D13). Right: "Columns" (D10) and
the grid menu (D11).

**D9. Controls stay in every state.** The header row and the filter row render whenever columns are known, also with
no rows and after a fetch error. The no-rows, access-denied and fetch-error messages render in one full-width row of
the table body. The footer (page size) renders for every allowed page, with no rows too; the row range, page input
and pager buttons render when the page has rows. An access-denied page keeps today's rule: headers, no filter row, no
select column, no footer.

**D10. Columns dialog.** The toolbar's "Columns" button opens it.
- Title "Columns", confirm button "Apply", and a "Show all" button above the checkboxes.
- Apply with no column checked keeps the dialog open and shows "Choose at least one column."
- New grid parameters `InitialHiddenColumnKeys` (read once, when the grid starts) and `OnHiddenColumnKeysChanged`
  (raised with the new set after the dialog or `SetColumnVisible` changes it), so an app can remember the choice.
- Hiding a column clears its filter, and if the rows were sorted by it, returns to the default order; when either
  happened, the grid fetches page 1 again. Columns hidden through `InitialHiddenColumnKeys` don't change the initial
  sort: that is the app's own choice.

**D11. Menus are Material menu buttons.** The grid menu (toolbar) and each row's ⋯ menu are `MaviMenuPopup`s: the
WAI-ARIA menu-button pattern (Enter, Space, arrows, Home, End, type-ahead, Escape, focus returns to the button),
placed from the button by Material's script, which also follows scrolling. The grid's own mouse-position placement,
open/close state and outside-click listener go, and with them the public `MaviGrid.HandleOutsideClick`.
- The grid menu is named by the new `MaviGridParameters.GridMenuTitle`, default "More options". Row menus keep
  `ContentMenuTitle` ("Actions"), so the two no longer share a name.
- A row menu opens upward, when Material's script can't place it, on the last two rows of a page with more than
  three rows.
- Disabled items stay focusable and do nothing, as in Material 1.0.

**D12. Loading.** While the first page loads, the circular indicator shows over the empty grid, as today. A later
fetch shows a thin `MaviProgressLinear` across the top of the table instead of covering the rows. Either shows only
when the fetch takes longer than the new `MaviGridParameters.LoadingIndicatorDelayMilliseconds` (default 200), so
quick fetches don't flash. `aria-busy` stays true for the whole fetch.

**D13. State messages and actions.**
- No rows with an active filter: "No rows match the filters" and a "Clear filters" button.
- No rows without filters: `NoDataAvailableTitle` and a "Reload" button. Both buttons clear the filters and fetch
  with a fresh count, as the old icon button did.
- Fetch error: `FetchErrorTitle` and a "Try again" button.
- The toolbar shows "Clear filters" whenever a filter has text.
- Buttons are `MaviButton`s with a visible label, not icon-only buttons.

**D14. Result announcements.** A visually hidden `role="status"` region states the result after each fetch:
"Rows 11–20 of 245, sorted by Name, descending", "No rows match the filters", or the no-data text. The no-rows
message itself loses `role="status"`, so it isn't announced twice. Errors and denials keep `role="alert"`.

### Sorting, filtering, selection and paging

**D15. Sorting.** Sortable headers show `ChevronUpDown` in a muted colour while not sorted, and `ChevronUp` or
`ChevronDown` while sorted. A click cycles ascending → descending → not sorted (the data source's default order).
`MaviGridParameters.SortColumnKey` and `SortOrder` still set the first sort.

**D16. Typed filters.**

| Column type | Control | Applies |
|---|---|---|
| `String` | text box, placeholder `FilterPlaceholderText` | after `FilterDebounceMilliseconds`, substring match |
| `Int`, `Decimal` | text box with `inputmode` numeric / decimal, placeholder "Equals…" | after the pause, equality |
| `DateTime`, `TimeSpan`, `Char`, `Guid` | text box, placeholder "Equals…" | after the pause, equality |
| `Bool` | select: All, `TrueText`, `FalseText` | at once |
| `Enum` | select: All, then each option's text | at once |

- Text boxes have a ✕ button (`data-filter-clear`, "Clear filter {column}") while they hold text. It clears the
  filter, fetches at once, and puts focus back in the box.
- A select's "All" clears its filter.
- Bool and enum filters match the chosen option exactly; typing part of an option's text no longer applies.

**D17. Text a filter can't read.** The grid keeps what the user typed separately from the filters it applied. Text a
column can't read (for example "abc" in an `Int` column) is shown with `aria-invalid="true"`, an alert-coloured
border and a hint below the box ("Enter a whole number", "Enter a number, like 12.5", "Enter a date or time, like
2026-12-31", "Enter a duration, like 1:30:00", "Enter one character", "Enter a complete ID"), linked with
`aria-describedby`. No fetch happens, and the rows stay those of the filters that were applied last.

**D18. Accessible row checkboxes.** Each row checkbox is named "Select row {text of the first visible cell}", or the
row key when no column is visible.

**D19. Selection.**
- The select column comes first, before the data columns.
- Its header is a checkbox, "Select all rows on this page": checked when every row of the page is selected,
  half-checked when some are. Checking it selects the page's rows; clearing it deselects them. Rows on other pages
  stay as they are.
- Selected rows have the primary tonal background (`--theme-primary-tonal`).
- While rows are selected, the toolbar shows "{n} selected", "({m} not on this page)" when some are on other pages,
  and a "Clear selection" button.

**D20. Pager.** The footer reads: "Rows per page [10]" on the left; "1–10 of 245", "Page [3] of 25" (a visible label
on the page input) and `MaviTablePagination`'s first, previous, next and last buttons on the right. The buttons take
`GoToFirstPageText`, `GoToPreviousPageText`, `GoToNextPageText` and `GoToLastPageText` from the parameters.

**D21. Links and buttons in cells.**
- With `OnCellClick`, each cell's content is a `<button type="button">`, so the keyboard reaches it.
- New grid parameter `CellHref` (`Func<TKey, string, string?>`, row key and column key to an address). When it returns
  an address, the cell's content is an `<a href>`: it navigates by itself, opens in a new tab with Ctrl or a middle
  click, and doesn't raise `OnCellClick`.
- Navigational columns keep their semibold text and underline on hover.

**D22. Optional sticky header.** New `MaviGridParameters.MaxHeight` (a CSS length, default `null`). When set, the
table region scrolls vertically within that height and the header row sticks to its top. Without it the page scrolls
and nothing sticks, as today.

## API changes

| Member | Change |
|---|---|
| `MaviGrid.HandleOutsideClick(string)` | removed (was infrastructure for the old menus; documented as not for app code) |
| `MaviGrid.CellHref` | new parameter, D21 |
| `MaviGrid.InitialHiddenColumnKeys` | new parameter, D10 |
| `MaviGrid.OnHiddenColumnKeysChanged` | new parameter, D10 |
| `MaviGrid.Title` | inherited parameter, now the accessible name of the table, D2 |
| `MaviGridParameters.GridMenuTitle` | new, default "More options", D11 |
| `MaviGridParameters.LoadingIndicatorDelayMilliseconds` | new, default 200, D12 |
| `MaviGridParameters.MaxHeight` | new, default `null`, D22 |
| `TableParameters.GoToFirstPageText`, `GoToLastPageText` | now used, D20 |
| `TableParameters.ContentMenuTitle` | now names only the row menus, D11 |

## Changes apps can notice

- The select column moves from after the data columns to before them (D19).
- The grid menu moves from the actions column header to the toolbar, and is named "More options" (D8, D11).
- The column chooser moves from the footer to the toolbar and is a "Columns" text button (D8, D10).
- A third click on a sorted header returns to the default order (D15).
- Bool and enum filters are selects; number filters stop accepting text they can't read (D16, D17).
- Hiding a column clears its filter and sort (D10).
- Cells of a grid with `OnCellClick` are buttons (D21).
- The grid's colours follow the theme tokens (D3); pager buttons are Material's (D20).
- The grid no longer needs the LineIcons stylesheet. Apps whose row action icons use LineIcons keep loading it.
- A quick fetch shows no indicator; a slow fetch after the first page shows a progress bar instead of covering the
  rows (D12).
- The empty state's button reads "Reload" or "Clear filters", the error state's "Try again" (D13).

## Tests

bUnit tests in `Maviray.Blazor.Components.Pro.Grid.UI.Tests` pin each decision: roles and `aria-sort` (D1, D2),
alignment classes (D6), toolbar content in each state (D8, D9, D13), the columns dialog rules and callbacks (D10),
menu items raising the grid's callbacks (D11), the delayed loading indicator (D12), status texts (D14), the sort cycle
(D15), filter controls per type, the clear button and invalid text (D16, D17), checkbox names, select all and the
summary (D18, D19), the pager (D20), cell buttons and links (D21) and the sticky header classes (D22). Existing tests
that pinned replaced behaviour (mouse-placed menus, the outside-click method, the select column's position, the
bool/enum text match) change with it.

## Hand test

bUnit renders markup; these need a browser, in the sample app (`/docs` and `/`):

1. Open a row menu and the grid menu with the keyboard (Tab to ⋯, Enter): the menu opens next to its button, arrows
   move, Escape closes it and focus returns.
2. Scroll the page with a menu open: the menu follows its button.
3. Tab into a wide grid and scroll it sideways with the arrow keys.
4. Type "abc" into a number filter: red border and hint, the rows don't change.
5. Hide a filtered column in "Columns": the filter goes and the rows come back.
6. Check the colours, the focus outline on filters and selects, and the right-aligned numbers.
7. Filter to no rows: headers, filters, toolbar and "Rows per page" stay.
8. With a screen reader: header names with cells, sort state, row checkbox names, the result announcement after
   paging.
9. Throttle the network (or use a slow data source): the progress bar appears only on slow fetches.

## Documentation

The same change updates the README, the sample app's `/docs` page and the `mavi-grid` skill in
`plugins/maviray-grid`, which described the old menu placement, the select column position and the LineIcons
requirement.
