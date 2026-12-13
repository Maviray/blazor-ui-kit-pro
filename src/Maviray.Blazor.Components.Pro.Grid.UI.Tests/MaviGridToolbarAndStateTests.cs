using Bunit;
using Maviray.Blazor.Components.Pro.Core.Models;
using Maviray.Blazor.Components.Pro.Core.Models.Grid;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>The toolbar, and the controls and messages of the no-rows and error states (D8, D9, D13).</summary>
public class MaviGridToolbarAndStateTests : MaviGridTestContext
{
    private static MaviGridParameters Filterable() => new() { EnableFilters = true, FilterDebounceMilliseconds = 0 };

    // Rows unless a filter is applied.
    private static MaviGridCollection<int> NoMatchesWhenFiltered(MaviGridQuery query, int _) =>
        query.Filters.Count > 0 ? GridPages.PageOf(query, 0) : GridPages.PageOf(query, 1, 1);

    [Fact]
    public void Toolbar_HoldsTheColumnsButtonAndTheGridMenu()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: b => b.Add(
            x => x.ConstructMainContextMenu,
            () => Task.FromResult<IEnumerable<Core.Interfaces.IMaviContextMenuItem>>([new MaviContextMenuItem { Title = "Export" }])));

        var toolbar = grid.Find("[data-grid-toolbar]");
        Assert.Equal("Columns", toolbar.QuerySelector("[data-columns-toggle] button")!.TextContent.Trim());
        Assert.NotNull(toolbar.QuerySelector("[data-main-menu-toggle] button[aria-haspopup='menu']"));
    }

    [Fact]
    public void NoRows_KeepsHeadersFiltersToolbarAndPageSize_ButNotTheRangeOrPager()
    {
        var grid = RenderGrid(new RecordingFetch((q, _) => GridPages.PageOf(q, 0)).Invoke, Filterable());

        Assert.NotEmpty(grid.FindAll("[data-column-header]"));
        Assert.NotEmpty(grid.FindAll("input[data-filter-key]"));
        Assert.NotNull(grid.Find("[data-grid-toolbar]"));
        Assert.NotNull(grid.Find("select[data-page-size]"));
        Assert.Empty(grid.FindAll("[data-row-range]"));
        Assert.Empty(grid.FindAll("[data-pager] nav"));
    }

    [Fact]
    public void NoRowsWithoutFilters_OffersReload()
    {
        var fetch = new RecordingFetch((q, _) => GridPages.PageOf(q, 0));
        var grid = RenderGrid(fetch.Invoke);

        var state = grid.Find("[data-grid-state='no-data']");
        Assert.Contains(new MaviGridParameters().NoDataAvailableTitle!, state.TextContent);

        var reload = grid.Find("[data-grid-state='no-data'] button");
        Assert.Equal("Reload", reload.TextContent.Trim());
        reload.Click();
        Assert.Equal(2, fetch.Queries.Count);
    }

    [Fact]
    public void NoRowsWithAFilter_SayNoRowsMatch_AndOfferToClearTheFilters()
    {
        var fetch = new RecordingFetch(NoMatchesWhenFiltered);
        var grid = RenderGrid(fetch.Invoke, Filterable());

        grid.Find("input[data-filter-key='Name']").Input("zz");
        grid.WaitForAssertion(() => Assert.Contains("No rows match the filters", grid.Find("[data-grid-state='no-data']").TextContent));
        Assert.Equal("No rows match the filters", grid.Find("[data-grid-status]").TextContent.Trim());

        grid.Find("[data-grid-state='no-data'] button").Click();

        Assert.Empty(fetch.Queries[^1].Filters);
        Assert.Equal(["1"], RowKeys(grid));
        Assert.Equal(string.Empty, grid.Find("input[data-filter-key='Name']").GetAttribute("value") ?? string.Empty);
    }

    [Fact]
    public void NoRowsWithTextTheColumnCannotRead_SayNoRowsMatch_AndOfferToClearTheFilters()
    {
        var grid = RenderGrid(new RecordingFetch((q, _) => GridPages.PageOf(q, 0)).Invoke, Filterable());

        // "abc" is never applied to an Int column (D17), but the empty state follows what the filter boxes show.
        grid.Find("input[data-filter-key='Id']").Input("abc");

        Assert.Contains("No rows match the filters", grid.Find("[data-grid-state='no-data']").TextContent);
        Assert.Equal("No rows match the filters", grid.Find("[data-grid-status]").TextContent.Trim());

        grid.Find("[data-grid-state='no-data'] button").Click();

        Assert.Null(grid.Find("input[data-filter-key='Id']").GetAttribute("aria-invalid"));
        Assert.Contains(new MaviGridParameters().NoDataAvailableTitle!, grid.Find("[data-grid-state='no-data']").TextContent);
    }

    [Fact]
    public void ClearFiltersInTheToolbar_ShowsWhileAFilterHasText()
    {
        var fetch = new RecordingFetch(1);
        var grid = RenderGrid(fetch.Invoke, Filterable());
        Assert.Empty(grid.FindAll("[data-clear-filters]"));

        grid.Find("input[data-filter-key='Name']").Input("Ab");
        grid.WaitForAssertion(() => Assert.Equal("Clear filters", grid.Find("[data-clear-filters]").TextContent.Trim()));

        grid.Find("[data-clear-filters]").Click();

        Assert.Empty(fetch.Queries[^1].Filters);
        Assert.Empty(grid.FindAll("[data-clear-filters]"));
    }

    [Fact]
    public void ClearFiltersInTheToolbar_AlsoClearsTextTheColumnCannotRead()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, Filterable());

        grid.Find("input[data-filter-key='Id']").Input("abc");
        grid.Find("[data-clear-filters]").Click();

        Assert.Null(grid.Find("input[data-filter-key='Id']").GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task FetchErrorAfterAPage_KeepsHeadersAndFilters_AndOffersTryAgain()
    {
        var fetch = new RecordingFetch((q, call) => call == 2 ? throw new InvalidOperationException() : GridPages.Page(q, 1));
        var grid = RenderGrid(fetch.Invoke, Filterable());

        await grid.InvokeAsync(() => grid.Instance.RefreshAsync());

        Assert.NotNull(grid.Find("[data-grid-body] [data-grid-state='fetch-error']"));
        Assert.NotEmpty(grid.FindAll("[data-column-header]"));
        Assert.NotEmpty(grid.FindAll("input[data-filter-key]"));
        Assert.NotNull(grid.Find("[data-grid-toolbar]"));
        Assert.Empty(grid.FindAll("[data-pager]"));

        var retry = grid.Find("[data-grid-state='fetch-error'] button");
        Assert.Equal("Try again", retry.TextContent.Trim());
        retry.Click();

        grid.WaitForAssertion(() => Assert.Equal(["1"], RowKeys(grid)));
    }

    [Fact]
    public void FirstFetchFailing_ShowsOnlyTheError()
    {
        var grid = RenderGrid((_, _) => Task.FromException<MaviGridCollection<int>>(new InvalidOperationException()));

        Assert.NotNull(grid.Find("[data-grid-state='fetch-error']"));
        Assert.Empty(grid.FindAll("[data-grid-toolbar]"));
        Assert.Empty(grid.FindAll("[data-grid-body]"));
    }
}
