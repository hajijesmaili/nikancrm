using Microsoft.EntityFrameworkCore;

namespace NikanCRM.Models;

public static class PagingExtensions
{
    public static readonly int[] AllowedPageSizes = { 10, 25, 50, 100 };
    public const int DefaultPageSize = 10;

    public static int NormalizePage(int page) => page < 1 ? 1 : page;

    public static int NormalizePageSize(int pageSize)
        => AllowedPageSizes.Contains(pageSize) ? pageSize : DefaultPageSize;

    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, int page = 1, int pageSize = DefaultPageSize)
    {
        page = NormalizePage(page);
        pageSize = NormalizePageSize(pageSize);

        var totalItems = await query.CountAsync();
        var totalPages = totalItems <= 0 ? 1 : (int)Math.Ceiling(totalItems / (double)pageSize);
        if (page > totalPages) page = totalPages;

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }
}
