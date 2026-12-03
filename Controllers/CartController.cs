using BookStore.Api.Data;
using BookStore.Api.DTOs;
using BookStore.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Controllers;

[Route("api/cart")]
[Authorize]
[Tags("Cart")]
public class CartController(AppDbContext db, CartService carts) : ApiControllerBase
{
    /// <summary>Cart page: items + payment summary (subtotal, discount, shipping, tax, total).</summary>
    [HttpGet]
    public async Task<CartDto> Get() => await carts.BuildDtoAsync(await carts.GetOrCreateAsync(UserId));

    /// <summary>Header badge: number of items in cart.</summary>
    [HttpGet("count")]
    public async Task<CountDto> Count()
    {
        var count = await db.CartItems.Where(i => i.Cart!.UserId == UserId).SumAsync(i => (int?)i.Quantity) ?? 0;
        return new CountDto(count);
    }

    /// <summary>Add to Cart button. Adds quantity if the book is already in the cart.</summary>
    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> Add(AddToCartRequest req)
    {
        var book = await db.Books.FirstOrDefaultAsync(b => b.Id == req.BookId && b.IsActive);
        if (book is null) return NotFound(new ProblemDetails { Title = "Book not found." });

        var cart = await carts.GetOrCreateAsync(UserId);
        var item = cart.Items.FirstOrDefault(i => i.BookId == req.BookId);
        var newQty = (item?.Quantity ?? 0) + req.Quantity;

        if (newQty > book.Stock)
            return BadRequest(new ProblemDetails { Title = $"Only {book.Stock} copies available." });

        if (item is null) cart.Items.Add(new Models.CartItem { BookId = req.BookId, Quantity = req.Quantity, Book = book });
        else item.Quantity = newQty;

        await db.SaveChangesAsync();
        return await carts.BuildDtoAsync(cart);
    }

    /// <summary>The + / - buttons: set an exact quantity.</summary>
    [HttpPut("items/{bookId:int}")]
    public async Task<ActionResult<CartDto>> UpdateQuantity(int bookId, UpdateQuantityRequest req)
    {
        var cart = await carts.GetOrCreateAsync(UserId);
        var item = cart.Items.FirstOrDefault(i => i.BookId == bookId);
        if (item is null) return NotFound();

        if (req.Quantity > item.Book!.Stock)
            return BadRequest(new ProblemDetails { Title = $"Only {item.Book.Stock} copies available." });

        item.Quantity = req.Quantity;
        await db.SaveChangesAsync();
        return await carts.BuildDtoAsync(cart);
    }

    /// <summary>Remove button.</summary>
    [HttpDelete("items/{bookId:int}")]
    public async Task<ActionResult<CartDto>> Remove(int bookId)
    {
        var cart = await carts.GetOrCreateAsync(UserId);
        var item = cart.Items.FirstOrDefault(i => i.BookId == bookId);
        if (item is null) return NotFound();

        cart.Items.Remove(item);
        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
        return await carts.BuildDtoAsync(cart);
    }

    /// <summary>Empty the cart.</summary>
    [HttpDelete]
    public async Task<IActionResult> Clear()
    {
        var cart = await carts.GetOrCreateAsync(UserId);
        db.CartItems.RemoveRange(cart.Items);
        cart.CouponCode = null;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>"Have a discount code?" → Apply.</summary>
    [HttpPost("coupon")]
    public async Task<ActionResult<CartDto>> ApplyCoupon(ApplyCouponRequest req)
    {
        var coupon = await carts.GetValidCouponAsync(req.Code);
        if (coupon is null) return BadRequest(new ProblemDetails { Title = "Invalid or expired discount code." });

        var cart = await carts.GetOrCreateAsync(UserId);
        cart.CouponCode = coupon.Code;
        await db.SaveChangesAsync();
        return await carts.BuildDtoAsync(cart);
    }

    /// <summary>Remove the applied discount code.</summary>
    [HttpDelete("coupon")]
    public async Task<ActionResult<CartDto>> RemoveCoupon()
    {
        var cart = await carts.GetOrCreateAsync(UserId);
        cart.CouponCode = null;
        await db.SaveChangesAsync();
        return await carts.BuildDtoAsync(cart);
    }
}
