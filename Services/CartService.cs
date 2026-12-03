using BookStore.Api.Data;
using BookStore.Api.DTOs;
using BookStore.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Services;

public class CartService(AppDbContext db, IConfiguration cfg)
{
    public async Task<Cart> GetOrCreateAsync(string userId)
    {
        var cart = await db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            db.Carts.Add(cart);
            await db.SaveChangesAsync();
        }
        return cart;
    }

    public async Task<Coupon?> GetValidCouponAsync(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var c = code.Trim();
        return await db.Coupons.FirstOrDefaultAsync(x =>
            x.Code == c && x.IsActive && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow));
    }

    public async Task<CartDto> BuildDtoAsync(Cart cart)
    {
        var coupon = await GetValidCouponAsync(cart.CouponCode);
        return Calculate(cart, coupon);
    }

    public CartDto Calculate(Cart cart, Coupon? coupon)
    {
        var items = cart.Items.Select(i =>
        {
            var unit = i.Book!.EffectivePrice();
            return new CartItemDto(i.BookId, i.Book.Title, i.Book.Author, i.Book.Asin, i.Book.ImageUrl,
                                   unit, i.Quantity, unit * i.Quantity, i.Book.Stock);
        }).ToList();

        var subtotal = items.Sum(i => i.LineTotal);
        var discount = coupon is null ? 0 : Math.Round(subtotal * coupon.Percent / 100m, 2);
        var shipping = items.Count == 0 ? 0 : cfg.GetValue<decimal>("Store:ShippingFee");
        var taxRate = cfg.GetValue<decimal>("Store:TaxRate");
        var tax = Math.Round((subtotal - discount) * taxRate, 2);
        var total = subtotal - discount + shipping + tax;

        return new CartDto(items, items.Sum(i => i.Quantity), coupon?.Code,
                           subtotal, discount, shipping, tax, total);
    }
}
