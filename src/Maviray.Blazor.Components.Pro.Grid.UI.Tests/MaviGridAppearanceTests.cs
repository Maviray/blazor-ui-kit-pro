using Bunit;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>Theme colours, focus outlines, number alignment, header contrast and the sticky header (D3, D4, D6, D7, D22).</summary>
public class MaviGridAppearanceTests : MaviGridTestContext
{
    [Fact]
    public void Grid_UsesTheThemeColours_NotStockOnes()
    {
        var grid = RenderGrid(new RecordingFetch(1, 2).Invoke, new MaviGridParameters { EnableFilters = true, Striped = true, DisplaySelectColumn = true });

        Assert.DoesNotContain("zinc", grid.Markup);
        Assert.Contains("border-(--theme-default-two)", grid.Find("[data-grid]").ClassList);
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
    public void WithoutMaxHeight_NothingSticks()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        var region = grid.Find("[data-grid-region]");
        Assert.Null(region.GetAttribute("style"));
        Assert.Contains("overflow-x-auto", region.ClassList);
        Assert.Empty(grid.FindAll(".sticky"));
    }
}
