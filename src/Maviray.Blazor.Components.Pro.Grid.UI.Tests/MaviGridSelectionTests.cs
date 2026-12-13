using Bunit;
using Maviray.Blazor.Components.Material.Components.Inputs;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>The select column, select all, the selected-row colour and the selection summary (D19).</summary>
public class MaviGridSelectionTests : MaviGridTestContext
{
    private static RecordingFetch TwoPages() =>
        new((q, _) => q.PageNumber == 1 ? GridPages.PageOf(q, 20, 1, 2) : GridPages.PageOf(q, 20, 11, 12));

    private static MaviGridParameters Selectable() => new() { DisplaySelectColumn = true };

    [Fact]
    public void SelectColumn_ComesFirst()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, Selectable());

        Assert.True(grid.FindAll("[role=columnheader]")[0].HasAttribute("data-select-header"));
        Assert.NotNull(grid.Find("[data-row-key='1']").QuerySelector("[role=cell]")!.QuerySelector("input[type=checkbox]"));
    }

    [Fact]
    public void SelectAll_SelectsTheRowsOfThePage_AndKeepsTheRowsOfOtherPages()
    {
        var grid = RenderGrid(TwoPages().Invoke, Selectable());
        grid.Find(NextPageButton).Click();
        grid.Find("[data-row-key='11'] input[type=checkbox]").Change(true);
        grid.Find(PreviousPageButton).Click();

        grid.Find("[data-select-header] input[type=checkbox]").Change(true);
        Assert.Equal([1, 2, 11], grid.Instance.SelectedKeys.Order());
        Assert.True(grid.Find("[data-select-header] input[type=checkbox]").HasAttribute("checked"));

        grid.Find("[data-select-header] input[type=checkbox]").Change(false);
        Assert.Equal([11], grid.Instance.SelectedKeys);
    }

    [Fact]
    public void HeaderCheckbox_IsHalfChecked_WhileSomeRowsOfThePageAreSelected()
    {
        var grid = RenderGrid(TwoPages().Invoke, Selectable());

        grid.Find("[data-row-key='1'] input[type=checkbox]").Change(true);

        var header = grid.FindComponents<MaviCheckbox>().Single(c => c.Instance.Title == "Select all rows on this page");
        Assert.True(header.Instance.Indeterminate);
        Assert.False(header.Instance.Value);
    }

    [Fact]
    public void Toolbar_CountsTheSelection_AndClearsIt()
    {
        var grid = RenderGrid(TwoPages().Invoke, Selectable());
        Assert.Empty(grid.FindAll("[data-selection-summary]"));

        grid.Find("[data-row-key='1'] input[type=checkbox]").Change(true);
        grid.Find(NextPageButton).Click();

        Assert.Equal("1 selected (1 not on this page)", grid.Find("[data-selection-summary]").TextContent.Trim());

        grid.Find("[data-clear-selection]").Click();

        Assert.Empty(grid.Instance.SelectedKeys);
        Assert.Empty(grid.FindAll("[data-selection-summary]"));
    }

    [Fact]
    public void SelectedRow_HasThePrimaryTonalBackground()
    {
        var grid = RenderGrid(new RecordingFetch(1, 2).Invoke, Selectable());

        grid.Find("[data-row-key='1'] input[type=checkbox]").Change(true);

        Assert.Contains("bg-(--theme-primary-tonal)", grid.Find("[data-row-key='1'] [data-column-key='Name']").ClassList);
        Assert.DoesNotContain("bg-(--theme-primary-tonal)", grid.Find("[data-row-key='2'] [data-column-key='Name']").ClassList);
    }
}
