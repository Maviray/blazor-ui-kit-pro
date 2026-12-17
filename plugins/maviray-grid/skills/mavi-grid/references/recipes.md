# MaviGrid recipes

One recipe per feature, each the smallest code that does it. Every recipe assumes the setup in `SKILL.md` and this
page shape:

```razor
@inject IGridDataFactory<Order, OrderGridModel, int> GridData

<MaviGrid TKey="int" FetchData="FetchPageAsync" />

@code {
    private Task<MaviGridCollection<int>> FetchPageAsync(MaviGridQuery query, CancellationToken cancellationToken) =>
        GridData.BuildPageAsync(query, Options, cancellationToken);   // Options: a static GridFetchOptions, or omit
}
```

The examples use `Order` (Id, Number, Status, Total, Margin, IsPaid, CreatedOn, Notes, Customer) and `Customer` (Id,
Name, Phone, Region).

## Contents

Sorting, paging, filtering · Row actions · Grid menu · Cell clicks · Selection · Look and texts · Column widths ·
Badges and formatting · Related data · Narrowing rows · States · Access and audit · Fast paging · Your own service · Custom data
source · The grid model

## Sorting, paging, filtering

```razor
<MaviGrid TKey="int" FetchData="FetchPageAsync" Parameters="_parameters" />

@code {
    private readonly MaviGridParameters _parameters = new()   // a field: created once
    {
        SortColumnKey = "CreatedOn",        // model property name
        SortOrder = SortOrder.Descending,
        PageSize = 25,
        PageSizeOptions = [25, 50, 100],
        EnableFilters = true,
        FilterDebounceMilliseconds = 300
    };
}
```

- Only columns with a data item path can be sorted and filtered (see The grid model); others show no button or box.
- Filters: text contains; numbers, dates, ids equal; booleans and enums are a select (All + options), applied at once.
  A date with no time of day, on a date or date-time column, matches that whole day (in UTC for `DateTimeOffset`):
  `07 Dec 2026` or `2026-12-07` finds every row of 7 December. Text a column can't read (`abc` in a number column) is
  marked with a hint and not sent; a value the column can't hold (`99999999999` for an `int`) matches no rows. Values
  reach SQL as parameters.
- A header click sorts ascending, then descending, then returns to the default order.

## Row actions

```csharp
// OrderGridModel
public IEnumerable<IMaviRowContextMenuItem<int>> GetContextActions() =>
[
    new MaviRowContextMenuItem<int> { Key = Id, Title = "Edit", Icon = "lni lni-pencil-1",
        ThemeColorScheme = ThemeColorScheme.Primary, ElementVariant = ElementVariant.Text, ElementSize = ElementSize.Small },
    new MaviRowContextMenuItem<int> { Key = Id, Title = "Delete", Icon = "lni lni-trash-3",
        ThemeColorScheme = ThemeColorScheme.Alert, ElementVariant = ElementVariant.Text, ElementSize = ElementSize.Small }
];
```

```razor
<MaviGrid @ref="_grid" TKey="int" FetchData="FetchPageAsync" Parameters="_parameters" OnRowContextMenuClick="OnRowActionAsync" />

@code {
    private MaviGrid<int>? _grid;
    private readonly MaviGridParameters _parameters = new() { TableRowContextMenuDisplayStyle = TableRowContextMenuDisplayStyle.Icons };

    private async Task OnRowActionAsync(IMaviRowContextMenuItem<int> action)
    {
        // action.Key is the row key. Check the user may do this here; the grid doesn't.
        if (action.Title == "Delete") { await Orders.DeleteAsync(action.Key); await _grid!.RefreshAsync(); }
    }
}
```

`DropDown` (the default) puts the actions in a ⋯ menu per row, a keyboard-accessible Material menu button named by
`ContentMenuTitle`. `Icons` shows each action as an icon button: `Icon` is a CSS class of the app's icon set (here
LineIcons 5, `lni lni-…`), so load that stylesheet.

## Grid menu

