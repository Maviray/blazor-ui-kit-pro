using Maviray.Blazor.Components.Pro.Core.Enums.Grid;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Components;

/// <summary>
/// The grid's built-in texts that have no parameter. Kept in one place, so they can become localizable in one change.
/// </summary>
internal static class MaviGridText
{
    public const string DefaultTableName = "Table";
    public const string Actions = "Actions";
    public const string SelectAllOnPage = "Select all rows on this page";
    public const string SelectRow = "Select row";
    public const string ClearSelection = "Clear selection";
    public const string ClearFilters = "Clear filters";
    public const string Reload = "Reload";
    public const string TryAgain = "Try again";
    public const string NoMatches = "No rows match the filters";
    public const string Columns = "Columns";
    public const string Apply = "Apply";
    public const string ShowAll = "Show all";
    public const string ChooseAColumn = "Choose at least one column.";
    public const string All = "All";
    public const string EqualsPlaceholder = "Equals...";
    public const string Page = "Page";
    public const string Of = "of";
    public const string Loading = "Loading";

    public static string SortBy(string columnTitle) => $"Sort by {columnTitle}";

    public static string FilterBy(string columnTitle) => $"Filter {columnTitle}";

    public static string ClearFilter(string columnTitle) => $"Clear filter {columnTitle}";

    public static string Selected(int count) => $"{count} selected";

    public static string NotOnThisPage(int count) => $"({count} not on this page)";

    public static string RowRange(int first, int last, int total) => $"{first}–{last} of {total}";

    public static string RowsStatus(int first, int last, int total) => $"Rows {first}–{last} of {total}";

    public static string SortedBy(string columnTitle, bool ascending) => $", sorted by {columnTitle}, {(ascending ? "ascending" : "descending")}";

    /// <summary>What to type into a filter of this type, shown when the text can't be read. Null for a type that reads any text.</summary>
    public static string? FilterHint(MaviGridPropertyType type) => type switch
    {
        MaviGridPropertyType.Int => "Enter a whole number",
        MaviGridPropertyType.Decimal => "Enter a number, like 12.5",
        MaviGridPropertyType.DateTime => "Enter a date or time, like 2026-12-31",
        MaviGridPropertyType.TimeSpan => "Enter a duration, like 1:30:00",
        MaviGridPropertyType.Char => "Enter one character",
        MaviGridPropertyType.Guid => "Enter a complete ID",
        _ => null
    };
}
