using Maviray.Blazor.Components.Pro.Core.Enums.Grid;
using Maviray.Blazor.Components.Pro.Core.Services;
using Maviray.Blazor.Components.Pro.Core.Tests.Fixtures;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Xunit;

namespace Maviray.Blazor.Components.Pro.Core.Tests.Services;

public class GridFilterBuilderTests
{
    private static readonly TestOrder[] Orders =
    [
        new() { Id = 1, Name = "Alpha", Approved = false, Status = TestOrderStatus.Open, CreatedOn = new DateTime(2026, 1, 1), Vendor = new TestVendor { Code = "A" } },
        new() { Id = 2, Name = null, Approved = null, Status = TestOrderStatus.Closed, CreatedOn = new DateTime(2026, 2, 1), Vendor = new TestVendor { Code = "B" } },
        new() { Id = 3, Name = "Beta", Approved = true, Status = TestOrderStatus.Closed, CreatedOn = new DateTime(2026, 3, 1), Vendor = new TestVendor { Code = "C" } }
    ];

    // Created at 2026-12-06 23:59:59, 2026-12-07 09:30, 2026-12-07 16:05 and 2026-12-08 00:00; order 3 isn't shipped.
    private static readonly TestStampedOrder[] StampedOrders =
    [
        Stamped(1, new DateTime(2026, 12, 6, 23, 59, 59)),
        Stamped(2, new DateTime(2026, 12, 7, 9, 30, 0)),
        Stamped(3, new DateTime(2026, 12, 7, 16, 5, 0), shipped: false),
        Stamped(4, new DateTime(2026, 12, 8, 0, 0, 0))
    ];

    private static TestStampedOrder Stamped(int id, DateTime at, bool shipped = true) => new()
    {
        Id = id,
        CreatedAt = at,
        CreatedAtUtc = new DateTimeOffset(at, TimeSpan.Zero),
        ShippedAtUtc = shipped ? new DateTimeOffset(at, TimeSpan.Zero) : null,
        CreatedOn = DateOnly.FromDateTime(at)
    };

    private static int[] Match(string path, MaviGridFilterCriteria criteria, string value, object? nullDefault = null) =>
        Orders.AsQueryable().Where(GridFilterBuilder<TestOrder>.Build(path, criteria, value, nullDefault)).Select(x => x.Id).ToArray();

    private static int[] MatchStamped(string path, string value) =>
        StampedOrders.AsQueryable().Where(GridFilterBuilder<TestStampedOrder>.Build(path, MaviGridFilterCriteria.Equals, value, null)).Select(x => x.Id).ToArray();

    // The values the filter carries as query parameters, in the order the expression holds them.
    private static object?[] ParameterValues(Expression filter) =>
        ConstantCollector.Collect(filter).Select(c => c.Value).OfType<StrongBox<object?>>().Select(b => b.Value).ToArray();

    [Theory]
    [InlineData("Id", MaviGridFilterCriteria.Equals, "2", new[] { 2 })]
    [InlineData("Id", MaviGridFilterCriteria.NotEquals, "2", new[] { 1, 3 })]
    [InlineData("Id", MaviGridFilterCriteria.GreaterThan, "1", new[] { 2, 3 })]
    [InlineData("Id", MaviGridFilterCriteria.LessThanOrEqual, "2", new[] { 1, 2 })]
    [InlineData("Status", MaviGridFilterCriteria.Equals, "Closed", new[] { 2, 3 })]
    [InlineData("Status", MaviGridFilterCriteria.Equals, "0", new[] { 1 })]
    [InlineData("CreatedOn", MaviGridFilterCriteria.Before, "2026-02-01", new[] { 1 })]
    [InlineData("CreatedOn", MaviGridFilterCriteria.After, "2026-02-01", new[] { 3 })]
    [InlineData("Vendor.Code", MaviGridFilterCriteria.Equals, "C", new[] { 3 })]
    [InlineData("Approved", MaviGridFilterCriteria.IsTrue, "true", new[] { 3 })]
    [InlineData("Approved", MaviGridFilterCriteria.IsFalse, "false", new[] { 1 })]
    public void Build_MatchesTheExpectedRows(string path, MaviGridFilterCriteria criteria, string value, int[] expected)
    {
        Assert.Equal(expected, Match(path, criteria, value));
    }

    [Fact]
    public void Build_Contains_SkipsNullValues()
    {
        Assert.Equal([1, 3], Match("Name", MaviGridFilterCriteria.Contains, "a"));
    }

    [Fact]
    public void Build_Excludes_KeepsNullValues()
    {
        Assert.Equal([2, 3], Match("Name", MaviGridFilterCriteria.Excludes, "Alpha"));
    }

    [Fact]
    public void Build_WithNullDefault_TreatsNullAsTheDefault()
    {
        Assert.Equal([1, 2], Match("Approved", MaviGridFilterCriteria.IsFalse, "false", nullDefault: false));
    }