```razor
<MaviGrid @ref="_grid" TKey="int" FetchData="FetchPageAsync"
          ConstructMainContextMenu="BuildMenuAsync" OnMainContextMenuButtonClick="OnMenuItemAsync" />

@code {
    private MaviGrid<int>? _grid;

    // Built at start and on RefreshAsync(); return [] for no menu.
    private static Task<IEnumerable<IMaviContextMenuItem>> BuildMenuAsync() =>
        Task.FromResult<IEnumerable<IMaviContextMenuItem>>(
        [
            new MaviContextMenuItem { Key = "export", Title = "Export to CSV" },
            new MaviContextMenuItem { Key = "refresh", Title = "Refresh" },
            new MaviContextMenuItem { Key = "archive", Title = "Archive", Disabled = true }
        ]);

    private async Task OnMenuItemAsync(IMaviContextMenuItem item)
    {
        if (item.Key == "refresh") await _grid!.RefreshAsync();
    }
}
```

## Cell clicks

```csharp
// OrderGridModel: Navigational shows the column bold, like a link
[GridDataProperty(2, MaviGridColumnCellBehavior.Navigational)]
public string Number { get; set; } = "";
```

```razor
<MaviGrid TKey="int" FetchData="FetchPageAsync" OnCellClick="OnCellClick" />

@code {
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private void OnCellClick(CellClickParameters<int> cell)
    {
        if (cell.CellBehavior == MaviGridColumnCellBehavior.Navigational) Navigation.NavigateTo($"/orders/{cell.RowKey}");
    }
}
```

Without `OnCellClick`, cells register no click handlers; with it, each cell's content is a button. When a cell only
opens a page, prefer a real link, which users can open in a new tab:

```razor
<MaviGrid TKey="int" FetchData="FetchPageAsync" CellHref="CellHref" />

@code {
    private static string? CellHref(int key, string column) => column == "Number" ? $"/orders/{key}" : null;
}
```

## Selection

```razor
<MaviGrid @ref="_grid" TKey="int" FetchData="FetchPageAsync" Parameters="_parameters" />
<MaviButton Title="Delete selected" OnClick="DeleteSelectedAsync" />

@code {
    private MaviGrid<int>? _grid;
    private readonly MaviGridParameters _parameters = new() { DisplaySelectColumn = true };

    private async Task DeleteSelectedAsync(MouseClickEventArgs _)
    {
        var keys = _grid!.SelectedKeys.ToArray();   // kept across pages; check access again before acting
        await Orders.DeleteAsync(keys);
        _grid.ClearSelection();
        await _grid.RefreshAsync();                // fresh count and page
    }
}
```

`_grid.SetColumnVisible("Notes", false)` hides a column; `HiddenColumnKeys` lists hidden ones. Users can do the same
with the Columns button in the toolbar. Hiding a column clears its filter, and its sort if the rows were sorted by it.
To keep the user's choice, save it in `OnHiddenColumnKeysChanged` and pass it back in `InitialHiddenColumnKeys`. The
header checkbox selects the page's rows, and the toolbar counts the selection and can clear it.

## Look and texts

```csharp
private readonly MaviGridParameters _parameters = new()
{
    Striped = true,
    Condensed = true,
    MaxCellCharsToDisplay = 40,                 // "..." after 40 chars; tooltip has the full text
    RowsPerPageText = "Zeilen pro Seite",
    SelectNumberOfRowsToDisplayText = "Anzahl der Zeilen",
    GoToFirstPageText = "Erste Seite",
    GoToPreviousPageText = "Zurück",
    GoToNextPageText = "Weiter",
    GoToLastPageText = "Letzte Seite",
    FilterPlaceholderText = "Suchen...",
    ContentMenuTitle = "Aktionen",
    GridMenuTitle = "Weitere Optionen",
    NoDataAvailableTitle = "Keine Daten",
    AccessDeniedTitle = "Kein Zugriff",
    FetchErrorTitle = "Daten konnten nicht geladen werden"
};
```

`Class` and `Style` on `<MaviGrid>` style its outer element. Use the `material-css-styling` skill for classes.
`MaxHeight = "32rem"` keeps the header row on screen while the rows scroll. `Title` on `<MaviGrid>` is shown at the left
of the toolbar, already while the first page loads, and names the table for screen readers. When rows are selected or
filters are set, the selection count, Clear selection and Clear filters follow it after a short divider. A long title
ends in "…" and shows in full on hover. On a toolbar narrower than 56rem the title and the divider give way to the
selection and Clear filters, so don't put anything there the user must read.

