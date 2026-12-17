using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Pro.Core.Enums.Grid;
using Maviray.Blazor.Components.Pro.Core.Models.Grid;
using System.Globalization;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Components;

/// <summary>
/// The visible columns and every CSS string the grid renders, computed once per change of columns, column
/// visibility or appearance settings. Rows compare the layout by reference to skip re-rendering.
/// </summary>
internal sealed class MaviGridLayout
{
    // A row's cells are drawn in one of three states: even, odd (striped) and selected.
    private const int EVEN = 0;
    private const int ODD = 1;
    private const int SELECTED = 2;

    private readonly string[][] _cellCss;
    private readonly string[] _selectCss;
    private readonly string[] _actionsCss;
    private readonly string[] _headerCss;

    private MaviGridLayout(IReadOnlyList<MaviGridColumn> columns, MaviGridParameters parameters, bool accessDenied)
    {
        Columns = columns;
        ShowSelect = parameters.DisplaySelectColumn && !accessDenied;
        ShowFilters = parameters.EnableFilters && !accessDenied;
        RowActionsAsIcons = parameters.TableRowContextMenuDisplayStyle == TableRowContextMenuDisplayStyle.Icons;
        MaxCellChars = parameters.MaxCellCharsToDisplay;
        // With a MaxHeight the region scrolls the rows, and the header row sticks to its top.
        var stickyHeader = !string.IsNullOrWhiteSpace(parameters.MaxHeight);

        var spacing = parameters.Condensed ? "px-2 py-1.5" : "px-4 py-3";
        var textSize = parameters.Condensed ? Tailwind.Theme.Typography.BODY_SMALL : Tailwind.Theme.Typography.BODY_MEDIUM;

        string Background(int state) => state switch
        {
            SELECTED => "bg-(--theme-primary-tonal) group-hover:bg-(--theme-primary-tonal)",
            ODD when parameters.Striped => "bg-(--theme-default-one) group-hover:bg-(--theme-default-two)",
            _ => "bg-white group-hover:bg-(--theme-default-two)"
        };

        string Cell(int state, string extra) =>
            $"{Background(state)} {spacing} text-(--theme-default-nine) border-b {BorderColorCss} truncate flex items-center {extra}";

        int[] states = [EVEN, ODD, SELECTED];
        _cellCss = states.Select(state => columns.Select(c => Cell(state, CellExtra(c))).ToArray()).ToArray();
        _selectCss = states.Select(state => Cell(state, "justify-center")).ToArray();
        // Not truncated: a cell that hides its overflow would cut off an open row menu that the script can't place.
        _actionsCss = states.Select(state => Cell(state, "justify-end").Replace(" truncate ", " ", StringComparison.Ordinal)).ToArray();

        // The band is opaque, so a sticky header still covers the rows scrolling under it.
        var header = $"{BandCss} {spacing} flex items-center border-b {BorderColorCss}" + (stickyHeader ? " sticky top-0 z-10" : string.Empty);
        _headerCss = columns.Select(c => $"{header} truncate {(IsNumeric(c) ? "justify-end" : "justify-start")}").ToArray();
        SelectHeaderCss = $"{header} justify-center";
        ActionsHeaderCss = $"{header} justify-end";

        GridStyle = $"grid-template-columns: {Tracks(columns, parameters.StretchColumns, ShowSelect)}";
        RegionCss = stickyHeader ? "overflow-auto" : "overflow-x-auto";
        RegionStyle = stickyHeader ? $"max-height:{parameters.MaxHeight}" : null;
        FooterCss = $"{BandCss} {spacing} flex flex-wrap items-center justify-between gap-4 w-full";
        PagerTextCss = $"{textSize} {BandTextCss}";
        PagerInputCss = $"{textSize} text-(--theme-default-nine) bg-(--theme-default-one) border border-(--theme-default-three) rounded-md px-2 py-1 focus:ring-0 w-[70px]";
    }

    public static MaviGridLayout Empty { get; } = new([], new MaviGridParameters(), accessDenied: false);

    public IReadOnlyList<MaviGridColumn> Columns { get; }

    public bool ShowSelect { get; }

    public bool ShowFilters { get; }

    public bool RowActionsAsIcons { get; }

    public int MaxCellChars { get; }

    public string GridStyle { get; }

    public string RegionCss { get; }

    public string? RegionStyle { get; }

    /// <summary>Centred over the row checkboxes. Its own string: a second justify class on a header cell loses to the
    /// one later in the stylesheet.</summary>
    public string SelectHeaderCss { get; }

    public string ActionsHeaderCss { get; }

    public string FooterCss { get; }

    public string PagerTextCss { get; }

    public string PagerInputCss { get; }