    [Theory]
    [InlineData("Id", MaviGridFilterCriteria.Equals, "42", 42)]
    [InlineData("Id", MaviGridFilterCriteria.GreaterThan, "42", 42)]
    [InlineData("Name", MaviGridFilterCriteria.Contains, "abc", "abc")]
    [InlineData("Name", MaviGridFilterCriteria.Excludes, "abc", "abc")]
    public void Build_DoesNotEmbedTheFilterValueAsAConstant(string path, MaviGridFilterCriteria criteria, string value, object coerced)
    {
        var filter = GridFilterBuilder<TestOrder>.Build(path, criteria, value, null);

        Assert.DoesNotContain(ConstantCollector.Collect(filter), c => Equals(c.Value, coerced));
    }

    [Theory]
    [InlineData("CreatedAtUtc", "07 Dec 2026", new[] { 2, 3 })]
    [InlineData("CreatedAtUtc", "7 Dec 2026", new[] { 2, 3 })]
    [InlineData("CreatedAtUtc", "2026-12-07", new[] { 2, 3 })]
    [InlineData("CreatedAtUtc", "08 Dec 2026", new[] { 4 })]
    [InlineData("CreatedAtUtc", "06 Dec 2026", new[] { 1 })]
    [InlineData("CreatedAt", "07 Dec 2026", new[] { 2, 3 })]
    [InlineData("CreatedAt", "2026-12-07", new[] { 2, 3 })]
    [InlineData("CreatedAt", "08 Dec 2026", new[] { 4 })]
    [InlineData("ShippedAtUtc", "07 Dec 2026", new[] { 2 })]
    public void Build_Equals_DateWithoutTimeOfDay_MatchesTheWholeDay(string path, string value, int[] expected)
    {
        Assert.Equal(expected, MatchStamped(path, value));
    }

    [Theory]
    [InlineData("CreatedAtUtc", "2026-12-07T09:30:00Z", new[] { 2 })]
    [InlineData("CreatedAt", "2026-12-07 09:30", new[] { 2 })]
    [InlineData("CreatedAt", "2026-12-08 00:00", new[] { 4 })]
    public void Build_Equals_DateWithTimeOfDay_MatchesThatMomentOnly(string path, string value, int[] expected)
    {
        Assert.Equal(expected, MatchStamped(path, value));
    }

    [Fact]
    public void Build_Equals_DateOnlyMember_MatchesThatDay()
    {
        Assert.Equal([2, 3], MatchStamped("CreatedOn", "07 Dec 2026"));
    }

    // Values stored in UTC match the day their cells show, whatever the server's time zone: the day is bounded at UTC
    // midnight, not the server's. DateTimeOffset equality ignores the offset, so the offsets are checked on their own.
    [Fact]
    public void Build_Equals_DateWithoutTimeOfDay_OnADateTimeOffsetMember_BoundsTheDayInUtc()
    {
        var filter = GridFilterBuilder<TestStampedOrder>.Build("CreatedAtUtc", MaviGridFilterCriteria.Equals, "07 Dec 2026", null);

        var bounds = ParameterValues(filter).Cast<DateTimeOffset>().ToArray();

        Assert.Equal([new(2026, 12, 7, 0, 0, 0, TimeSpan.Zero), new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero)], bounds);
        Assert.All(bounds, bound => Assert.Equal(TimeSpan.Zero, bound.Offset));
    }

    [Fact]
    public void Build_Equals_DateWithoutTimeOfDay_OnADateTimeMember_BoundsTheDayAsStored()
    {
        var filter = GridFilterBuilder<TestStampedOrder>.Build("CreatedAt", MaviGridFilterCriteria.Equals, "07 Dec 2026", null);

        var bounds = ParameterValues(filter).Cast<DateTime>().ToArray();

        Assert.Equal([new(2026, 12, 7), new(2026, 12, 8)], bounds);
        Assert.All(bounds, bound => Assert.Equal(DateTimeKind.Unspecified, bound.Kind));
    }

    [Fact]
    public void Build_Equals_DateWithoutTimeOfDay_DoesNotEmbedTheBoundsAsConstants()
    {
        var filter = GridFilterBuilder<TestStampedOrder>.Build("CreatedAtUtc", MaviGridFilterCriteria.Equals, "07 Dec 2026", null);

        Assert.DoesNotContain(ConstantCollector.Collect(filter), c => c.Value is DateTimeOffset);
    }

    // The day after 31 Dec 9999 can't be represented, so that day keeps the exact match rather than failing the fetch.
    [Fact]
    public void Build_Equals_LastRepresentableDay_DoesNotThrow()
    {
        Assert.Empty(MatchStamped("CreatedAtUtc", "9999-12-31"));
    }

    [Fact]
    public void Build_ValueThatDoesNotFitTheProperty_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => GridFilterBuilder<TestOrder>.Build("Id", MaviGridFilterCriteria.Equals, "abc", null));
    }

    [Fact]
    public void Build_NoCriteria_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GridFilterBuilder<TestOrder>.Build("Id", MaviGridFilterCriteria.None, "1", null));
    }

    private sealed class ConstantCollector : ExpressionVisitor
    {
        private readonly List<ConstantExpression> _constants = [];

        public static List<ConstantExpression> Collect(Expression expression)
        {
            var collector = new ConstantCollector();
            collector.Visit(expression);
            return collector._constants;
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            _constants.Add(node);
            return base.VisitConstant(node);
        }
    }
}
