using AngleSharp.Dom;
using Bunit;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>Table roles, the focusable region, accessible names and the status announcement (D1, D2, D14, D15, D18).</summary>
public class MaviGridAccessibilityTests : MaviGridTestContext
{
    private static IElement Header(IRenderedComponent<MaviGrid<int>> grid, string key) =>
        grid.Find($"[data-column-header][data-column-key='{key}']");

    [Fact]
    public void Grid_IsATable_WithAHeaderGroupAndABodyGroup()
    {
        var grid = RenderGrid(new RecordingFetch(1, 2).Invoke, new MaviGridParameters { EnableFilters = true, FilterDebounceMilliseconds = 0 });

        var table = grid.Find("[data-grid-body]");
        Assert.Equal("table", table.GetAttribute("role"));
        Assert.Equal(["rowgroup", "rowgroup"], table.Children.Select(c => c.GetAttribute("role")));
        // The header row, the filter row and one row per record.
        Assert.Equal(4, table.QuerySelectorAll("[role=row]").Length);
        Assert.Equal(["Id", "Name", "Note", "Actions"], grid.FindAll("[role=columnheader]").Select(h => h.TextContent.Trim()));
        Assert.Equal(4, grid.Find("[data-row-key='1']").QuerySelectorAll("[role=cell]").Length);
    }

    [Fact]
    public void SortableHeaders_StateTheirSort_AndShowItsIcon()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters { SortColumnKey = "Name", SortOrder = SortOrder.Descending });

        Assert.Equal("descending", Header(grid, "Name").GetAttribute("aria-sort"));
        Assert.Equal("none", Header(grid, "Id").GetAttribute("aria-sort"));
        Assert.Null(Header(grid, "Note").GetAttribute("aria-sort"));
        Assert.NotNull(grid.Find("[data-sort-key='Name'] svg[data-icon='ChevronDown']"));
        Assert.NotNull(grid.Find("[data-sort-key='Id'] svg[data-icon='ChevronUpDown']"));
    }

    [Fact]
    public void SortButton_IsNamedByTheColumnTitle_SoTheHeaderReadsAsTheTitle()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        var button = grid.Find("[data-sort-key='Name']");
        Assert.Null(button.GetAttribute("aria-label"));
        Assert.Equal("Name", button.TextContent.Trim());
    }

    [Fact]
    public void Region_IsFocusable_AndNamedByTheTitle()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: b => b.Add(x => x.Title, "Customers"));

        var region = grid.Find("[data-grid-region]");
        Assert.Equal(("region", "0", "Customers"), (region.GetAttribute("role"), region.GetAttribute("tabindex"), region.GetAttribute("aria-label")));
    }

    [Fact]
    public void Region_WithoutATitle_IsNamedTable()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        Assert.Equal("Table", grid.Find("[data-grid-region]").GetAttribute("aria-label"));
    }

    [Fact]
    public void RowCheckbox_IsNamedAfterTheFirstVisibleCell()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters { DisplaySelectColumn = true },
            b => b.Add(x => x.InitialHiddenColumnKeys, ["Id"]));

        Assert.Equal("Select row Name 1", grid.Find("[data-row-key='1'] input[type=checkbox]").GetAttribute("aria-label"));
        Assert.Equal("Select all rows on this page", grid.Find("[data-select-header] input[type=checkbox]").GetAttribute("aria-label"));
    }

    [Fact]
    public void StatusRegion_AnnouncesTheRowsAndTheSort()
    {
        var grid = RenderGrid(new RecordingFetch((q, _) => GridPages.PageOf(q with { PageNumber = 2 }, 25, 11, 12)).Invoke,
            new MaviGridParameters { SortColumnKey = "Name", SortOrder = SortOrder.Descending });

        var status = grid.Find("[data-grid-status]");
        Assert.Equal("status", status.GetAttribute("role"));
        Assert.Equal("Rows 11–20 of 25, sorted by Name, descending", status.TextContent.Trim());
    }

    [Fact]
    public void NoRows_AreAnnouncedOnce_ByTheStatusRegion()
    {
        var grid = RenderGrid(new RecordingFetch((q, _) => GridPages.PageOf(q, 0)).Invoke);

        Assert.Null(grid.Find("[data-grid-state='no-data']").GetAttribute("role"));
        Assert.Equal(new MaviGridParameters().NoDataAvailableTitle, grid.Find("[data-grid-status]").TextContent.Trim());
    }

    [Fact]
    public void ActionsColumnHeader_IsNamed_ButNotShown()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        var actions = grid.FindAll("[role=columnheader]")[^1];
        Assert.Equal("Actions", actions.TextContent.Trim());
        Assert.NotNull(actions.QuerySelector(".sr-only"));
    }
}