    // The theme's table roles, shared with the library's tables so one theme override restyles them all: the band
    // behind the header, the filter row and the pager, the text on it, and the color of the outline and of every line.
    private const string BandCss = "bg-(--theme-table-header)";

    private const string BandTextCss = "text-(--theme-on-table-header)";

    public const string BorderColorCss = "border-(--theme-table-border)";

    // The toolbar above the header: a slightly darker shade of the band, mixed from its token so that overriding the
    // band restyles the toolbar too. The library's tables have no toolbar, so the theme has no token for it.
    private const string ToolbarBandCss = "bg-[color-mix(in_srgb,var(--theme-table-header)_97%,black)]";

    public const string HeaderButtonCss = "flex items-center gap-1 select-none transition-colors cursor-pointer bg-transparent text-left";

    public const string FilterCellCss = $"px-4 py-2 {BandCss} border-b {BorderColorCss}";

    public const string StateCss = "w-full min-h-40 flex flex-wrap items-center justify-center gap-4 p-4";

    public const string ToolbarCss = $"flex flex-wrap items-center justify-between gap-2 px-4 py-2 border-b {BorderColorCss} {ToolbarBandCss}";

    // With a title the toolbar is a size container, so the title's parts follow its width: from 56rem (@4xl) up everything
    // stays on one row, and below it the title gives way to the selection and Clear filters. A container's width doesn't
    // come from its content, so a titled toolbar never widens a grid that doesn't fill its width.
    public const string ToolbarWithTitleCss = $"{ToolbarCss} @container";

    // Before the first page brings the columns, a titled grid shows its title alone. It sits above the loading overlay
    // (z-40), so the title isn't dimmed with the rest.
    public const string ToolbarBeforeColumnsCss = $"{ToolbarCss} relative z-50";

    // The toolbar's left side: the title, then the selection count and the Clear buttons.
    public const string ToolbarStartCss = "flex flex-wrap items-center gap-2 min-h-8";

    // With a title alone the left side starts from no width and takes the room Columns and the grid menu leave, so a long
    // title is cut short there. Otherwise the wrapping toolbar would give it the title's full width and push the buttons
    // onto another row.
    public const string ToolbarStartWithTitleCss = $"{ToolbarStartCss} flex-1 min-w-0";

    // With a title and the selection or Clear filters: from 56rem up one row, where only the title shrinks. Below that the
    // title is hidden, and the rest wraps at least as wide as its widest button, so no button runs under Columns. Never a
    // class with a variant of itself ("flex-wrap" with "@4xl:flex-nowrap"): the two resolve by stylesheet order, and the
    // kit's stylesheet, which apps load after the grid's, also has "flex-wrap".
    public const string ToolbarStartWithTitleAndStatusCss = "flex items-center gap-2 min-h-8 flex-1 @max-4xl:flex-wrap @4xl:min-w-0";

    // The selection count and the Clear buttons. On a wide toolbar they keep their width, so the title shrinks first.
    public const string ToolbarStatusCss = "flex flex-wrap items-center gap-2 @4xl:shrink-0";

    // Columns and the grid menu, level with the first row when the left side wraps.
    public const string ToolbarEndCss = "flex items-center gap-1 ml-auto self-start";

    // The menu buttons look like a small text MaviButtonIcon in the default role, as in Material's own tables, and darken
    // on hover: they sit on the band and on rows that turn default-two on hover, where the lighter tonal hover doesn't show.
    public const string MenuTriggerCss = "inline-flex w-8 h-8 items-center justify-center rounded-full border border-transparent bg-transparent text-(--theme-default-text) hover:bg-(--theme-default-three) active:bg-(--theme-default-four) transition-all duration-200 ease-in-out select-none cursor-pointer";

    // A button centres its text by default; a cell's content keeps the cell's alignment.
    private const string CellButtonBaseCss = "min-w-0 w-full truncate cursor-pointer bg-transparent text-inherit [text-align:inherit]";

    public const string CellLinkCss = "min-w-0 w-full truncate text-inherit underline-offset-2 hover:underline";

    public const string FilterClearCss = "absolute inset-y-0 right-1 my-auto h-6 w-6 inline-flex items-center justify-center rounded-full text-(--theme-default-eight) hover:bg-(--theme-default-two) cursor-pointer";

    public const string FilterHintCss = "mt-1 text-xs text-(--theme-alert-text)";

    // A column's title: small, uppercase and letter-spaced, as in the library's tables.
    public const string HeaderTextCss = $"text-xs font-semibold uppercase tracking-wider leading-5 font-ui {BandTextCss}";

    public static readonly string HeaderButtonHoverCss = "hover:text-(--theme-default-ten)";