The header (filter row included) and the pager sit on a band: a `--theme-table-header` (`#F7F7F5`) background with
`--theme-on-table-header` (`#59636E`) text. Column titles are small, uppercase and letter-spaced. The outline and the
lines under the titles, under the filters, between rows and above the pager are `--theme-table-border` (`#D8DEE4`).
They are the theme's table tokens, which `MaviInMemoryTable` and `MaviCssGridTable` use too: override the three on
`:root` to restyle the grid and those tables alike. The toolbar above the header is a slightly darker shade of the band,
mixed from `--theme-table-header`, so it follows an override of the band.

## Column widths

The grid fills its parent's width. Columns keep their width (up to 200px, more if the content needs it) unless they
stretch; with no stretching column visible, the actions column takes the free width (⋯ at the right edge). The free
width is what is left once every other column reaches 200px, so in a narrow grid a stretching column gets only the room
its content needs.

```csharp
// On the model: every grid of this model stretches these columns.
[GridDataProperty(2)] [GridStretch]    public string Number { get; set; } = "";       // weight 1
[GridDataProperty(8)] [GridStretch(2)] public string? Notes { get; set; }              // twice Number's share of the free width
[GridNavProperty(9)]  [GridStretch]    public CustomerColumns? Customer { get; set; }  // each nested column stretches

// Per grid: replaces the model's marks for this grid only ({} = none stretch, so the actions column fills).
// Keys are column keys; an unknown key is ignored without an error.
private readonly MaviGridParameters _parameters = new() { StretchColumns = new Dictionary<string, int> { ["Notes"] = 2, ["Customer.Name"] = 1 } };

// Shrink to the columns instead of filling the width.
private readonly MaviGridParameters _compact = new() { FillWidth = false };
```

`StretchColumns` is read when the grid's parameters are set: assign a new dictionary to change it. A column hidden
by the user or by an access policy gets no width; if every stretching column is hidden, the actions column fills again.

## Badges and formatting

```csharp
// OrderGridModel
[Display(Name = "Status")] [GridDataProperty(3)] [GridAdvancedDisplay]   // badge
public OrderStatus Status { get; set; }                                 // text from [Display] on each enum member

[Display(Name = "Paid")] [GridDataProperty(4)] [GridBooleanDisplayValues("Paid", "Open")]
public bool IsPaid { get; set; }

[Display(Name = "Created")] [GridDataProperty(5)] [GridDateTimeFormat("dd MMM yyyy")]
public DateTime CreatedOn { get; set; }
```

```csharp
// The page: badge colour per raw value, keyed by column key
private static readonly GridFetchOptions<Order, OrderGridModel> Options = new()
{
    CellThemes = new Dictionary<string, Func<object?, ThemeColorScheme>>
    {
        ["Status"] = value => value switch
        {
            OrderStatus.Late => ThemeColorScheme.Alert,
            OrderStatus.Shipped => ThemeColorScheme.Success,
            _ => ThemeColorScheme.Info
        }
    }
};
```

Cells are formatted on the server in the invariant culture.

## Related data

Values from related entities: load them, set them in `ConstructFrom`, and map their paths so they stay sortable and
filterable.

```csharp
// OrderGridModel
[Display(Name = "Customer")] [GridDataProperty(6)] public string? CustomerName { get; set; }
[Display(Name = "Region")] [GridDataProperty(7)] public string RegionOrNone { get; set; } = "";
[Display(Name = "Margin %")] [GridDataProperty(8)] public decimal MarginPercent { get; set; }   // computed: not sortable

public void ConstructFrom(Order order)
{
    CustomerName = order.Customer?.Name;
    RegionOrNone = order.Customer?.Region?.Name ?? "None";
    MarginPercent = order.Total == 0 ? 0 : Math.Round(order.Margin / order.Total * 100, 1);
}
```

