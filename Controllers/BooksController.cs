using BookStore.Api.Data;
using BookStore.Api.DTOs;
using BookStore.Api.Models;
using BookStore.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Controllers;

[Route("api/books")]
[Tags("Books")]
public class BooksController(AppDbContext db) : ApiControllerBase
{
    private IQueryable<Book> Active => db.Books.AsNoTracking()
        .Include(b => b.Category).Include(b => b.Publisher).Where(b => b.IsActive);

    /// <summary>Books page: search, filter, sort and paginate.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<BookDto>>> GetAll([FromQuery] BookQuery q)
    {
        var page = Math.Max(q.Page, 1);
        var size = Math.Clamp(q.PageSize, 1, 50);
        var query = Active;

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.Trim();
            query = query.Where(b => b.Title.Contains(s) || b.Author.Contains(s));
        }
        if (q.CategoryId is not null) query = query.Where(b => b.CategoryId == q.CategoryId);
        if (q.PublisherId is not null) query = query.Where(b => b.PublisherId == q.PublisherId);
        if (q.Year is not null) query = query.Where(b => b.Year == q.Year);
        if (q.MinPrice is not null) query = query.Where(b => b.Price >= q.MinPrice);
        if (q.MaxPrice is not null) query = query.Where(b => b.Price <= q.MaxPrice);

        query = q.Sort switch
        {
            "price_asc" => query.OrderBy(b => b.Price),
            "price_desc" => query.OrderByDescending(b => b.Price),
            "rating" => query.OrderByDescending(b => b.AverageRating),
            "bestseller" => query.OrderByDescending(b => b.SoldCount),
            _ => query.OrderByDescending(b => b.Id)           // newest
        };

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<BookDto>(items.Select(b => b.ToDto()).ToList(), page, size, total);
    }

    /// <summary>Book details.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookDto>> GetById(int id)
    {
        var book = await Active.FirstOrDefaultAsync(b => b.Id == id);
        return book is null ? NotFound() : book.ToDto();
    }

    /// <summary>Home page: Best Seller carousel.</summary>
    [HttpGet("best-sellers")]
    public async Task<List<BookDto>> BestSellers([FromQuery] int take = 8)
    {
        var books = await Active.OrderByDescending(b => b.SoldCount).Take(Math.Clamp(take, 1, 20)).ToListAsync();
        return books.Select(b => b.ToDto()).ToList();
    }

    /// <summary>Home page: Recommended For You (top rated).</summary>
    [HttpGet("recommended")]
    public async Task<List<BookDto>> Recommended([FromQuery] int take = 4)
    {
        var books = await Active.OrderByDescending(b => b.AverageRating).ThenByDescending(b => b.ReviewsCount)
            .Take(Math.Clamp(take, 1, 20)).ToListAsync();
        return books.Select(b => b.ToDto()).ToList();
    }

    /// <summary>Home page: Flash Sale (active flash-sale books + countdown end time).</summary>
    [HttpGet("flash-sale")]
    public async Task<ActionResult<object>> FlashSale()
    {
        var now = DateTime.UtcNow;
        var books = await Active
            .Where(b => b.FlashSalePrice != null && b.FlashSaleEndsAt > now && b.Stock > 0)
            .OrderBy(b => b.FlashSaleEndsAt).ToListAsync();

        return new
        {
            EndsAt = books.Min(b => b.FlashSaleEndsAt),
            Items = books.Select(b => b.ToDto()).ToList()
        };
    }

    /// <summary>List reviews of a book.</summary>
    [HttpGet("{id:int}/reviews")]
    public async Task<List<ReviewDto>> Reviews(int id) =>
        await db.Reviews.AsNoTracking().Where(r => r.BookId == id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto(r.Id, r.BookId, r.User!.FirstName + " " + r.User.LastName,
                                       r.Rating, r.Comment, r.CreatedAt))
            .ToListAsync();

    /// <summary>Add (or update) the current user's review and refresh the book rating.</summary>
    [HttpPost("{id:int}/reviews")]
    [Authorize]
    public async Task<ActionResult<ReviewDto>> AddReview(int id, CreateReviewRequest req)
    {
        var book = await db.Books.FindAsync(id);
        if (book is null || !book.IsActive) return NotFound();

        var review = await db.Reviews.Include(r => r.User)
            .FirstOrDefaultAsync(r => r.BookId == id && r.UserId == UserId);

        if (review is null)
        {
            review = new Review { BookId = id, UserId = UserId };
            db.Reviews.Add(review);
        }
        review.Rating = req.Rating;
        review.Comment = req.Comment;
        review.CreatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var stats = await db.Reviews.Where(r => r.BookId == id)
            .GroupBy(r => 1).Select(g => new { Avg = g.Average(r => r.Rating), Count = g.Count() }).FirstAsync();
        book.AverageRating = Math.Round(stats.Avg, 1);
        book.ReviewsCount = stats.Count;
        await db.SaveChangesAsync();

        var name = await db.Users.Where(u => u.Id == UserId).Select(u => u.FirstName + " " + u.LastName).FirstAsync();
        return new ReviewDto(review.Id, id, name, review.Rating, review.Comment, review.CreatedAt);
    }
}
