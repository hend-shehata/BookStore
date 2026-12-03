using BookStore.Api.Data;
using BookStore.Api.DTOs;
using BookStore.Api.Models;
using BookStore.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Controllers;

[Route("api/wishlist")]
[Authorize]
[Tags("Wishlist")]
public class WishlistController(AppDbContext db) : ApiControllerBase
{
    /// <summary>Wishlist page.</summary>
    [HttpGet]
    public async Task<List<WishlistItemDto>> Get()
    {
        var items = await db.WishlistItems.AsNoTracking()
            .Include(w => w.Book!).ThenInclude(b => b.Category)
            .Include(w => w.Book!).ThenInclude(b => b.Publisher)
            .Where(w => w.UserId == UserId && w.Book!.IsActive)
            .OrderByDescending(w => w.AddedAt).ToListAsync();
        return items.Select(w => new WishlistItemDto(w.Id, w.AddedAt, w.Book!.ToDto())).ToList();
    }

    /// <summary>Header badge: wishlist count.</summary>
    [HttpGet("count")]
    public async Task<CountDto> Count() => new(await db.WishlistItems.CountAsync(w => w.UserId == UserId));

    /// <summary>Heart button: add a book (idempotent).</summary>
    [HttpPost("{bookId:int}")]
    public async Task<ActionResult<CountDto>> Add(int bookId)
    {
        if (!await db.Books.AnyAsync(b => b.Id == bookId && b.IsActive)) return NotFound();

        if (!await db.WishlistItems.AnyAsync(w => w.UserId == UserId && w.BookId == bookId))
        {
            db.WishlistItems.Add(new WishlistItem { UserId = UserId, BookId = bookId });
            await db.SaveChangesAsync();
        }
        return new CountDto(await db.WishlistItems.CountAsync(w => w.UserId == UserId));
    }

    /// <summary>Remove a book from the wishlist.</summary>
    [HttpDelete("{bookId:int}")]
    public async Task<ActionResult<CountDto>> Remove(int bookId)
    {
        var item = await db.WishlistItems.FirstOrDefaultAsync(w => w.UserId == UserId && w.BookId == bookId);
        if (item is null) return NotFound();
        db.WishlistItems.Remove(item);
        await db.SaveChangesAsync();
        return new CountDto(await db.WishlistItems.CountAsync(w => w.UserId == UserId));
    }

    /// <summary>Move a wishlist book into the cart.</summary>
    [HttpPost("{bookId:int}/move-to-cart")]
    public async Task<IActionResult> MoveToCart(int bookId, [FromServices] CartService carts)
    {
        var item = await db.WishlistItems.Include(w => w.Book)
            .FirstOrDefaultAsync(w => w.UserId == UserId && w.BookId == bookId);
        if (item is null) return NotFound();
        if (item.Book!.Stock < 1) return BadRequest(new ProblemDetails { Title = "Out of stock." });

        var cart = await carts.GetOrCreateAsync(UserId);
        var ci = cart.Items.FirstOrDefault(i => i.BookId == bookId);
        if (ci is null) cart.Items.Add(new CartItem { BookId = bookId, Quantity = 1 });
        else if (ci.Quantity < item.Book.Stock) ci.Quantity++;

        db.WishlistItems.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