```csharp
private static readonly GridFetchOptions<Order, OrderGridModel> Options = new()
{
    Include = q => q.Include(o => o.Customer).ThenInclude(c => c!.Region),
    PropertyPathMap = new GridPropertyPathMap<Order, OrderGridModel>()
        .Map(m => m.CustomerName, "Customer.Name")
        .Map(m => m.RegionOrNone, "Customer.Region.Name", nullDefault: "None")   // a missing value sorts/filters as "None"
};
```

For a single related entity, `[GridNavProperty]` is simpler: it includes the navigation itself (see The grid model).
Create the options once (static): the factory caches columns per path map instance.

## Narrowing rows

```csharp
// One grid: AND-ed with the user's filters; limits the count and every page
private static readonly GridFetchOptions<Order, OrderGridModel> Options = new() { Filter = o => !o.IsPaid };
```

```csharp
// Every grid of a kind (soft delete, tenant): a global filter. Not for permissions: use an access policy.
public sealed class SoftDeleteFilter : IGridGlobalFilterProvider
{
    public Expression<Func<TDataItem, bool>>? GetFilter<TDataItem>() where TDataItem : class =>
        typeof(ISoftDeletable).IsAssignableFrom(typeof(TDataItem))
            ? (Expression<Func<TDataItem, bool>>)GridFilterExpression.ForInterface(
                typeof(TDataItem), (Expression<Func<ISoftDeletable, bool>>)(x => !x.IsDeleted))
            : null;
}
// Program.cs: .AddGlobalFilter<SoftDeleteFilter>()
```

## States

```razor
<MaviGrid TKey="int" FetchData="FetchPageAsync" OnFetchError="OnFetchError">
    <NoDataContent><span>No orders yet. <a href="/orders/new">Create one</a></span></NoDataContent>
    <FetchErrorContent><span>Orders are unavailable. Try again shortly.</span></FetchErrorContent>
    <AccessDeniedContent><span>Ask your manager for access.</span></AccessDeniedContent>
</MaviGrid>

@code {
    private void OnFetchError(Exception exception) => _error = exception.Message;   // the grid also logs it
}
```

- Defaults: empty state with `NoDataAvailableTitle` and Reload, or "No rows match the filters" and Clear filters;
  error state with `FetchErrorTitle` and Try again; denied state with the policy's message or `AccessDeniedTitle`
  (headers and toolbar kept, no filters, selection or pager). Headers, filters, toolbar and page size stay in the
  empty and error states. A fetch slower than `LoadingIndicatorDelayMilliseconds` (200) shows a circular progress
  indicator on the first page and a thin progress bar after that.
- Loading placeholder instead of a prerender query: `FetchWhilePrerendering = false` plus `<PrerenderContent>`.

## Access and audit

```csharp
// Before every fetch of an Order grid (or a subtype). Reads the user; the library knows no roles.
public sealed class OrderAccessPolicy(AuthenticationStateProvider auth) : GridAccessPolicy<Order>
{
    protected override async ValueTask<GridAccessDecision<Order>> EvaluateAsync(GridAccessRequest request, CancellationToken ct)
    {
        var user = (await auth.GetAuthenticationStateAsync()).User;

        if (!user.IsInRole("Sales")) return GridAccessDecision<Order>.Deny("Only sales can see orders.");

        var region = user.FindFirst("region")?.Value;
        var decision = GridAccessDecision<Order>.Allow(o => o.Customer!.Region!.Code == region);   // only these rows

        // Hidden columns vanish from the page; their sort and filter are ignored, so values can't be guessed.
        return user.IsInRole("Manager") ? decision : decision.WithHiddenColumns("Margin", "MarginPercent");
    }
}
```

```csharp
// Audit: told what every fetch loaded. Observers run inside the fetch: exceptions fail it.
public sealed class OrderAuditObserver(IAuditQueue queue) : IGridFetchObserver
{
    public ValueTask OnRowsLoadedAsync<TDataItem, TKey>(GridRowsLoaded<TKey> loaded, CancellationToken ct)
        where TDataItem : class where TKey : IEquatable<TKey>
    {
        queue.Enqueue(typeof(TDataItem).Name, loaded.Request.AccessTag, loaded.RowKeys, loaded.PageNumber);
        return ValueTask.CompletedTask;
    }

    public ValueTask OnAccessDeniedAsync<TDataItem>(GridAccessDenied denied, CancellationToken ct) where TDataItem : class
    {
        queue.Enqueue(typeof(TDataItem).Name, denied.Request.AccessTag, denied.Message);
        return ValueTask.CompletedTask;
    }
}
```

