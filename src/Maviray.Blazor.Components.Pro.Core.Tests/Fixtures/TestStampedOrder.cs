namespace Maviray.Blazor.Components.Pro.Core.Tests.Fixtures;

// One moment stored as each kind of date member: as entered (DateTime), in UTC (DateTimeOffset, and a nullable one),
// and as a day (DateOnly).
public class TestStampedOrder
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ShippedAtUtc { get; set; }
    public DateOnly CreatedOn { get; set; }
}
