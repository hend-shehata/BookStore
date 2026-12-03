using BookStore.Api.Data;
using BookStore.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Controllers;

[Tags("Catalog")]
public class CatalogController(AppDbContext db) : ApiControllerBase
{
    /// <summary>Sidebar categories with book counts.</summary>
    [HttpGet("api/categories")]
    public async Task<List<CategoryDto>> Categories() =>
        await db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Books.Count(b => b.IsActive)))
            .ToListAsync();

    /// <summary>Sidebar publishers filter.</summary>
    [HttpGet("api/publishers")]
    public async Task<List<PublisherDto>> Publishers() =>
        await db.Publishers.AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new PublisherDto(p.Id, p.Name)).ToListAsync();

    /// <summary>Sidebar years filter.</summary>
    [HttpGet("api/years")]
    public async Task<List<int>> Years() =>
        await db.Books.AsNoTracking().Where(b => b.IsActive)
            .Select(b => b.Year).Distinct().OrderByDescending(y => y).ToListAsync();
}
