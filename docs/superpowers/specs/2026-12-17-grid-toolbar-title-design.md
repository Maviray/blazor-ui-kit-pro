# Design: show the grid's title in the toolbar

Date: 2026-12-17
Status: Approved, on `feature/114-grid-toolbar-title`
Work item: #114

## Why

The toolbar above the header has free space on its left: today it holds only the selection summary, Clear
selection and Clear filters, which come and go. An app has no way to say in the grid what the grid holds, so a page
with several grids needs its own headings around them. The free space is the natural place for a title.

## Goals

- A grid with a `Title` shows it on the left of the toolbar.
- The items that come and go follow the title, after a light divider.
- The samples and docs show the title, so developers find it.

## Non-goals

- No new parameter: `Title` already exists (from `MaviComponentBase`) and is the table's accessible name.
- No custom title content (icons, counts, links): plain text only.
- No change to the right side of the toolbar (Columns, the grid menu).

## Anti-goals

- A grid without a `Title` must look exactly as it does today.
- The title must not push the Columns button or the grid menu off the toolbar: a long title shortens, it doesn't grow.

## Approaches

- **A. Show the existing `Title` (picked by the maintainer).** No new API. The visible title and the screen readers'
  name stay one text. An app that already sets `Title` starts showing it, which is a visible change on update.
- **B. A new parameter, such as `MaviGridParameters.ToolbarTitle`.** Leaves today's `Title` users unchanged, but
  splits one idea over two settings and lets the visible title and the accessible name drift apart.
- **C. A `TitleContent` render fragment.** The most flexible, and more than the request needs; it can come later on top
  of A if an app needs rich content.

## Design

```
| Sample items  │  10 selected  Clear selection          Columns  ⋯ |
```

- **Title:** a `<span data-grid-title>` first in the toolbar's left group, in the kit's `TITLE_SMALL` (14px semibold,
  heading font) and `--theme-default-ten`. Plain text, not a heading element: the grid can't know the page's heading
  levels. It carries the title as its `title` attribute, so a shortened title shows in full on hover.
- **One line:** the title doesn't wrap. It shrinks with an ellipsis (`truncate`, `min-w-0`) before it can push the
  right-hand buttons out.
- **Divider:** a `<span data-grid-title-divider aria-hidden="true">`, 1px wide and 20px tall, in
  `--theme-table-border`, between the title and the first item after it. It shows only when a title shows and
  something follows it (the selection summary or Clear filters).
- **Accessible name:** unchanged. The scroll region keeps `aria-label` = `Title`, or "Table" without one.
- **No title** (null or whitespace): no title, no divider; the toolbar renders as before.

## Showcase

- The Home page grid sets a title.
- The docs' "Look and texts" demo sets one, its snippet shows it, and its text explains it.
- The docs' reference, the README's `MaviGrid` table, and the mavi-grid skill (`api.md`, the "Look and texts" recipe)
  describe `Title` as shown in the toolbar and read by screen readers.

## Left to the builder

- The spacing around the divider, within the toolbar's existing `gap-2`.
- The Home page's and the docs demo's title texts.
- Which test class holds the new tests (the toolbar's or the appearance tests).
