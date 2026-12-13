using Bunit;
using Maviray.Blazor.Components.Pro.Core.Models.Grid.Menu;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>Cell content as plain text, a button or a link (D21).</summary>
public class MaviGridCellTests : MaviGridTestContext
{
    [Fact]
    public void WithoutAHandlerOrAddress_CellsHoldPlainText()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke);

        var cell = grid.Find("[data-row-key='1'] [data-column-key='Name']");
        Assert.Null(cell.QuerySelector("button"));
        Assert.Null(cell.QuerySelector("a"));
        Assert.Equal("Name 1", cell.TextContent.Trim());
    }

    [Fact]
    public void WithAClickHandler_CellsAreButtons_ThatKeepTheCellsAlignment()
    {
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: b => b.Add(x => x.OnCellClick, (CellClickParameters<int> _) => { }));

        var button = grid.Find("[data-row-key='1'] [data-column-key='Id'] button");
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Contains("[text-align:inherit]", button.ClassList);
    }

    [Fact]
    public void CellHref_MakesTheCellALink_ThatDoesNotRaiseOnCellClick()
    {
        var clicks = 0;
        var grid = RenderGrid(new RecordingFetch(1).Invoke, configure: b =>
        {
            b.Add(x => x.CellHref, (int key, string column) => column == "Name" ? $"/items/{key}" : null);
            b.Add(x => x.OnCellClick, (CellClickParameters<int> _) => clicks++);
        });

        var link = grid.Find("[data-row-key='1'] [data-column-key='Name'] a");
        Assert.Equal("/items/1", link.GetAttribute("href"));
        Assert.Null(grid.Find("[data-row-key='1'] [data-column-key='Name']").QuerySelector("button"));
        Assert.NotNull(grid.Find("[data-row-key='1'] [data-column-key='Id'] button"));
        Assert.Equal(0, clicks);
    }
}