    public static readonly string StateTextCss = $"{Tailwind.Theme.Typography.BODY_LARGE} text-(--theme-default-seven)";

    public static readonly string SummaryTextCss = $"{Tailwind.Theme.Typography.BODY_MEDIUM} text-(--theme-default-nine)";

    // The grid's Title at the left of the toolbar, in the library's small title style. A long title is cut short with an
    // ellipsis rather than pushing Columns and the grid menu off the row.
    public static readonly string ToolbarTitleCss = $"{Tailwind.Theme.Typography.TITLE_SMALL} text-(--theme-default-ten) truncate min-w-0";

    // The title is nice to have: followed by the selection or Clear filters, it is hidden on a toolbar under 56rem.
    public static readonly string ToolbarTitleGivingWayCss = $"{ToolbarTitleCss} @max-4xl:hidden";

    // A short vertical line between the title and what follows it, hidden with the title on a narrow toolbar.
    public const string ToolbarDividerCss = "h-5 w-px shrink-0 mx-1 bg-(--theme-table-border) @max-4xl:hidden";

    private static readonly string FilterControlCss =
        $"{Tailwind.Theme.Typography.BODY_SMALL} text-(--theme-default-nine) bg-white border px-2 py-1 w-full focus:ring-0 placeholder:text-(--theme-default-five)";

    public string CellCss(int rowIndex, int visibleColumn, bool selected) => _cellCss[State(rowIndex, selected)][visibleColumn];

    public string SelectCss(int rowIndex, bool selected) => _selectCss[State(rowIndex, selected)];

    public string ActionsCss(int rowIndex, bool selected) => _actionsCss[State(rowIndex, selected)];

    public string HeaderCss(int visibleColumn) => _headerCss[visibleColumn];

    /// <summary>A filter text box: alert border while its text can't be read, numbers right-aligned, room for the clear button.</summary>
    public static string FilterInputCss(MaviGridColumn column, bool invalid) =>
        $"{FilterControlCss} pr-8 {(invalid ? "border-(--theme-alert-text)" : "border-(--theme-default-three)")}{(IsNumeric(column) ? " text-right" : string.Empty)}";

    public static readonly string FilterSelectCss = $"{FilterControlCss} border-(--theme-default-three) cursor-pointer";

    /// <summary>A cell's content as a button, for grids with a cell click handler. Navigational cells underline on hover, like links.</summary>
    public static string CellButtonCss(MaviGridColumn column) =>
        column.CellBehavior == MaviGridColumnCellBehavior.Navigational ? $"{CellButtonBaseCss} underline-offset-2 hover:underline" : CellButtonBaseCss;

    public static bool IsNumeric(MaviGridColumn column) => column.PropertyType is MaviGridPropertyType.Int or MaviGridPropertyType.Decimal;

    public static MaviGridLayout Create(IReadOnlyList<MaviGridColumn> columns, IReadOnlySet<string> hidden, MaviGridParameters parameters, bool accessDenied)
    {
        var visible = columns.Where(c => !hidden.Contains(c.Key)).OrderBy(c => c.Sequence).ThenBy(c => c.Index).ToArray();
        return new MaviGridLayout(visible, parameters, accessDenied);
    }

    private static int State(int rowIndex, bool selected) => selected ? SELECTED : rowIndex & 1;

    /// <summary>
    /// One track per rendered column: the select column, the visible data columns, the actions column. Stretching
    /// columns share the free width by weight; when none is visible, the actions column takes it.
    /// </summary>
    private static string Tracks(IReadOnlyList<MaviGridColumn> visible, IReadOnlyDictionary<string, int>? overrides, bool showSelect)
    {
        const string fixedTrack = "minmax(min-content, 200px)";
        var tracks = new List<string>(visible.Count + 2);
        var anyStretch = false;

        if (showSelect)
        {
            tracks.Add("min-content");
        }

        foreach (var column in visible)
        {
            var weight = overrides is null ? column.StretchWeight : overrides.GetValueOrDefault(column.Key);
            anyStretch |= weight > 0;
            tracks.Add(weight > 0 ? $"minmax(min-content, {weight.ToString(CultureInfo.InvariantCulture)}fr)" : fixedTrack);
        }

        tracks.Add(anyStretch ? "min-content" : "minmax(min-content, 1fr)");
        return string.Join(' ', tracks);
    }

    private static string CellExtra(MaviGridColumn column)
    {
        var alignment = IsNumeric(column) ? "justify-end text-right tabular-nums" : "justify-start text-left";
        return column.CellBehavior == MaviGridColumnCellBehavior.Navigational ? $"{alignment} font-semibold" : alignment;
    }
}
