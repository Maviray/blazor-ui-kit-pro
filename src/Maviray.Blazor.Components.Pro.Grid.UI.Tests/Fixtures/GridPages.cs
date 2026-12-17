using Maviray.Blazor.Components.Pro.Core.Enums.Grid;
using Maviray.Blazor.Components.Pro.Core.Models.Grid;
using Maviray.Blazor.Components.Pro.Core.Models.Grid.Menu;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;

/// <summary>Pages shaped like the factory's output, with columns Id (int), Name (string) and Note (not sortable or filterable).</summary>
public static class GridPages
{
    public static readonly IReadOnlyList<MaviGridColumn> Columns =
    [
        new() { Key = "Id", Title = "Id", Index = 0, Sequence = 1, PropertyType = MaviGridPropertyType.Int, Sortable = true, Filterable = true },
        new() { Key = "Name", Title = "Name", Index = 1, Sequence = 2, PropertyType = MaviGridPropertyType.String, Sortable = true, Filterable = true },
        new() { Key = "Note", Title = "Note", Index = 2, Sequence = 3, PropertyType = MaviGridPropertyType.String }
    ];

    public static MaviGridCollection<int> Page(MaviGridQuery query, params int[] keys) => PageOf(query, keys.Length, keys);

    /// <summary><see cref="Columns"/> with the given stretch weights (others 0), as a model's [GridStretch] marks give them.</summary>
    public static IReadOnlyList<MaviGridColumn> Stretched(params (string Key, int Weight)[] weights) =>
        Columns.Select(c => new MaviGridColumn
        {
            Key = c.Key,
            Title = c.Title,
            Index = c.Index,
            Sequence = c.Sequence,
            PropertyType = c.PropertyType,
            Sortable = c.Sortable,
            Filterable = c.Filterable,
            StretchWeight = weights.FirstOrDefault(w => w.Key == c.Key).Weight
        }).ToArray();

    /// <summary>A page with the given columns (passed through as they are) and a cell "{column key} {row key}" for each.</summary>
    public static MaviGridCollection<int> PageWith(IReadOnlyList<MaviGridColumn> columns, MaviGridQuery query, int totalRows, params int[] keys) => new()
    {
        Columns = columns,
        Rows = keys.Select(key => new MaviGridRow<int>
        {
            Key = key,
            Cells = columns.OrderBy(c => c.Index).Select(c => new MaviGridCell($"{c.Key} {key}")).ToArray()
        }).ToArray(),
        PageNumber = query.PageNumber,
        PageSize = query.PageSize,
        TotalRows = totalRows,
        TotalPages = (totalRows + query.PageSize - 1) / query.PageSize,
        SortColumnKey = query.SortColumnKey,
        SortOrder = query.SortOrder
    };

    public static MaviGridCollection<int> PageOf(MaviGridQuery query, int totalRows, params int[] keys) => new()
    {
        Columns = Columns,
        Rows = keys.Select(key => new MaviGridRow<int>
        {
            Key = key,
            Cells = [new MaviGridCell(key.ToString()), new MaviGridCell($"Name {key}"), new MaviGridCell($"Note {key}")]
        }).ToArray(),
        PageNumber = query.PageNumber,
        PageSize = query.PageSize,
        TotalRows = totalRows,
        TotalPages = (totalRows + query.PageSize - 1) / query.PageSize,
        SortColumnKey = query.SortColumnKey,
        SortOrder = query.SortOrder
    };

    /// <summary>One page of rows keyed 1..count, each with the actions Edit and a disabled Delete.</summary>
    public static MaviGridCollection<int> WithActions(MaviGridQuery query, int count)
    {
        var page = PageOf(query, count, [.. Enumerable.Range(1, count)]);
        return new MaviGridCollection<int>
        {
            Columns = page.Columns,
            Rows = [.. page.Rows.Select(r => new MaviGridRow<int>
            {
                Key = r.Key,
                Cells = r.Cells,
                ContextActions =
                [
                    new MaviRowContextMenuItem<int> { Key = r.Key, Title = "Edit" },
                    new MaviRowContextMenuItem<int> { Key = r.Key, Title = "Delete", Disabled = true }
                ]
            })],
            PageNumber = 1,
            PageSize = query.PageSize,
            TotalRows = count,
            TotalPages = 1
        };
    }

    /// <summary>
    /// The requested page of <paramref name="totalRows"/> rows keyed 1..n, with keyset cursors "after-{last key}" and
    /// "before-{first key}" (none past either end), as a keyset-paging fetch returns them.
    /// </summary>
    public static MaviGridCollection<int> WithCursors(MaviGridQuery query, int totalRows)
    {
        var totalPages = (totalRows + query.PageSize - 1) / query.PageSize;
        var pageNumber = Math.Clamp(query.PageNumber, 1, Math.Max(totalPages, 1));
        var first = (pageNumber - 1) * query.PageSize + 1;
        var keys = Enumerable.Range(first, Math.Clamp(totalRows - first + 1, 0, query.PageSize)).ToArray();
        var page = PageOf(query with { PageNumber = pageNumber }, totalRows, keys);

        return new MaviGridCollection<int>
        {
            Columns = page.Columns,
            Rows = page.Rows,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRows = page.TotalRows,
            TotalPages = page.TotalPages,
            SortColumnKey = page.SortColumnKey,
            SortOrder = page.SortOrder,
            NextPageCursor = pageNumber < totalPages ? $"after-{keys[^1]}" : null,
            PreviousPageCursor = pageNumber > 1 ? $"before-{keys[0]}" : null
        };
    }

    public static MaviGridCollection<int> Denied(string? message = null) => new()
    {
        Columns = Columns.Select(c => new MaviGridColumn { Key = c.Key, Title = c.Title, Index = c.Index, Sequence = c.Sequence, PropertyType = c.PropertyType }).ToArray(),
        AccessDenied = true,
        AccessDeniedMessage = message
    };
}

/// <summary>A FetchData delegate that records every query it receives.</summary>
public sealed class RecordingFetch(Func<MaviGridQuery, int, MaviGridCollection<int>> respond)
{
    public RecordingFetch(params int[] keys) : this((query, _) => GridPages.Page(query, keys))
    {
    }

    public List<MaviGridQuery> Queries { get; } = [];
    public List<CancellationToken> Tokens { get; } = [];

    public Task<MaviGridCollection<int>> Invoke(MaviGridQuery query, CancellationToken cancellationToken)
    {
        Queries.Add(query);
        Tokens.Add(cancellationToken);
        return Task.FromResult(respond(query, Queries.Count));
    }
}
