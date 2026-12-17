using Bunit;
using Maviray.Blazor.Components.Pro.Core.Interfaces;
using Maviray.Blazor.Components.Pro.Core.Interfaces.Grid;
using Maviray.Blazor.Components.Pro.Core.Models;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>The grid menu and the row menus, both Material menu buttons (D11).</summary>
public class MaviGridMenuTests : MaviGridTestContext
{
    private static Action<ComponentParameterCollectionBuilder<MaviGrid<int>>> Menu(params IMaviContextMenuItem[] items) =>
        b => b.Add(x => x.ConstructMainContextMenu, () => Task.FromResult<IEnumerable<IMaviContextMenuItem>>(items));

    [Fact]
    public void GridMenu_IsAMenuButton_NamedByGridMenuTitle()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: Menu(new MaviContextMenuItem { Title = "Export" }));

        var button = grid.Find(MainMenuButton);
        Assert.Equal(("More options", "false"), (button.GetAttribute("aria-label"), button.GetAttribute("aria-expanded")));
        Assert.Empty(grid.FindAll("[data-main-menu-toggle] [role=menu]"));
    }

    [Fact]
    public void GridMenuTitle_NamesTheButton()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, new MaviGridParameters { GridMenuTitle = "Report" }, Menu(new MaviContextMenuItem { Title = "Export" }));

        Assert.Equal("Report", grid.Find(MainMenuButton).GetAttribute("aria-label"));
    }

    [Fact]
    public void ChoosingAGridMenuItem_RaisesItsCallback_AndClosesTheMenu()
    {
        IMaviContextMenuItem? chosen = null;
        var export = new MaviContextMenuItem { Title = "Export" };
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: b =>
        {
            Menu(new MaviContextMenuItem { Title = "Print" }, export)(b);
            b.Add(x => x.OnMainContextMenuButtonClick, (IMaviContextMenuItem item) => chosen = item);
        });

        grid.Find(MainMenuButton).Click();
        grid.FindAll("[data-main-menu-toggle] [role=menuitem]").Single(i => i.TextContent.Trim() == "Export").Click();

        Assert.Same(export, chosen);
        Assert.Empty(grid.FindAll("[data-main-menu-toggle] [role=menu]"));
    }

    [Fact]
    public void DisabledGridMenuItem_IsShownDisabled_AndDoesNothing()
    {
        IMaviContextMenuItem? chosen = null;
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: b =>
        {
            Menu(new MaviContextMenuItem { Title = "Export", Disabled = true })(b);
            b.Add(x => x.OnMainContextMenuButtonClick, (IMaviContextMenuItem item) => chosen = item);
        });

        grid.Find(MainMenuButton).Click();
        var item = grid.Find("[data-main-menu-toggle] [role=menuitem]");
        Assert.Equal("true", item.GetAttribute("aria-disabled"));
        item.Click();

        Assert.Null(chosen);
    }

    [Fact]
    public void RowMenu_IsAMenuButton_NamedByContentMenuTitle_ThatRaisesTheRowAction()
    {
        IMaviRowContextMenuItem<int>? chosen = null;
        var grid = RenderGrid((q, _) => Task.FromResult(GridPages.WithActions(q, 2)),
            configure: b => b.Add(x => x.OnRowContextMenuClick, (IMaviRowContextMenuItem<int> item) => chosen = item));

        var button = grid.Find("[data-row-key='2'] [data-row-actions] button[aria-haspopup='menu']");
        Assert.Equal("Actions", button.GetAttribute("aria-label"));
        button.Click();
        grid.FindAll("[data-row-key='2'] [role=menuitem]").Single(i => i.TextContent.Trim() == "Edit").Click();

        Assert.Equal((2, "Edit"), (chosen!.Key, chosen.Title));
    }

    [Fact]
    public void DisabledRowAction_DoesNothing()
    {
        IMaviRowContextMenuItem<int>? chosen = null;
        var grid = RenderGrid((q, _) => Task.FromResult(GridPages.WithActions(q, 1)),
            configure: b => b.Add(x => x.OnRowContextMenuClick, (IMaviRowContextMenuItem<int> item) => chosen = item));

        grid.Find("[data-row-key='1'] [data-row-actions] button").Click();
        grid.FindAll("[data-row-key='1'] [role=menuitem]").Single(i => i.TextContent.Trim() == "Delete").Click();

        Assert.Null(chosen);
    }

    [Fact]
    public void RowMenus_OnTheLastTwoRowsOfALongPage_OpenUpward()
    {
        var grid = RenderGrid((q, _) => Task.FromResult(GridPages.WithActions(q, 5)));

        Assert.Equal([false, false, false, true, true], grid.FindComponents<MaviGridRowView<int>>().Select(r => r.Instance.MenuOpensUpward));
    }

    [Fact]
    public void RowMenus_OnAShortPage_OpenDownward()
    {
        var grid = RenderGrid((q, _) => Task.FromResult(GridPages.WithActions(q, 3)));

        Assert.All(grid.FindComponents<MaviGridRowView<int>>(), r => Assert.False(r.Instance.MenuOpensUpward));
    }
}
