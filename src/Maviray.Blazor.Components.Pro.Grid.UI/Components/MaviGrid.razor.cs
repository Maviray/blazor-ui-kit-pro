using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.EventArgs;
using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Pro.Core.Enums.Grid;
using Maviray.Blazor.Components.Pro.Core.Interfaces;
using Maviray.Blazor.Components.Pro.Core.Interfaces.Grid;
using Maviray.Blazor.Components.Pro.Core.Models.Grid;
using Maviray.Blazor.Components.Pro.Core.Models.Grid.Menu;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using System.Globalization;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Components;

/// <summary>
/// A server-paged data grid. Every page, sort or filter change asks <see cref="FetchData"/> for exactly the rows to
/// show; the grid keeps only the current page.
/// </summary>
/// <remarks>
/// Rendering is explicit: events don't re-render the whole grid unless they change what it shows (typing in a filter
/// doesn't), and rows re-render only when their data, selection or the layout changes.
/// </remarks>
public partial class MaviGrid<TKey> : IHandleEvent, IAsyncDisposable where TKey : IEquatable<TKey>
{
    // The dialog stays open on Apply, so that Apply with no column checked can say why nothing happened.
    private static readonly MaviDialogBaseParameters ColumnsDialogParameters = new()
    {
        Title = MaviGridText.Columns,
        ConfirmButtonTitle = MaviGridText.Apply,
        CloseOnUserAction = false,
        Width = "w-96"
    };

    // What each filter box shows (what the user typed or chose), and the filters the grid applies. They differ while a
    // box holds text its column can't read: the rows stay those of the filter applied last.
    private readonly Dictionary<string, string> _filterInput = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _filterText = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ElementReference> _filterRefs = new(StringComparer.Ordinal);
    private readonly HashSet<string> _hiddenColumns = new(StringComparer.Ordinal);
    private readonly HashSet<TKey> _selectedKeys = [];

    private int _pageNumber = 1;
    private int _pageSize;
    private string? _sortColumnKey;
    private SortOrder _sortOrder;

    private MaviGridCollection<TKey>? _page;
    private MaviGridQuery? _pageQuery;
    private MaviGridQuery? _appliedQuery;
    private PersistingComponentStateSubscription? _persisting;
    private IReadOnlyList<MaviGridColumn> _knownColumns = [];
    private IReadOnlyList<MaviGridColumn> _filterColumns = [];
    private Exception? _fetchError;
    private bool _busy = true;
    private bool _prerenderSkipped;
    private CancellationTokenSource? _fetchCts;
    private CancellationTokenSource? _filterCts;
    private string? _focusFilterKey;

    // The loading indicator shows once a busy period has lasted LoadingIndicatorDelayMilliseconds. A period ends when
    // the last of its fetches completes; its number changes then, so its pending timer does nothing.
    private bool _showLoading;
    private bool _loadingTimerPending;
    private int _busyPeriod;

    private IReadOnlyList<IMaviContextMenuItem> _mainMenu = [];
    private IReadOnlyList<MenuPopupItem> _mainMenuItems = [];
    private bool _mainMenuStale;

    private MaviDialog? _columnsDialog;
    private ColumnChoice[]? _columnChoices;
    private bool _displayColumnsDialog;
    private bool _columnsDialogError;

    private MaviGridLayout _layout = MaviGridLayout.Empty;
    private bool _layoutDirty = true;
    private int _layoutVersion;
    private (bool, bool, bool, bool, TableRowContextMenuDisplayStyle, int, IReadOnlyDictionary<string, int>?, string?) _appliedSettings;

    private bool _disposed;

    /// <summary>Loads one page. Pass the token on to the data factory so superseded fetches stop early.</summary>
    [Parameter, EditorRequired]
    public Func<MaviGridQuery, CancellationToken, Task<MaviGridCollection<TKey>>> FetchData { get; set; } = default!;

    [Parameter]
    public MaviGridParameters Parameters { get; set; } = new();

    /// <summary>Builds the grid's menu; called when the grid starts and on <see cref="RefreshAsync"/>.</summary>
    [Parameter]
    public Func<Task<IEnumerable<IMaviContextMenuItem>>>? ConstructMainContextMenu { get; set; }

    [Parameter]
    public EventCallback<IMaviContextMenuItem> OnMainContextMenuButtonClick { get; set; }

