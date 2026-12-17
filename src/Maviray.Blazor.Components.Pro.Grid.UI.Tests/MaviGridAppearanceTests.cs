using AngleSharp.Dom;
using Bunit;
using Maviray.Blazor.Components.Pro.Core.Interfaces;
using Maviray.Blazor.Components.Pro.Core.Models;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>
/// Theme colours, focus outlines, number alignment, header contrast and the sticky header (D3, D4, D6, D7, D22), and the
/// table styling the grid shares with the library's tables: the header and pager band, its text, the lines and the menu
/// buttons' hover.
/// </summary>
public class MaviGridAppearanceTests : MaviGridTestContext
{
    [Fact]
    public void Grid_UsesTheThemeColours_NotStockOnes()
    {
        var grid = RenderGrid(new RecordingFetch(1, 2).Invoke, new MaviGridParameters { EnableFilters = true, Striped = true, DisplaySelectColumn = true });

        Assert.DoesNotContain("zinc", grid.Markup);
        Assert.Contains("border-(--theme-table-border)", grid.Find("[data-grid]").ClassList);
    }

    [Fact]
    public void HeaderAndFilterRow_SitOnTheTableBand()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters { EnableFilters = true, DisplaySelectColumn = true });

        var cells = grid.FindAll("[role=rowgroup]")[0].QuerySelectorAll("[role=columnheader], [role=cell]");
        Assert.Equal(10, cells.Length); // Select, Id, Name, Note and actions: once with the titles and once with the filters.
        Assert.All(cells, cell => Assert.Contains("bg-(--theme-table-header)", cell.ClassList));
    }

    [Fact]
    public void ColumnTitles_AreSmallUppercaseLabels_InTheTableHeaderText()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        // Name sorts, so its title is a button; Note doesn't, so its title is plain text.
        IElement[] titles = [grid.Find("button[data-sort-key='Name']"), grid.Find("[data-column-header][data-column-key='Note'] > span")];
        Assert.All(titles, title => Assert.All(
            ["text-xs", "font-semibold", "uppercase", "tracking-wider", "leading-5", "font-ui", "text-(--theme-on-table-header)"],
            expected => Assert.Contains(expected, title.ClassList)));
    }

    [Fact]
    public void Pager_SitsOnTheTableBand_InTheTableHeaderText()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        Assert.Contains("bg-(--theme-table-header)", grid.Find("[data-pager] > div").ClassList);
        // "Rows per page", the row range, "Page" and "of 1".
        var texts = grid.FindAll("[data-pager] label, [data-row-range], [data-row-range] + div > span");
        Assert.Equal(4, texts.Count);
        Assert.All(texts, text => Assert.Contains("text-(--theme-on-table-header)", text.ClassList));
    }

    [Fact]
    public void TableHeaderText_KeepsFourPointFiveToOneOnTheBand() =>
        Assert.True(ThemeColors.Contrast(ThemeColors.Hex("--theme-on-table-header"), ThemeColors.Hex("--theme-table-header")) >= 4.5);

    [Fact]
    public void Toolbar_IsASlightlyDarkerShadeOfTheBand()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        var toolbar = grid.Find("[data-grid-toolbar]").ClassList;
        var band = ThemeColors.In(grid.Find("[data-column-header]").ClassList, "bg");
        // Mixed from the band's token, so overriding the band restyles the toolbar too.
        Assert.Contains(toolbar, c => c.StartsWith("bg-[", StringComparison.Ordinal) && c.Contains("var(--theme-table-header)", StringComparison.Ordinal));
        Assert.True(ThemeColors.Luminance(ThemeColors.In(toolbar, "bg")) < ThemeColors.Luminance(band), "The toolbar is darker than the band.");
        Assert.InRange(ThemeColors.Contrast(ThemeColors.In(toolbar, "bg"), band), 1.02, 1.1);
    }

    [Fact]
    public void Lines_AreTableBorders()
    {
        var grid = RenderGrid(new RecordingFetch(1, 2).Invoke, new MaviGridParameters { EnableFilters = true, DisplaySelectColumn = true });

        Assert.Contains("border-(--theme-table-border)", grid.Find("[data-grid-toolbar]").ClassList);
        // Under the titles, under the filters and under every row.
        var cells = grid.FindAll("[role=columnheader], [role=cell]");
        Assert.Equal(20, cells.Count);
        Assert.All(cells, cell => Assert.All(["border-b", "border-(--theme-table-border)"], expected => Assert.Contains(expected, cell.ClassList)));
        Assert.All(["border-t", "border-(--theme-table-border)"], expected => Assert.Contains(expected, grid.Find("[data-pager]").ClassList));
    }

    [Fact]
    public void Pager_DrawsOneLineWithTheLastRow()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        // Pulled up over the last row's line, and positioned so that it paints over the rows' positioned wrapper.
        Assert.All(["-mt-px", "relative"], expected => Assert.Contains(expected, grid.Find("[data-pager]").ClassList));
    }

    [Fact]
    public void MenuButtons_DarkenOnHover_BeyondTheBandTheToolbarAndAHoveredRow()
    {
        var grid = RenderGrid((q, _) => Task.FromResult(GridPages.WithActions(q, 2)), configure: b => b.Add(x => x.ConstructMainContextMenu,
            () => Task.FromResult<IEnumerable<IMaviContextMenuItem>>([new MaviContextMenuItem { Title = "Export" }])));

        var band = ThemeColors.Luminance(ThemeColors.In(grid.Find("[data-column-header]").ClassList, "bg"));
        var toolbar = ThemeColors.Luminance(ThemeColors.In(grid.Find("[data-grid-toolbar]").ClassList, "bg"));
        var hoveredRow = ThemeColors.Luminance(ThemeColors.In(grid.Find("[data-row-key='1'] [data-column-key='Name']").ClassList, "group-hover:bg"));
        var buttons = grid.FindAll("[aria-haspopup=menu]");
        Assert.Equal(3, buttons.Count); // The grid menu and two rows' menus.
        Assert.All(buttons, button =>
        {
            var hovered = ThemeColors.Luminance(ThemeColors.In(button.ClassList, "hover:bg"));
            var pressed = ThemeColors.Luminance(ThemeColors.In(button.ClassList, "active:bg"));
            Assert.True(hovered < band, "A hovered menu button is darker than the header band.");
            Assert.True(hovered < toolbar, "A hovered menu button is darker than the toolbar the grid menu sits on.");
            Assert.True(hovered < hoveredRow, "A hovered menu button is darker than the hovered row it sits on.");
            Assert.True(pressed < hovered, "A pressed menu button is darker than a hovered one.");
        });
    }

    [Fact]
    public void Controls_KeepTheLibrarysFocusOutline()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters { EnableFilters = true });

        Assert.All(
            [grid.Find("input[data-filter-key='Name']"), grid.Find("select[data-page-size]"), grid.Find("input[data-page-goto]")],
            control => Assert.DoesNotContain("focus:outline-none", control.ClassList));
    }

    [Fact]
    public void NumberColumns_AreRightAligned_WithTabularFigures()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters { EnableFilters = true });

        Assert.Contains("justify-end", grid.Find("[data-column-header][data-column-key='Id']").ClassList);
        Assert.Contains("tabular-nums", grid.Find("[data-row-key='1'] [data-column-key='Id']").ClassList);
        Assert.Contains("text-right", grid.Find("[data-row-key='1'] [data-column-key='Id']").ClassList);
        Assert.Contains("text-right", grid.Find("input[data-filter-key='Id']").ClassList);
        Assert.Contains("text-left", grid.Find("[data-row-key='1'] [data-column-key='Name']").ClassList);
    }

    [Fact]
    public void HeadersThatDoNotSort_AreAtFullContrast()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        Assert.Empty(grid.FindAll("[data-column-header] .opacity-70"));
    }

    [Fact]
    public void MaxHeight_ScrollsTheRegion_AndSticksTheHeader()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters { MaxHeight = "20rem" });

        var region = grid.Find("[data-grid-region]");
        Assert.Equal("max-height:20rem", region.GetAttribute("style"));
        Assert.Contains("overflow-auto", region.ClassList);
        Assert.Contains("sticky", grid.Find("[data-column-header][data-column-key='Name']").ClassList);
    }

    [Fact]
    public void StickyHeader_KeepsTheBandAndItsLine()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters { MaxHeight = "20rem" });

        // The band is opaque, so the header still covers the rows scrolling under it.
        var header = grid.Find("[data-column-header][data-column-key='Name']");
        Assert.All(["sticky", "bg-(--theme-table-header)", "border-b", "border-(--theme-table-border)"], expected => Assert.Contains(expected, header.ClassList));
        Assert.DoesNotContain("bg-white", header.ClassList);
    }

    [Fact]
    public void WithoutMaxHeight_NothingSticks()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        var region = grid.Find("[data-grid-region]");
        Assert.Null(region.GetAttribute("style"));
        Assert.Contains("overflow-x-auto", region.ClassList);
        Assert.Empty(grid.FindAll(".sticky"));
    }
}
