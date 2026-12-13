using AngleSharp.Dom;
using Bunit;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>The columns dialog, the hidden-column parameters, and what hiding a column does to its filter and sort (D10).</summary>
public class MaviGridColumnsDialogTests : MaviGridTestContext
{
    private static IElement Checkbox(IRenderedComponent<MaviGrid<int>> grid, string title) =>
        grid.FindAll("dialog label").Single(l => l.TextContent.Trim() == title).QuerySelector("input[type=checkbox]")!;

    private static void ClickDialogButton(IRenderedComponent<MaviGrid<int>> grid, string text) =>
        grid.FindAll("dialog button").Single(b => b.TextContent.Trim() == text).Click();

    [Fact]
    public void Dialog_IsNamedColumns_AndConfirmsWithApply()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        grid.Find("[data-columns-toggle] button").Click();

        Assert.Equal("Columns", grid.Find("dialog h2").TextContent.Trim());
        Assert.Single(grid.FindAll("dialog button"), b => b.TextContent.Trim() == "Apply");
    }

    [Fact]
    public void ApplyWithNoColumnChecked_KeepsTheDialogOpen_AndSaysWhy()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);
        grid.Find("[data-columns-toggle] button").Click();

        foreach (var title in new[] { "Id", "Name", "Note" })
        {
            Checkbox(grid, title).Change(false);
        }

        ClickDialogButton(grid, "Apply");

        Assert.Equal("Choose at least one column.", grid.Find("[data-columns-error]").TextContent.Trim());
        Assert.Equal("alert", grid.Find("[data-columns-error]").GetAttribute("role"));
        Assert.NotEmpty(grid.FindAll("dialog label"));
        Assert.Empty(grid.Instance.HiddenColumnKeys);
    }

    [Fact]
    public void ShowAll_ChecksEveryColumn()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: b => b.Add(x => x.InitialHiddenColumnKeys, ["Name"]));
        grid.Find("[data-columns-toggle] button").Click();
        Assert.False(Checkbox(grid, "Name").HasAttribute("checked"));

        ClickDialogButton(grid, "Show all");
        ClickDialogButton(grid, "Apply");

        Assert.Empty(grid.Instance.HiddenColumnKeys);
        Assert.NotEmpty(grid.FindAll("[data-column-key='Name']"));
    }

    [Fact]
    public void InitialHiddenColumnKeys_HideColumnsAtStart_WithoutChangingTheSort()
    {
        var fetch = new RecordingFetch(1);
        var grid = RenderGrid(fetch.Invoke, new MaviGridParameters { SortColumnKey = "Name", SortOrder = SortOrder.Descending },
            b => b.Add(x => x.InitialHiddenColumnKeys, ["Name"]));

        Assert.Empty(grid.FindAll("[data-column-key='Name']"));
        Assert.Equal("Name", Assert.Single(fetch.Queries).SortColumnKey);
    }

    [Fact]
    public void ChangingTheColumns_RaisesOnHiddenColumnKeysChanged()
    {
        IReadOnlyCollection<string>? reported = null;
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: b => b.Add(x => x.OnHiddenColumnKeysChanged, (IReadOnlyCollection<string> keys) => reported = keys));

        grid.Find("[data-columns-toggle] button").Click();
        Checkbox(grid, "Note").Change(false);
        ClickDialogButton(grid, "Apply");

        Assert.Equal(["Note"], reported);
    }

    [Fact]
    public void HidingAFilteredColumn_ClearsItsFilter_AndFetchesThePageOneAgain()
    {
        var fetch = new RecordingFetch((q, _) => GridPages.PageOf(q, 30, 1));
        var grid = RenderGrid(fetch.Invoke, new MaviGridParameters { EnableFilters = true, FilterDebounceMilliseconds = 0 });
        grid.Find("input[data-filter-key='Name']").Input("Ab");
        grid.WaitForAssertion(() => Assert.NotEmpty(fetch.Queries[^1].Filters));
        grid.Find(NextPageButton).Click();

        grid.InvokeAsync(() => grid.Instance.SetColumnVisible("Name", false));

        grid.WaitForAssertion(() => Assert.Empty(fetch.Queries[^1].Filters));
        Assert.Equal(1, fetch.Queries[^1].PageNumber);

        grid.InvokeAsync(() => grid.Instance.SetColumnVisible("Name", true));
        Assert.Equal(string.Empty, grid.Find("input[data-filter-key='Name']").GetAttribute("value") ?? string.Empty);
    }

    [Fact]
    public void HidingTheSortColumn_ReturnsToTheDefaultOrder()
    {
        var fetch = new RecordingFetch(1);
        var grid = RenderGrid(fetch.Invoke);
        grid.Find("[data-sort-key='Name']").Click();

        grid.InvokeAsync(() => grid.Instance.SetColumnVisible("Name", false));

        grid.WaitForAssertion(() => Assert.Equal(3, fetch.Queries.Count));
        Assert.Null(fetch.Queries[^1].SortColumnKey);
    }

    [Fact]
    public void HidingAColumnThatNeitherFiltersNorSorts_DoesNotFetch()
    {
        var fetch = new RecordingFetch(1);
        var grid = RenderGrid(fetch.Invoke);

        grid.InvokeAsync(() => grid.Instance.SetColumnVisible("Note", false));

        Assert.Empty(grid.FindAll("[data-column-key='Note']"));
        Assert.Single(fetch.Queries);
    }
}
