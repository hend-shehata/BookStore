using BookStore.Api.Data;
using BookStore.Api.DTOs;
using BookStore.Api.Models;
using BookStore.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Controllers;

[Route("api/admin")]
[Authorize(Roles = DbSeeder.AdminRole)]
[Tags("Admin")]
public class AdminController(AppDbContext db) : ApiControllerBase
{
    // ---------- Dashboard ----------
    [HttpGet("stats")]
    public async Task<object> Stats() => new
    {
        Books = await db.Books.CountAsync(b => b.IsActive),
        Users = await db.Users.CountAsync(),
        Orders = await db.Orders.CountAsync(),
        Revenue = await db.Orders.Where(o => o.Status == OrderStatus.Completed).SumAsync(o => (decimal?)o.Total) ?? 0
    };

    // ---------- Books ----------
    [HttpPost("books")]
    public async Task<ActionResult<BookDto>> CreateBook(BookUpsertRequest req)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == req.CategoryId))
            return BadRequest(new ProblemDetails { Title = "Category does not exist." });

        var b = new Book();
        Apply(b, req);
        db.Books.Add(b);
        await db.SaveChangesAsync();
        await db.Entry(b).Reference(x => x.Category).LoadAsync();
        await db.Entry(b).Reference(x => x.Publisher).LoadAsync();
        return CreatedAtAction("GetById", "Books", new { id = b.Id }, b.ToDto());
    }

    [HttpPut("books/{id:int}")]
    public async Task<ActionResult<BookDto>> UpdateBook(int id, BookUpsertRequest req)
    {
        var b = await db.Books.FindAsync(id);
        if (b is null) return NotFound();
        if (!await db.Categories.AnyAsync(c => c.Id == req.CategoryId))
            return BadRequest(new ProblemDetails { Title = "Category does not exist." });

        Apply(b, req);
        await db.SaveChangesAsync();
        await db.Entry(b).Reference(x => x.Category).LoadAsync();
        await db.Entry(b).Reference(x => x.Publisher).LoadAsync();
        return b.ToDto();
    }

    /// <summary>Soft delete (keeps order history intact).</summary>
    [HttpDelete("books/{id:int}")]
    public async Task<IActionResult> DeleteBook(int id)
    {
        var b = await db.Books.FindAsync(id);
        if (b is null) return NotFound();
        b.IsActive = false;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static void Apply(Book b, BookUpsertRequest r)
    {
        b.Title = r.Title; b.Description = r.Description; b.Author = r.Author; b.Asin = r.Asin;
        b.Year = r.Year; b.ImageUrl = r.ImageUrl; b.Price = r.Price; b.DiscountPercent = r.DiscountPercent;
        b.DiscountCode = r.DiscountCode; b.Stock = r.Stock; b.CategoryId = r.CategoryId;
        b.PublisherId = r.PublisherId; b.FlashSalePrice = r.FlashSalePrice; b.FlashSaleEndsAt = r.FlashSaleEndsAt;
        b.IsActive = r.IsActive;
    }

    // ---------- Categories & Publishers ----------
    [HttpPost("categories")]
    public async Task<ActionResult<CategoryDto>> CreateCategory(NameRequest req)
    {
        var c = new Category { Name = req.Name.Trim() };
        db.Categories.Add(c);
        await db.SaveChangesAsync();
        return new CategoryDto(c.Id, c.Name, 0);
    }

    [HttpPut("categories/{id:int}")]
    public async Task<ActionResult<CategoryDto>> UpdateCategory(int id, NameRequest req)
    {
        var c = await db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        c.Name = req.Name.Trim();
        await db.SaveChangesAsync();
        return new CategoryDto(c.Id, c.Name, await db.Books.CountAsync(b => b.CategoryId == id && b.IsActive));
    }

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var c = await db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        if (await db.Books.AnyAsync(b => b.CategoryId == id))
            return BadRequest(new ProblemDetails { Title = "Category still has books." });
        db.Categories.Remove(c);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("publishers")]
    public async Task<ActionResult<PublisherDto>> CreatePublisher(NameRequest req)
    {
        var p = new Publisher { Name = req.Name.Trim() };
        db.Publishers.Add(p);
        await db.SaveChangesAsync();
        return new PublisherDto(p.Id, p.Name);
    }

    // ---------- Orders ----------
    [HttpGet("orders")]
    public async Task<PagedResult<OrderSummaryDto>> Orders([FromQuery] OrderStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.Orders.AsNoTracking().AsQueryable();
        if (status is not null) q = q.Where(o => o.Status == status);

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(o => o.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.Status, o.CreatedAt,
                                             o.ShippingAddress, o.Total, o.Items.Sum(i => i.Quantity)))
            .ToListAsync();
        return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
    }

    [HttpGet("orders/{id:int}")]
    public async Task<ActionResult<OrderDetailDto>> OrderById(int id)
    {
        var o = await db.Orders.AsNoTracking().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        return o is null ? NotFound() : OrdersController.ToDetail(o);
    }

    [HttpPut("orders/{id:int}/status")]
    public async Task<ActionResult<OrderDetailDto>> UpdateOrderStatus(int id, UpdateOrderStatusRequest req)
    {
        var o = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (o is null) return NotFound();
        if (o.Status == OrderStatus.Canceled)
            return BadRequest(new ProblemDetails { Title = "A canceled order cannot be changed." });

        if (req.Status == OrderStatus.Canceled && o.Status == OrderStatus.InProgress)
        {
            var ids = o.Items.Select(i => i.BookId).ToList();
            var books = await db.Books.Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id);
            foreach (var i in o.Items)
                if (books.TryGetValue(i.BookId, out var b)) { b.Stock += i.Quantity; b.SoldCount -= i.Quantity; }
        }

        o.Status = req.Status;
        await db.SaveChangesAsync();
        return OrdersController.ToDetail(o);
    }

    // ---------- Coupons ----------
    [HttpGet("coupons")]
    public async Task<List<Coupon>> Coupons() => await db.Coupons.AsNoTracking().OrderBy(c => c.Code).ToListAsync();

    [HttpPost("coupons")]
    public async Task<ActionResult<Coupon>> CreateCoupon(CouponRequest req)
    {
        var code = req.Code.Trim();
        if (await db.Coupons.AnyAsync(c => c.Code == code))
            return Conflict(new ProblemDetails { Title = "Coupon code already exists." });

        var c = new Coupon { Code = code, Percent = req.Percent, ExpiresAt = req.ExpiresAt, IsActive = req.IsActive };
        db.Coupons.Add(c);
        await db.SaveChangesAsync();
        return c;
    }

    [HttpDelete("coupons/{id:int}")]
    public async Task<IActionResult> DeleteCoupon(int id)
    {
        var c = await db.Coupons.FindAsync(id);
        if (c is null) return NotFound();
        db.Coupons.Remove(c);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Contact messages ----------
    [HttpGet("messages")]
    public async Task<List<ContactMessage>> Messages() =>
        await db.ContactMessages.AsNoTracking().OrderByDescending(m => m.CreatedAt).ToListAsync();
}
