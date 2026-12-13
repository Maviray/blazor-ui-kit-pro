# Design: show the empty and loading states in the docs

Date: 2026-12-13
Status: Proposed on `feature/docs-states-demos`
Scope: the sample app's Documentation page, plus two grid library fixes the maintainer added after the review (see
"Library fixes").

## Why

The sample app is for developers learning to use the grid, the maintainer included. They learn it from the
Documentation page, where each demo sits next to the code behind it. Section 12, "Empty, error, denied and loading
states", falls short in two ways:

- **Empty:** it shows only a custom `NoDataContent` message. The grid's built-in empty state, which most apps will
  use, isn't shown anywhere in the app.
- **Loading:** it describes the indicators in a bullet but never shows them. The sample's in-memory database
  answers every fetch well under the 200 ms `LoadingIndicatorDelayMilliseconds`, so no grid in the app ever shows
  the circular progress indicator or the progress bar.

## Goals

- Show the built-in empty state: the "No data available to display" title with a Reload button. Typing a filter
  that matches nothing in the same grid shows the other variant, "No rows match the filters" with Clear filters.
- Show the loading indicators working live: `MaviProgressCircular` over the empty grid while the first page loads,
  and the thin `MaviProgressLinear` above the rows on later pages, with a way to watch the first one again.
- Put the code that produces each new demo next to it, as the rest of the page does.

## Non-goals

- No change to the grid library (`Grid.UI`, `Core`) beyond the two fixes in "Library fixes".
- No new navigation tab (approach B below).
- No delay selector or other controls beyond "Load again".

## Anti-goals

- The slow demo must not slow down the rest of the page. In particular, the prerender must not wait for it.
- The code shown must not suggest adding a delay in real code. The demo's wait stays in the demo's own code,
  labeled as standing in for a slow service.

## Approaches

- **A. Extend section 12 (picked).** Add the built-in empty state next to the custom one, and a loading demo below
  them. All the states stay in one place with their code.
- **B. A new "States" tab.** A page just for state demos, with larger grids and controls. Rejected: it would be a
  second home for states, away from the code snippets developers learn from, and more to keep in sync.

## Design

**Layout.** The four state demos (built-in empty, custom empty, fetch failed, access denied) move from three columns
to two (`lg:grid-cols-2`), so each grid is wide enough to show its headers and filter row. The loading demo sits
below them at full width.

**Built-in empty state.** It is a new demo titled "No rows: built-in". It is a `MaviGrid` with no `NoDataContent`,
using the same empty fetch as the custom demo, with `EnableFilters = true` so that typing in a filter shows the
"No rows match the filters" variant.

**Loading demo.** It is titled "Loading: each fetch in this demo waits 2 s".

- Its fetch waits 2 seconds (`Task.Delay`, honouring the cancellation token), then builds the page from the same
  `DocItemModel` data the other docs demos use. A comment marks the wait as a stand-in for a slow service.
- `PageSize = 5`, so the pager has pages to click through.
- `FetchWhilePrerendering = false`, so the server-side prerender of the Documentation page doesn't wait for it.
- A **Load again** button (outlined, small `MaviButton`, as in the Selection section) re-creates the grid through
  `@key`. A new grid instance has never shown a page, so it shows the circular indicator again. Without the button,
  the first load is over before a reader scrolls down to section 12.
- Paging or refreshing shows the progress bar above the rows that are already there.

**Code.** There are two new `DocCode` blocks, backed by constants in `DocSnippets`:

- "Built-in empty state": the bare grid.
- "Loading indicator": `LoadingIndicatorDelayMilliseconds` with its default and 0, and a note that the grid shows
  the indicators by itself, with no markup needed.

The loading bullet in the section's list points at the demo.

## Library fixes

The review of the new demos turned up two grid problems. The maintainer asked for both to be fixed on this branch.

- **First-page states never wider than the grid.** Before a grid has columns, the prerender placeholder and the
  fetch-error state have a minimum width of 20rem, so a grid that doesn't fill its width doesn't collapse. The
  grid's root clips whatever is wider than the grid, so on a grid narrower than 20rem (a phone) the error message was
  cut off. The minimum becomes `min(20rem, 100%)`.
- **The empty state follows the filter boxes.** Text a column can't read, such as letters in a number column, is never
  applied as a filter. So an empty grid showed "No data available to display" and Reload while a filter box held
  text. Once any filter box has text, readable or not, the empty state and the status line say "No rows match the
  filters" and offer Clear filters, which empties the boxes. This was the maintainer's pick, over following only the
  filters that were applied.

## Verification

- The solution builds in Release with no warnings, and the tests pass, including new tests for the two library fixes.
- Run the sample and request `/docs`. The page answers without a 2-second wait, and the prerendered HTML contains
  the new demos' titles.
- In a browser, the maintainer checks the live behaviour: the circular indicator on load and on Load again, the bar
  when paging, both empty variants, and the fetch-error message on a narrow window.

## Left to the builder

- Exact caption wording within the page's existing style (`DocStyles`).
- The shape of the demo's fetch method, following `StatesSection`'s existing fetch methods.