    [Parameter]
    public EventCallback<IMaviRowContextMenuItem<TKey>> OnRowContextMenuClick { get; set; }

    /// <summary>Raised when the user activates a cell. With a handler, each cell's content is a button.</summary>
    [Parameter]
    public EventCallback<CellClickParameters<TKey>> OnCellClick { get; set; }

    /// <summary>
    /// The address a cell links to, from the row key and the column key, or <see langword="null"/> for none. A cell
    /// with an address is a link: it navigates by itself, opens in a new tab with Ctrl or a middle click, and doesn't
    /// raise <see cref="OnCellClick"/>.
    /// </summary>
    [Parameter]
    public Func<TKey, string, string?>? CellHref { get; set; }

    /// <summary>Keys of the columns hidden when the grid starts, for example a choice the app saved. Read once.</summary>
    [Parameter]
    public IReadOnlyCollection<string>? InitialHiddenColumnKeys { get; set; }

    /// <summary>Raised with the hidden column keys after the user, or <see cref="SetColumnVisible"/>, changes them.</summary>
    [Parameter]
    public EventCallback<IReadOnlyCollection<string>> OnHiddenColumnKeysChanged { get; set; }

    /// <summary>Raised when a fetch fails (not when the grid cancels a fetch it no longer needs).</summary>
    [Parameter]
    public EventCallback<Exception> OnFetchError { get; set; }

    [Parameter]
    public RenderFragment? NoDataContent { get; set; }

    [Parameter]
    public RenderFragment? AccessDeniedContent { get; set; }

    [Parameter]
    public RenderFragment? FetchErrorContent { get; set; }

    /// <summary>Shown while prerendering when <see cref="MaviGridParameters.FetchWhilePrerendering"/> is false.</summary>
    [Parameter]
    public RenderFragment? PrerenderContent { get; set; }

    /// <summary>
    /// When set, the page fetched while prerendering is stored under this key (unique among the grids on the page)
    /// with <c>PersistentComponentState</c>, and the interactive grid starts from it instead of fetching it again: one
    /// query and one audit entry per page view, with the rows shown at once.
    /// </summary>
    /// <remarks>
    /// The page is reused only for the same initial query (page, size, sort). Its row actions come back as
    /// <see cref="MaviRowContextMenuItem{TKey}"/> with the same values. Like the prerendered HTML, the stored page
    /// reaches the browser, so it holds nothing the user couldn't already see.
    /// </remarks>
    [Parameter]
    public string? PrerenderedPageKey { get; set; }

    [Inject]
    private IServiceProvider ServiceProvider { get; set; } = default!;

    /// <summary>Keys of the selected rows, kept across pages.</summary>
    public IReadOnlyCollection<TKey> SelectedKeys => _selectedKeys;

    /// <summary>Keys of the columns the user (or the app) has hidden.</summary>
    public IReadOnlyCollection<string> HiddenColumnKeys => _hiddenColumns;

    internal bool HandlesCellClicks => OnCellClick.HasDelegate;

    /// <summary>The layout rows render with; <see cref="LayoutVersion"/> changes whenever it is rebuilt.</summary>
    internal MaviGridLayout CurrentLayout => Layout;

    internal int LayoutVersion => _layoutVersion;

    private string MainMenuId => $"{Id}-menu";

    private bool HasTitle => !string.IsNullOrWhiteSpace(Title);

    // Something follows the title in the toolbar: the selection count, or Clear filters.
    private bool ToolbarHasStatus => _selectedKeys.Count > 0 || _filterInput.Count > 0;

    private string TableName => HasTitle ? Title! : MaviGridText.DefaultTableName;

    private MaviGridLayout Layout
    {
        get
        {
            if (_layoutDirty)
            {
                _layout = MaviGridLayout.Create(_knownColumns, _hiddenColumns, Parameters, _page?.AccessDenied == true);
                _layoutDirty = false;
                _layoutVersion++;
            }

            return _layout;
        }
    }

    // The rows match the filters that were applied, as opposed to rows of an unfiltered grid.
    private bool PageIsFiltered => _pageQuery?.Filters.Count > 0;

    // An empty page follows what the filter boxes show: text in any box, even text its column can't read and so never
    // applied, means "No rows match the filters" with Clear filters rather than "no data" with Reload.
    private bool FiltersInUse => PageIsFiltered || _filterInput.Count > 0;

