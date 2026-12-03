using BookStore.Api.Data;
using BookStore.Api.DTOs;
using BookStore.Api.Models;
using BookStore.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Controllers;

[Route("api/orders")]
[Authorize]
[Tags("Orders")]
public class OrdersController(AppDbContext db, CartService carts) : ApiControllerBase
{
    public static OrderDetailDto ToDetail(Order o) => new(
        o.Id, o.OrderNumber, o.Status, o.CreatedAt, o.ShippingAddress, o.Phone, o.PaymentMethod, o.CouponCode,
        o.Subtotal, o.Discount, o.Shipping, o.Tax, o.Total,
        o.Items.Select(i => new OrderItemDto(i.BookId, i.Title, i.ImageUrl, i.UnitPrice, i.Quantity, i.UnitPrice * i.Quantity)).ToList());

    /// <summary>"Check out" button: turn the cart into an order.</summary>
    [HttpPost]
    public async Task<ActionResult<OrderDetailDto>> Checkout(CheckoutRequest req)
    {
        var cart = await carts.GetOrCreateAsync(UserId);
        if (cart.Items.Count == 0)
            return BadRequest(new ProblemDetails { Title = "Your cart is empty." });

        foreach (var i in cart.Items)
            if (!i.Book!.IsActive || i.Quantity > i.Book.Stock)
                return BadRequest(new ProblemDetails { Title = $"'{i.Book.Title}' is not available in the requested quantity." });

        var coupon = await carts.GetValidCouponAsync(cart.CouponCode);
        var totals = carts.Calculate(cart, coupon);

        await using var tx = await db.Database.BeginTransactionAsync();

        var order = new Order
        {
            OrderNumber = await NewOrderNumberAsync(),
            UserId = UserId,
            ShippingAddress = req.Address,
            Phone = req.Phone,
            PaymentMethod = req.PaymentMethod,
            CouponCode = coupon?.Code,
            Subtotal = totals.Subtotal, Discount = totals.Discount,
            Shipping = totals.Shipping, Tax = totals.Tax, Total = totals.Total
        };

        foreach (var i in cart.Items)
        {
            order.Items.Add(new OrderItem
            {
                BookId = i.BookId, Title = i.Book!.Title, ImageUrl = i.Book.ImageUrl,
                UnitPrice = i.Book.EffectivePrice(), Quantity = i.Quantity
            });
            i.Book.Stock -= i.Quantity;
            i.Book.SoldCount += i.Quantity;
        }

        db.Orders.Add(order);
        db.CartItems.RemoveRange(cart.Items);
        cart.CouponCode = null;

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToDetail(order));
    }

    /// <summary>Order History page. Tabs: status = InProgress | Completed | Canceled (omit for all).</summary>
    [HttpGet]
    public async Task<PagedResult<OrderSummaryDto>> GetMine([FromQuery] OrderStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var q = db.Orders.AsNoTracking().Where(o => o.UserId == UserId);
        if (status is not null) q = q.Where(o => o.Status == status);

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(o => o.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.Status, o.CreatedAt,
                                             o.ShippingAddress, o.Total, o.Items.Sum(i => i.Quantity)))
            .ToListAsync();

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
    }

    /// <summary>"View order detail".</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDetailDto>> GetById(int id)
    {
        var o = await db.Orders.AsNoTracking().Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        return o is null ? NotFound() : ToDetail(o);
    }

    /// <summary>Cancel an order that is still In Progress (stock is restored).</summary>
    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<OrderDetailDto>> Cancel(int id)
    {
        var o = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (o is null) return NotFound();
        if (o.Status != OrderStatus.InProgress)
            return BadRequest(new ProblemDetails { Title = "Only orders in progress can be canceled." });

        var ids = o.Items.Select(i => i.BookId).ToList();
        var books = await db.Books.Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id);
        foreach (var i in o.Items)
            if (books.TryGetValue(i.BookId, out var b)) { b.Stock += i.Quantity; b.SoldCount -= i.Quantity; }

        o.Status = OrderStatus.Canceled;
        await db.SaveChangesAsync();
        return ToDetail(o);
    }

    private async Task<string> NewOrderNumberAsync()
    {
        while (true)
        {
            var n = Random.Shared.Next(100000, 999999).ToString();
            if (!await db.Orders.AnyAsync(o => o.OrderNumber == n)) return n;
        }
    }
}