```csharp
// Program.cs
builder.Services.AddMaviGrid(o => o.RequireExplicitAllow = true)   // deny what no policy allows
    .AddEntityFrameworkDataSource<AppDbContext>()
    .AddAccessPolicy<OrderAccessPolicy>()
    .AddFetchObserver<OrderAuditObserver>();

// A page: tell grids over the same type apart for policies and observers
private static readonly GridFetchOptions<Order, OrderGridModel> Options = new() { AccessTag = "orders-admin" };
```

- Policies run in registration order: the first deny wins, allow row filters are AND-ed, hidden columns add up.
  `NotApplicable().WithHiddenColumns(...)` hides columns without allowing rows.
- Return `NotApplicable()` for grids a policy doesn't govern (check `request.AccessTag` or `request.ModelType`).
- A rule over an interface: `GridAccessPolicy<ITenantScoped>` covers every implementing entity, filter rebound to
  each entity's own property.
- A policy that throws or returns `null` fails the fetch. Call `RefreshAsync()` when the user's access changes.
- In Blazor Server a scope is the circuit: don't cache grants for its whole life.

## Fast paging

```razor
<MaviGrid TKey="int" FetchData="FetchPageAsync" PrerenderedPageKey="orders" />

@code {
    private static readonly GridFetchOptions<Order, OrderGridModel> Options = new()
    {
        // SELECT only the shown columns; .Load what ConstructFrom / GetContextActions read that isn't a column
        Projection = new GridProjection<Order>().Load(o => o.Margin)
    };
}
```

- **Count reuse (automatic).** Page, size or sort changes send `KnownTotalRows`; the factory skips `COUNT`. It
  counts again on filter change, `RefreshAsync()`, or a page shorter than the total predicts. Turn off with
  `AddMaviGrid(o => o.ReuseTotalRows = false)`.
- **Keyset paging (automatic with EF).** Next / previous page sends a `Cursor`; the EF source seeks
  (`WHERE (sort, key) > (…)`) instead of `OFFSET`. Needs a sort on a non-null column of the entity itself (or a path
  map `nullDefault`) and a non-converted key; otherwise it skips as before.
- **Projection.** Unlisted members read as their default; types on the paths need a parameterless constructor and
  settable members; no paths through collections.
- **Prerendered page.** Key unique per grid on the page; reused only for the same initial page, size, sort and filters;
  restored row actions come back as `MaviRowContextMenuItem<TKey>`. One query and one audit entry per view.

## Your own service

When pages come from your own service (DTOs, your own authorization), skip `IGridDataFactory`:

```razor
@inject OrderService Orders

<MaviGrid TKey="Guid" FetchData="FetchPageAsync" Parameters="_parameters" />

@code {
    private async Task<MaviGridCollection<Guid>> FetchPageAsync(MaviGridQuery query, CancellationToken ct)
    {
        // Only DTO-backed columns are sortable/filterable: these are the only keys the grid sends.
        var request = new OrderPageRequest(query.PageNumber, query.PageSize, query.SortColumnKey ?? "Number", query.SortOrder,
            query.Filters.ToDictionary(f => f.ColumnKey, f => f.Value), query.KnownTotalRows, query.Cursor);

        var result = await Orders.GetPageAsync(request, ct);
        if (result.IsForbidden) return GridPageBuilder<OrderDto, OrderRow, Guid>.Denied("You can't view orders.");

        var page = result.Value;
        return GridPageBuilder<OrderDto, OrderRow, Guid>.Build(
            new GridLoadedPage<OrderDto>(page.Items, page.Page, page.PageSize, page.TotalCount)
            {
                NextPageCursor = page.NextCursor,         // optional: keyset
                PreviousPageCursor = page.PreviousCursor,
                HiddenColumns = page.HiddenColumns        // optional: column access (also ignore their sort/filter)
            },
            query);
    }
}
```

