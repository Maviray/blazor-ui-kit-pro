using Bunit;
using Maviray.Blazor.Components.Pro.Core.Enums.Grid;
using Maviray.Blazor.Components.Pro.Core.Models.Grid;
using Maviray.Blazor.Components.Pro.Grid.UI.Components;
using Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests;

/// <summary>A filter control per column type, the clear button, and text a column can't read (D16, D17).</summary>
public class MaviGridTypedFilterTests : MaviGridTestContext
{
    private static readonly IReadOnlyList<MaviGridColumn> Columns =
    [
        new() { Key = "Id", Title = "Id", Index = 0, Sequence = 1, PropertyType = MaviGridPropertyType.Int, Filterable = true },
        new() { Key = "Name", Title = "Name", Index = 1, Sequence = 2, PropertyType = MaviGridPropertyType.String, Filterable = true },
        new() { Key = "Amount", Title = "Amount", Index = 2, Sequence = 3, PropertyType = MaviGridPropertyType.Decimal, Filterable = true },
        new() { Key = "Active", Title = "Active", Index = 3, Sequence = 4, PropertyType = MaviGridPropertyType.Bool, Filterable = true, TrueText = "Yes", FalseText = "No" },
        new()
        {
            Key = "Status", Title = "Status", Index = 4, Sequence = 5, PropertyType = MaviGridPropertyType.Enum, Filterable = true,
            EnumOptions = [new MaviGridEnumOption("Open", "Open item"), new MaviGridEnumOption("Closed", "Closed item")]
        }
    ];

    // A long pause, so a filter applied before it ends was applied at once.
    private static MaviGridParameters SlowTyping() => new() { EnableFilters = true, FilterDebounceMilliseconds = 60_000 };

    private static MaviGridParameters Instant() => new() { EnableFilters = true, FilterDebounceMilliseconds = 0 };

    private static RecordingFetch Fetch() => new((q, _) => GridPages.PageWith(Columns, q, 1, 1));

    [Fact]
    public void BoolFilter_IsASelect_OfAllAndTheColumnsTexts()
    {
        var grid = RenderGrid(Fetch().Invoke, Instant());

        var options = grid.FindAll("select[data-filter-key='Active'] option");
        Assert.Equal(["All", "Yes", "No"], options.Select(o => o.TextContent.Trim()));
        Assert.Equal(["", "True", "False"], options.Select(o => o.GetAttribute("value")));
    }

    [Fact]
    public void ChoosingABoolOption_FiltersAtOnce()
    {
        var fetch = Fetch();
        var grid = RenderGrid(fetch.Invoke, SlowTyping());

        grid.Find("select[data-filter-key='Active']").Change("False");

        Assert.Equal([new MaviGridColumnFilter("Active", MaviGridFilterCriteria.IsFalse, bool.FalseString)], fetch.Queries[^1].Filters);
    }

    [Fact]
    public void ChoosingAll_ClearsTheFilter()
    {
        var fetch = Fetch();
        var grid = RenderGrid(fetch.Invoke, SlowTyping());
        grid.Find("select[data-filter-key='Active']").Change("True");

        grid.Find("select[data-filter-key='Active']").Change("");

        Assert.Empty(fetch.Queries[^1].Filters);
        Assert.Equal(3, fetch.Queries.Count);
    }

    [Fact]
    public void EnumFilter_MatchesTheChosenOption()
    {
        var fetch = Fetch();
        var grid = RenderGrid(fetch.Invoke, SlowTyping());

        var options = grid.FindAll("select[data-filter-key='Status'] option");
        Assert.Equal(["All", "Open item", "Closed item"], options.Select(o => o.TextContent.Trim()));

        grid.Find("select[data-filter-key='Status']").Change("Closed");

        Assert.Equal([new MaviGridColumnFilter("Status", MaviGridFilterCriteria.Equals, "Closed")], fetch.Queries[^1].Filters);
    }

    [Fact]
    public void TextFilters_SayWhatTheyAccept()
    {
        var grid = RenderGrid(Fetch().Invoke, Instant());

        var name = grid.Find("input[data-filter-key='Name']");
        var id = grid.Find("input[data-filter-key='Id']");
        var amount = grid.Find("input[data-filter-key='Amount']");
        Assert.Equal(("Search...", null), (name.GetAttribute("placeholder"), name.GetAttribute("inputmode")));
        Assert.Equal(("Equals...", "numeric"), (id.GetAttribute("placeholder"), id.GetAttribute("inputmode")));
        Assert.Equal(("Equals...", "decimal"), (amount.GetAttribute("placeholder"), amount.GetAttribute("inputmode")));
        Assert.Equal("Filter Name", name.GetAttribute("aria-label"));
    }

    [Fact]
    public void TextTheColumnCannotRead_KeepsTheFilterAppliedLast_UntilTheBoxIsCleared()
    {
        var fetch = Fetch();
        var grid = RenderGrid(fetch.Invoke, Instant());
        grid.Find("input[data-filter-key='Id']").Input("12");
        grid.WaitForAssertion(() => Assert.Equal([new MaviGridColumnFilter("Id", MaviGridFilterCriteria.Equals, "12")], fetch.Queries[^1].Filters));
        var fetches = fetch.Queries.Count;

        grid.Find("input[data-filter-key='Id']").Input("12a");

        Assert.Equal(fetches, fetch.Queries.Count);
        Assert.Equal("true", grid.Find("input[data-filter-key='Id']").GetAttribute("aria-invalid"));

        grid.Find("input[data-filter-key='Id']").Input("");

        grid.WaitForAssertion(() => Assert.Empty(fetch.Queries[^1].Filters));
        Assert.Null(grid.Find("input[data-filter-key='Id']").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void TextTheColumnCannotRead_GetsAHintForItsType()
    {
        var grid = RenderGrid(Fetch().Invoke, Instant());

        grid.Find("input[data-filter-key='Amount']").Input("x");

        var input = grid.Find("input[data-filter-key='Amount']");
        Assert.Equal("Enter a number, like 12.5", grid.Find($"[id='{input.GetAttribute("aria-describedby")}']").TextContent.Trim());
        Assert.Contains("border-(--theme-alert-text)", input.ClassList);
    }

    [Fact]
    public void ClearButton_ShowsWhileTheBoxHasText_AndClearsTheFilterAtOnce()
    {
        var fetch = Fetch();
        var grid = RenderGrid(fetch.Invoke, Instant());
        Assert.Empty(grid.FindAll("[data-filter-clear]"));

        grid.Find("input[data-filter-key='Name']").Input("Ab");
        grid.WaitForAssertion(() => Assert.NotEmpty(fetch.Queries[^1].Filters));
        var clear = grid.Find("[data-filter-clear='Name']");
        Assert.Equal("Clear filter Name", clear.GetAttribute("aria-label"));

        clear.Click();

        Assert.Empty(fetch.Queries[^1].Filters);
        Assert.Empty(grid.FindAll("[data-filter-clear]"));
        Assert.Equal(string.Empty, grid.Find("input[data-filter-key='Name']").GetAttribute("value") ?? string.Empty);
    }
}