    private int SelectedOnPage => _page?.Rows.Count(r => _selectedKeys.Contains(r.Key)) ?? 0;

    // A property, not an expression: the select-all checkbox binds to it, and an input names its field from the binding.
    private bool AllOnPageSelected => _page is { Rows.Count: > 0 } && SelectedOnPage == _page.Rows.Count;

    /// <summary>Fetches the current page again, counting the rows afresh, and rebuilds the grid menu.</summary>
    public Task RefreshAsync() => FetchAsync(rebuildMainMenu: true, recount: true);

    public void ClearSelection()
    {
        _selectedKeys.Clear();
        StateHasChanged();
    }

    /// <summary>
    /// Shows or hides a column. Hiding a column clears its filter and, when the rows were sorted by it, returns to the
    /// default order; either fetches page 1 again.
    /// </summary>
    public void SetColumnVisible(string columnKey, bool visible)
    {
        var hidden = new HashSet<string>(_hiddenColumns, StringComparer.Ordinal);

        if (visible ? hidden.Remove(columnKey) : hidden.Add(columnKey))
        {
            _ = ObserveAsync(ChangeHiddenColumnsAsync(hidden));
        }
    }

    // Events re-render only when a handler asks for it (StateHasChanged), so typing in a filter or hovering costs nothing.
    Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object? arg) => callback.InvokeAsync(arg);

    protected override void OnInitialized()
    {
        base.OnInitialized();

        Parameters ??= new MaviGridParameters();
        _sortColumnKey = Parameters.SortColumnKey;
        _sortOrder = Parameters.SortOrder;
        _pageSize = Parameters.PageSize;

        if (InitialHiddenColumnKeys is not null)
        {
            _hiddenColumns.UnionWith(InitialHiddenColumnKeys);
        }

        ApplySettings();
    }

    protected override void OnParametersSet()
    {
        Parameters ??= new MaviGridParameters();
        ApplySettings();
    }

    protected override async Task OnInitializedAsync()
    {
        if (TryRestorePrerenderedPage())
        {
            await RebuildMainMenuIfStaleAsync();
            return;
        }

        if (!Parameters.FetchWhilePrerendering && !RendererInfo.IsInteractive)
        {
            _prerenderSkipped = true;
            _busy = false;
            return;
        }

        await FetchAsync(rebuildMainMenu: true);
    }

    /// <summary>
    /// While prerendering, arranges for the fetched page to be stored; once interactive, starts from the stored page
    /// when it answers the initial query. Returns whether it did.
    /// </summary>
    private bool TryRestorePrerenderedPage()
    {
        if (PrerenderedPageKey is not { } key || ServiceProvider.GetService(typeof(PersistentComponentState)) is not PersistentComponentState state)
        {
            return false;
        }

        if (!RendererInfo.IsInteractive)
        {
            _persisting = state.RegisterOnPersisting(() =>
            {
                // A failed fetch leaves no page: the interactive grid fetches again.
                if (_page is not null && _appliedQuery is not null)
                {
                    state.PersistAsJson(key, MaviGridPersistedPage<TKey>.From(_page, _appliedQuery));
                }

                return Task.CompletedTask;
            });

            return false;
        }

        if (!state.TryTakeFromJson<MaviGridPersistedPage<TKey>>(key, out var persisted) || persisted is null || !persisted.Answers(BuildQuery(recount: false)))
        {
            return false;
        }

        ApplyPage(persisted.ToCollection(), persisted.Query);
        _busy = false;
        _mainMenuStale = true;
        return true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The dialog is mounted by the render that just finished; show it now that its reference is set.
        if (_displayColumnsDialog && _columnsDialog is not null)
        {
            _displayColumnsDialog = false;
            await _columnsDialog.Display();
        }

        // A filter's clear button is gone once its filter is; focus goes back to the box instead of the page.
        if (_focusFilterKey is { } key)
        {
            _focusFilterKey = null;

            if (_filterRefs.TryGetValue(key, out var box))
            {
                try
                {
                    await box.FocusAsync();
                }
                catch (JSException ex)
                {
                    Logger?.LogDebug(ex, "The filter box could not take focus.");
                }
            }
        }
    }

    private void ApplySettings()
    {
        // StretchColumns compares by reference: a new dictionary rebuilds the layout, one changed in place doesn't.
        var settings = (Parameters.Condensed, Parameters.Striped, Parameters.DisplaySelectColumn, Parameters.EnableFilters,
            Parameters.TableRowContextMenuDisplayStyle, Parameters.MaxCellCharsToDisplay, Parameters.StretchColumns, Parameters.MaxHeight);

        if (settings != _appliedSettings)
        {
            // Checked here, not while rendering, and before the settings count as applied.
            if (Parameters.StretchColumns?.FirstOrDefault(c => c.Value < 1) is { Key: not null } invalid)
            {
                throw new ArgumentOutOfRangeException(nameof(MaviGridParameters.StretchColumns), invalid.Value,
                    $"Column '{invalid.Key}' has stretch weight {invalid.Value}; a weight must be at least 1.");
            }

            _appliedSettings = settings;
            _layoutDirty = true;
        }
    }

    /// <param name="rebuildMainMenu">Rebuild the grid menu once a fetch completes.</param>
    /// <param name="recount">Send no known total, so the fetch code counts the rows again.</param>
    private async Task FetchAsync(bool rebuildMainMenu = false, bool recount = false)
    {
        // A filter pause can end just before disposal; a grid no one sees mustn't query (or be audited).
        if (_disposed)
        {
            return;
        }

        // Kept until a fetch completes, so a newer fetch that supersedes a refresh still rebuilds the menu.
        _mainMenuStale |= rebuildMainMenu;

        var cts = new CancellationTokenSource();
        var superseded = _fetchCts;
        _fetchCts = cts;
        superseded?.Cancel();

        var query = BuildQuery(recount);
        _busy = true;
        ScheduleLoadingIndicator();

        if (HasRendered)
        {
            StateHasChanged();
        }

        try
        {
            var page = await FetchData(query, cts.Token);

            if (cts.IsCancellationRequested)
            {
                return;
            }

            ApplyPage(page, query);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // The grid cancelled this fetch: a newer one started (and finishes the work) or the grid was disposed.
            return;
        }
        catch (Exception ex) when (!cts.IsCancellationRequested)
        {
            Logger?.LogError(ex, "Grid fetch failed.");
            _page = null;
            _pageQuery = null;
            _appliedQuery = null;
            _fetchError = ex;
            _layoutDirty = true;

            if (OnFetchError.HasDelegate)
            {
                await OnFetchError.InvokeAsync(ex);
            }
        }
        catch (Exception ex)
        {
            Logger?.LogDebug(ex, "A superseded grid fetch failed; its result is discarded.");
        }
        finally
        {
            if (ReferenceEquals(_fetchCts, cts))
            {
                _fetchCts = null;
                EndBusyPeriod();

                if (!_disposed)
                {
                    StateHasChanged();
                }
            }

            cts.Dispose();
        }

        await RebuildMainMenuIfStaleAsync();
    }

    private void ScheduleLoadingIndicator()
    {
        if (_showLoading || _loadingTimerPending)
        {
            return;
        }

        var delay = Parameters.LoadingIndicatorDelayMilliseconds;

        if (delay <= 0)
        {
            _showLoading = true;
            return;
        }

        // While prerendering the page is sent once the fetch completes, so there is no indicator to show.
        if (!RendererInfo.IsInteractive)
        {
            return;
        }

        _loadingTimerPending = true;
        _ = ShowLoadingAfterDelayAsync(_busyPeriod, delay);
    }

    private async Task ShowLoadingAfterDelayAsync(int busyPeriod, int delay)
    {
        try
        {
            await Task.Delay(delay);
            await InvokeAsync(() =>
            {
                // A busy period that ended has a new number, and the next one schedules its own timer.
                if (busyPeriod != _busyPeriod || _disposed)
                {
                    return;
                }

                _loadingTimerPending = false;
                _showLoading = true;
                StateHasChanged();
            });
        }
        catch (Exception ex)
        {
            await DispatchExceptionAsync(ex);
        }
    }

    private void EndBusyPeriod()
    {
        _busy = false;
        _showLoading = false;
        _loadingTimerPending = false;
        _busyPeriod++;
    }

    // The menu is the app's own callback: its failures are the app's, not a fetch error.
    private async Task RebuildMainMenuIfStaleAsync()
    {
        if (_mainMenuStale && ConstructMainContextMenu is not null && !_disposed)
        {
            _mainMenuStale = false;
            _mainMenu = [.. await ConstructMainContextMenu()];
            _mainMenuItems = [.. _mainMenu.Select(item => new MenuPopupItem(item.Title ?? item.Key ?? string.Empty) { Disabled = item.Disabled == true })];
            StateHasChanged();
        }
    }

    private void ApplyPage(MaviGridCollection<TKey> page, MaviGridQuery query)
    {
        if (!ReferenceEquals(_knownColumns, page.Columns) || _page?.AccessDenied != page.AccessDenied)
        {
            _layoutDirty = true;
        }

        _page = page;
        _appliedQuery = query;
        _pageQuery = page.AccessDenied ? null : query;
        _knownColumns = page.Columns;

        // A denied page's columns aren't filterable; keep resolving typed filters against the last allowed columns.
        if (!page.AccessDenied || _filterColumns.Count == 0)
        {
            _filterColumns = page.Columns;
        }
        _fetchError = null;

        // Adopt what the server applied (a clamped page number, a page size capped by MaxPageSize).
        if (!page.AccessDenied)
        {
            _pageNumber = page.PageNumber;

            if (page.PageSize > 0)
            {
                _pageSize = page.PageSize;
            }
        }
    }

    private MaviGridQuery BuildQuery(bool recount)
    {
        var filters = ResolveFilters();

        // The count depends only on the filters: a page, page size or sort change keeps it.
        var sameRows = !recount && _pageQuery is not null && _page is not null && filters.SequenceEqual(_pageQuery.Filters);

        // A cursor is a position in one order of one row set; page 1 is as fast to skip to as to seek.
        var sameOrder = sameRows && _pageQuery!.PageSize == _pageSize && _pageQuery.SortColumnKey == _sortColumnKey && _pageQuery.SortOrder == _sortOrder;

        MaviGridCursor? cursor = null;

        if (sameOrder && _pageNumber > 1)
        {
            if (_pageNumber == _page!.PageNumber + 1 && _page.NextPageCursor is { } next)
            {
                cursor = new MaviGridCursor(next, MaviGridCursorDirection.Next);
            }
            else if (_pageNumber == _page.PageNumber - 1 && _page.PreviousPageCursor is { } previous)
            {
                cursor = new MaviGridCursor(previous, MaviGridCursorDirection.Previous);
            }
        }

        return new MaviGridQuery
        {
            PageNumber = _pageNumber,
            PageSize = _pageSize,
            SortColumnKey = _sortColumnKey,
            SortOrder = _sortOrder,
            Filters = filters,
            KnownTotalRows = sameRows ? _page!.TotalRows : null,
            Cursor = cursor
        };
    }

    private MaviGridColumnFilter[] ResolveFilters()
    {
        if (_filterText.Count == 0)
        {
            return [];
        }

        var filters = new List<MaviGridColumnFilter>(_filterText.Count);

        foreach (var column in _filterColumns)
        {
            if (column.Filterable && _filterText.TryGetValue(column.Key, out var text) && TryResolveFilter(column, text) is { } filter)
            {
                filters.Add(filter);
            }
        }

        return [.. filters];
    }

    /// <summary>
    /// Reads a filter for the column's type: strings match by substring, numbers, dates and ids by equality (the
    /// factory reads a date with no time of day as that whole day). Booleans and enums come from a select, as
    /// <see cref="bool.TrueString"/>, <see cref="bool.FalseString"/> or an option's name. Returns
    /// <see langword="null"/> for text the column can't read.
    /// </summary>
    private static MaviGridColumnFilter? TryResolveFilter(MaviGridColumn column, string text)
    {
        var value = text.Trim();
        var invariant = CultureInfo.InvariantCulture;

        MaviGridColumnFilter Equal(string v) => new(column.Key, MaviGridFilterCriteria.Equals, v);

        return column.PropertyType switch
        {
            MaviGridPropertyType.String => new MaviGridColumnFilter(column.Key, MaviGridFilterCriteria.Contains, value),
            MaviGridPropertyType.Char => value.Length == 1 ? Equal(value) : null,
            MaviGridPropertyType.Int => long.TryParse(value, NumberStyles.Integer, invariant, out _) ? Equal(value) : null,
            MaviGridPropertyType.Decimal => decimal.TryParse(value, NumberStyles.Number, invariant, out _) ? Equal(value) : null,
            MaviGridPropertyType.DateTime => DateTime.TryParse(value, invariant, DateTimeStyles.None, out _) ? Equal(value) : null,
            MaviGridPropertyType.TimeSpan => TimeSpan.TryParse(value, invariant, out _) ? Equal(value) : null,
            MaviGridPropertyType.Guid => Guid.TryParse(value, out _) ? Equal(value) : null,
            MaviGridPropertyType.Bool => bool.TryParse(value, out var flag)
                ? new MaviGridColumnFilter(column.Key, flag ? MaviGridFilterCriteria.IsTrue : MaviGridFilterCriteria.IsFalse, flag ? bool.TrueString : bool.FalseString)
                : null,
            MaviGridPropertyType.Enum => column.EnumOptions.Any(o => string.Equals(o.Name, value, StringComparison.Ordinal)) ? Equal(value) : null,
            _ => Equal(value)
        };
    }

    private static bool IsChoiceFilter(MaviGridColumn column) => column.PropertyType is MaviGridPropertyType.Bool or MaviGridPropertyType.Enum;

    private async Task SortAsync(MaviGridColumn column)
    {
        if (!column.Sortable)
        {
            return;
        }

        // Ascending, descending, then the data source's own order.
        if (string.Equals(_sortColumnKey, column.Key, StringComparison.Ordinal))
        {
            if (_sortOrder == SortOrder.Ascending)
            {
                _sortOrder = SortOrder.Descending;
            }
            else
            {
                _sortColumnKey = null;
                _sortOrder = SortOrder.Ascending;
            }
        }
        else
        {
            _sortColumnKey = column.Key;
            _sortOrder = SortOrder.Ascending;
        }

        _pageNumber = 1;
        await FetchAsync();
    }

    /// <summary>The sort a header shows: the one the page was sorted by, or the one asked for when there is no page.</summary>
    private (string? Key, SortOrder Order) ShownSort() =>
        _page is null ? (_sortColumnKey, _sortOrder) : (_page.SortColumnKey, _page.SortOrder);

    private Task GoToPageAsync(int pageNumber)
    {
        var lastPage = Math.Max(_page?.TotalPages ?? 1, 1);
        var target = Math.Clamp(pageNumber, 1, lastPage);

        if (target == _pageNumber && _page is not null && _page.PageNumber == target)
        {
            // Nothing to load, but re-render so a clamped value replaces what was typed.
            StateHasChanged();
            return Task.CompletedTask;
        }

        _pageNumber = target;
        return FetchAsync();
    }

    private Task OnGoToPageAsync(ChangeEventArgs e) =>
        int.TryParse(e.Value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var page) ? GoToPageAsync(page) : Task.CompletedTask;

    private Task OnPageSizeChangedAsync(ChangeEventArgs e)
    {
        if (!int.TryParse(e.Value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size) || size == _pageSize)
        {
            return Task.CompletedTask;
        }

        _pageSize = size;
        _pageNumber = 1;
        return FetchAsync();
    }

    /// <summary>The offered page sizes, plus the current one if the server applied a size that isn't offered.</summary>
    private IEnumerable<int> PageSizeChoices() =>
        Parameters.PageSizeOptions.Contains(_pageSize) ? Parameters.PageSizeOptions : Parameters.PageSizeOptions.Append(_pageSize).Order();

    private string FilterInput(string columnKey) => _filterInput.GetValueOrDefault(columnKey, string.Empty);

    /// <summary>Whether the column's filter box holds text the column can't read.</summary>
    private bool FilterIsInvalid(MaviGridColumn column) =>
        _filterInput.TryGetValue(column.Key, out var text) && TryResolveFilter(column, text) is null;

    private string FilterHintId(MaviGridColumn column) => $"{Id}-filter-{column.Key}-hint";

    // What a keystroke can change on screen: the box's clear button, its error state and the toolbar's "Clear filters".
    private (bool, bool, bool) FilterView(MaviGridColumn column) =>
        (_filterInput.ContainsKey(column.Key), FilterIsInvalid(column), _filterInput.Count > 0);

    /// <summary>
    /// A keystroke in a filter box. Text the column can read becomes its filter after the pause; text it can't read
    /// is only shown, marked as invalid, and the filter applied last stays.
    /// </summary>
    private void OnFilterInput(MaviGridColumn column, string? text)
    {
        var before = FilterView(column);
        var apply = SetFilter(column, text);

        if (apply)
        {
            _filterCts?.Cancel();
            _filterCts?.Dispose();
            _filterCts = new CancellationTokenSource();
            _ = ApplyFiltersAfterPauseAsync(_filterCts.Token);
        }

        if (FilterView(column) != before)
        {
            StateHasChanged();
        }
    }

    /// <summary>A choice in a bool or enum filter, applied at once. "All" clears the filter.</summary>
    private Task OnFilterSelectedAsync(MaviGridColumn column, string? value)
    {
        if (!SetFilter(column, value))
        {
            StateHasChanged();
            return Task.CompletedTask;
        }

        return ApplyFiltersNowAsync();
    }

    private Task ClearFilterAsync(MaviGridColumn column)
    {
        _focusFilterKey = column.Key;
        return OnFilterSelectedAsync(column, null);
    }

    /// <summary>Stores what the box shows, and the filter when the column can read it. Returns whether the applied filters changed.</summary>
    private bool SetFilter(MaviGridColumn column, string? text)
    {
        var key = column.Key;

        if (string.IsNullOrWhiteSpace(text))
        {
            _filterInput.Remove(key);
            return _filterText.Remove(key);
        }

        _filterInput[key] = text;

        if (TryResolveFilter(column, text) is null || (_filterText.TryGetValue(key, out var applied) && applied == text))
        {
            return false;
        }

        _filterText[key] = text;
        return true;
    }

    private async Task ApplyFiltersAfterPauseAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (Parameters.FilterDebounceMilliseconds > 0)
            {
                await Task.Delay(Parameters.FilterDebounceMilliseconds, cancellationToken);
            }

            await InvokeAsync(() =>
            {
                _pageNumber = 1;
                return FetchAsync();
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A newer keystroke restarted the pause, or a choice applied the filters at once.
        }
        catch (Exception ex)
        {
            await DispatchExceptionAsync(ex);
        }
    }

    private Task ApplyFiltersNowAsync()
    {
        // The fetch includes every filter a pending pause would have applied.
        _filterCts?.Cancel();
        _pageNumber = 1;
        return FetchAsync();
    }

    private Task ClearFiltersAndReloadAsync()
    {
        _filterCts?.Cancel();
        _filterInput.Clear();
        _filterText.Clear();
        _pageNumber = 1;
        return FetchAsync(recount: true);
    }

    private async Task OnMainMenuItemAsync(int index)
    {
        if (index < _mainMenu.Count && OnMainContextMenuButtonClick.HasDelegate)
        {
            await OnMainContextMenuButtonClick.InvokeAsync(_mainMenu[index]);
        }
    }

    internal string RowMenuId(int rowIndex) => $"{Id}-row-menu-{rowIndex}";

    internal string DisplayText(string text) =>
        Parameters.MaxCellCharsToDisplay > 0 ? text.TrimToLengthWithDots(Parameters.MaxCellCharsToDisplay) : text;

    internal string? CellLink(MaviGridRow<TKey> row, MaviGridColumn column) => CellHref?.Invoke(row.Key, column.Key);

    internal async Task OnRowActionAsync(IMaviRowContextMenuItem<TKey> action)
    {
        if (OnRowContextMenuClick.HasDelegate)
        {
            await OnRowContextMenuClick.InvokeAsync(action);
        }
    }

    internal Task OnCellClickAsync(MaviGridRow<TKey> row, MaviGridColumn column) =>
        OnCellClick.InvokeAsync(new CellClickParameters<TKey>(row.Key, column.Key, column.CellBehavior));

    internal void SetSelected(TKey key, bool selected)
    {
        if (selected ? _selectedKeys.Add(key) : _selectedKeys.Remove(key))
        {
            StateHasChanged();
        }
    }

    /// <summary>Selects or deselects every row of the page; rows on other pages stay as they are.</summary>
    private void SetPageSelected(bool selected)
    {
        if (_page is null)
        {
            return;
        }

        foreach (var row in _page.Rows)
        {
            if (selected)
            {
                _selectedKeys.Add(row.Key);
            }
            else
            {
                _selectedKeys.Remove(row.Key);
            }
        }

        StateHasChanged();
    }

    /// <summary>The visually hidden result announced after each fetch; errors and denials are alerts of their own.</summary>
    private string StatusText()
    {
        if (_busy || _page is null || _page.AccessDenied)
        {
            return string.Empty;
        }

        if (_page.Rows.Count == 0)
        {
            return FiltersInUse ? MaviGridText.NoMatches : Parameters.NoDataAvailableTitle ?? string.Empty;
        }

        var text = MaviGridText.RowsStatus(_page.FirstRowNumber, _page.LastRowNumber, _page.TotalRows);

        if (_page.SortColumnKey is { } key && _knownColumns.FirstOrDefault(c => c.Key == key) is { } column)
        {
            text += MaviGridText.SortedBy(column.Title, _page.SortOrder == SortOrder.Ascending);
        }

        return text;
    }

    /// <summary>
    /// Hides exactly the given columns. A newly hidden column loses its filter, and the sort if the rows were sorted by
    /// it; then the grid fetches page 1 again.
    /// </summary>
    private async Task ChangeHiddenColumnsAsync(IEnumerable<string> hiddenKeys)
    {
        var hidden = new HashSet<string>(hiddenKeys, StringComparer.Ordinal);

        if (hidden.SetEquals(_hiddenColumns))
        {
            StateHasChanged();
            return;
        }

        var refetch = false;

        foreach (var key in hidden.Except(_hiddenColumns))
        {
            _filterInput.Remove(key);
            refetch |= _filterText.Remove(key);

            if (string.Equals(_sortColumnKey, key, StringComparison.Ordinal))
            {
                _sortColumnKey = null;
                _sortOrder = SortOrder.Ascending;
                refetch = true;
            }
        }

        _hiddenColumns.Clear();
        _hiddenColumns.UnionWith(hidden);
        _layoutDirty = true;

        Task fetch;

        if (refetch)
        {
            _filterCts?.Cancel();
            _pageNumber = 1;
            fetch = FetchAsync();
        }
        else
        {
            StateHasChanged();
            fetch = Task.CompletedTask;
        }

        if (OnHiddenColumnKeysChanged.HasDelegate)
        {
            await OnHiddenColumnKeysChanged.InvokeAsync(_hiddenColumns.ToArray());
        }

        await fetch;
    }

    private async Task ObserveAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception ex)
        {
            await DispatchExceptionAsync(ex);
        }
    }

    private void OpenColumnsDialog()
    {
        _columnChoices = _knownColumns
            .OrderBy(c => c.Sequence).ThenBy(c => c.Index)
            .Select(c => new ColumnChoice(c.Key, c.Title) { Visible = !_hiddenColumns.Contains(c.Key) })
            .ToArray();
        _columnsDialogError = false;
        _displayColumnsDialog = true;
        StateHasChanged();
    }

    private void OnColumnChoiceChanged(ColumnChoice choice, bool visible)
    {
        choice.Visible = visible;

        if (visible && _columnsDialogError)
        {
            _columnsDialogError = false;
            StateHasChanged();
        }
    }

    private void ShowAllColumnChoices()
    {
        if (_columnChoices is null)
        {
            return;
        }

        foreach (var choice in _columnChoices)
        {
            choice.Visible = true;
        }

        _columnsDialogError = false;
        StateHasChanged();
    }

    private async Task OnColumnsDialogButtonAsync(DialogButtonClickEventArgs args)
    {
        if (args.ButtonClicked == DialogButtonClick.Confirm && _columnChoices is { } choices)
        {
            if (!choices.Any(c => c.Visible))
            {
                _columnsDialogError = true;
                StateHasChanged();
                return;
            }

            await CloseColumnsDialogAsync();
            await ChangeHiddenColumnsAsync(choices.Where(c => !c.Visible).Select(c => c.Key));
            return;
        }

        await CloseColumnsDialogAsync();
    }

    private async Task CloseColumnsDialogAsync()
    {
        if (_columnsDialog is not null)
        {
            await _columnsDialog.Hide();
        }

        _columnChoices = null;
        _columnsDialog = null;
        _columnsDialogError = false;
        StateHasChanged();
    }

    public ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return ValueTask.CompletedTask;
        }

        _disposed = true;
        _persisting?.Dispose();
        _fetchCts?.Cancel();
        _filterCts?.Cancel();
        _filterCts?.Dispose();

        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <summary>One checkbox in the columns dialog.</summary>
    private sealed class ColumnChoice(string key, string title)
    {
        public string Key { get; } = key;

        public string Title { get; } = title;

        public bool Visible { get; set; }
    }
}
