using Maviray.Blazor.Components.Pro.Core.Attributes.Grid;
using Maviray.Blazor.Components.Pro.Core.Interfaces;
using Maviray.Blazor.Components.Pro.Core.Interfaces.Grid;
using Maviray.Blazor.Components.Pro.Core.Models.Grid;
using Maviray.Blazor.Components.Pro.Core.Services;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Core.Tests.Services;

/// <summary>How a data item is copied into its grid model before <c>ConstructFrom</c> runs.</summary>
public class GridModelMappingTests
{
    [Fact]
    public void Build_ModelThatLeadsBackToTheRow_Throws_NamingTheModel()
    {
        // Entity Framework fills in the back-reference: the lead's Team is the row itself.
        var team = new Team { Id = 1, Name = "Core" };
        team.Lead = new TeamLead { Name = "Ada", Team = team };
        var loaded = new GridLoadedPage<Team>([team], 1, 10, 1);

        var error = Assert.Throws<InvalidOperationException>(() => GridPageBuilder<Team, TeamModel, int>.Build(loaded, new MaviGridQuery()));

        Assert.Contains(nameof(TeamModel), error.Message);
        Assert.Contains("cycle", error.Message);
    }

    private sealed class Team
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public TeamLead? Lead { get; set; }
    }

    private sealed class TeamLead
    {
        public string? Name { get; set; }
        public Team? Team { get; set; }
    }

    // Typed as the entity, not a model: copying it copies the row's whole graph, back-reference included.
    private sealed class TeamLeadModel
    {
        [GridNestedProperty("Lead")]
        public string? Name { get; set; }

        public Team? Team { get; set; }
    }

    private sealed class TeamModel : IGridCollectionModel<Team, int>
    {
        [GridDataProperty(1)]
        public int Id { get; set; }

        [GridDataProperty(2)]
        public string? Name { get; set; }

        [GridNavProperty(3)]
        public TeamLeadModel? Lead { get; set; }

        public int Key => Id;

        public void ConstructFrom(Team dataItem)
        {
        }

        public IEnumerable<IMaviRowContextMenuItem<int>> GetContextActions() => [];
    }
}
