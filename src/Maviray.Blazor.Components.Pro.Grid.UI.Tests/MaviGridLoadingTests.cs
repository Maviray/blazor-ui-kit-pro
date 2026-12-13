using Bunit;
using Maviray.Blazor.Components.Pro.Core.Models.Grid;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>The delayed loading indicator: an overlay for the first page, a progress bar after it (D12).</summary>
public class MaviGridLoadingTests : MaviGridTestContext
{
    [Fact]
    public void QuickFetch_ShowsNoIndicator()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters());

        Assert.Empty(grid.FindAll("[data-grid-loading]"));
        Assert.Empty(grid.FindAll("[data-grid-progress]"));
    }

    [Fact]
    public async Task SlowFirstFetch_ShowsTheOverlay_OnlyAfterTheDelay()
    {
        var pending = new TaskCompletionSource<MaviGridCollection<int>>();
        var grid = RenderGrid((_, _) => pending.Task, new MaviGridParameters { LoadingIndicatorDelayMilliseconds = 100 });

        Assert.Empty(grid.FindAll("[data-grid-loading]"));
        grid.WaitForElement("[data-grid-loading] [role=progressbar]");

        await grid.InvokeAsync(() => pending.SetResult(GridPages.Page(new MaviGridQuery(), 1)));

        grid.WaitForAssertion(() => Assert.Empty(grid.FindAll("[data-grid-loading]")));
    }

    [Fact]
    public void WithNoDelay_TheIndicatorShowsAtOnce()
    {
        var grid = RenderGrid((_, _) => new TaskCompletionSource<MaviGridCollection<int>>().Task, new MaviGridParameters { LoadingIndicatorDelayMilliseconds = 0 });

        Assert.NotNull(grid.Find("[data-grid-loading]"));
    }

    [Fact]
    public async Task SlowLaterFetch_ShowsAProgressBar_AndKeepsTheRows()
    {
        var pending = new TaskCompletionSource<MaviGridCollection<int>>();
        var calls = 0;
        var grid = RenderGrid((q, _) => ++calls == 1 ? Task.FromResult(GridPages.Page(q, 1)) : pending.Task,
            new MaviGridParameters { LoadingIndicatorDelayMilliseconds = 0 });

        var refresh = grid.InvokeAsync(() => grid.Instance.RefreshAsync());

        Assert.NotNull(grid.Find("[data-grid-progress] [role=progressbar]"));
        Assert.Empty(grid.FindAll("[data-grid-loading]"));
        Assert.Equal(["1"], RowKeys(grid));

        await grid.InvokeAsync(() => pending.SetResult(GridPages.Page(new MaviGridQuery(), 2)));
        await refresh;

        Assert.Empty(grid.FindAll("[data-grid-progress]"));
        Assert.Equal(["2"], RowKeys(grid));
    }
}
