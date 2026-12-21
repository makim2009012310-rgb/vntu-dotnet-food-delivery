using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Common;

/// <summary>Базові параметри списку: сторінка, розмір сторінки, напрям сортування.</summary>
public class PageQuery
{
    [Range(1, int.MaxValue, ErrorMessage = "Номер сторінки має бути не менше 1.")]
    public int Page { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "Розмір сторінки має бути від 1 до 50.")]
    public int PageSize { get; set; } = 10;

    /// <summary>Сортування за спаданням.</summary>
    public bool Desc { get; set; }
}

/// <summary>Сторінка результатів.</summary>
public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public static class QueryableExtensions
{
    /// <summary>Спочатку рахує всі записи, потім бере потрібну сторінку.</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> source,
        PageQuery query, CancellationToken ct)
    {
        var total = await source.CountAsync(ct);
        var items = await source
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);
        return new PagedResult<T>(items, query.Page, query.PageSize, total);
    }
}