```csharp
// Inside the service, after scope and filters (rows is an IQueryable<Order>):
var total = request.KnownTotal ?? await rows.CountAsync(ct);   // recount if the page comes back short
var loaded = await new GridKeyset<Order>(
        [new GridOrderKey(request.SortBy, request.SortOrder), new GridOrderKey(nameof(Order.Id), request.SortOrder)])
    .LoadPageAsync(rows, request.Cursor, (page - 1) * request.PageSize, request.PageSize,
        // The load returns entities (the cursors read their order keys). Projecting is fine if the keys stay:
        (q, token) => q.SelectPaths(["Id", "Number", "Total", request.SortBy]).ToListAsync(token),
        ct);
var items = loaded.Items.Select(o => new OrderDto(o.Id, o.Number, o.Total)).ToList();
// loaded.FirstRowCursor (previous page), loaded.LastRowCursor (next page; send null on the last page)
```

- `OrderRow : IGridCollectionModel<OrderDto, Guid>` carries the attributes; private setters set in `ConstructFrom`
  are fine. `GridPageBuilder<…>.Columns()` lists which keys are sortable and filterable.
- `GridKeyset` keys must be non-null numbers, strings, bools, Guids, enums stored as numbers, dates or times (a `Guid`
  key is compared in the database's own order). End with a unique key. A cursor from another order is ignored.
- Policies and observers registered with `AddMaviGrid` don't run on this path: the service is the gate.

## Custom data source

For a non-EF store, implement `IGridDataSource<T>` and register it (`.AddDataSource(typeof(MySource<>))` or
`services.AddScoped<IGridDataSource<Order>, OrderSource>()`):

- `CountAsync(query, ct)`: rows matching `query.Filter` (an expression; apply it to an `IQueryable`).
- `GetPageAsync(query, ct)`: apply `IncludePaths`/`Include` (skip them when `SelectPaths` is set), `Filter`, then order by
  `query.Sort` (`OrderByDynamic(path, order, nullDefault)`) and break ties with a unique key
  (`ThenByDynamic("Id", order)`); with no sort, order by the key. Then `Skip`/`Take`, and `.SelectPaths(query.SelectPaths)`
  when set. Stateless: open and close connections per call.
- Keyset: also implement `IGridKeysetDataSource<T>.GetKeysetPageAsync` returning
  `GridKeyset<T>.LoadPageAsync(filtered, query.Cursor, query.Skip, query.Take, …)` in the same order.

## The grid model

```csharp
public sealed class OrderGridModel : IGridCollectionModel<Order, int>
{
    [GridDataProperty(1)] public int Id { get; set; }                       // same-named: copied, sortable, filterable

    [GridDataProperty(2, MaviGridColumnCellBehavior.Navigational)]          // bold, link-like (OnCellClick)
    public string Number { get; set; } = "";

    [Display(Name = "Status")] [GridDataProperty(3)] [GridAdvancedDisplay]
    public OrderStatus Status { get; set; }

    [Display(Name = "Total")] [GridDataProperty(4)] public decimal Total { get; set; }

    [Display(Name = "Total incl. VAT")] [GridDataProperty(5)]               // computed: shown, not sortable
    public decimal TotalWithVat { get; set; }

    [GridNavProperty(6)]                                                     // named like Order.Customer: included,
    public CustomerColumns? Customer { get; set; }                          // its nested columns keyed "Customer.Name"

    public int Key => Id;

    public void ConstructFrom(Order order) => TotalWithVat = Math.Round(order.Total * 1.2m, 2);   // after the copy

    public IEnumerable<IMaviRowContextMenuItem<int>> GetContextActions() => [];
}

public sealed class CustomerColumns
{
    [GridNestedProperty("Customer")] public string Name { get; set; } = "";
    [GridNestedProperty("Phone")] public string? Phone { get; set; }
}
```

- Columns: properties with `[GridDataProperty]`, ordered by sequence, then declaration. Key = property name.
- Several models can read one entity (a compact list and a full admin view).
- A filter or sort on a key that isn't a sortable column is ignored, so a request can't reach hidden data.
