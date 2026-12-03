using Microsoft.AspNetCore.Identity;

namespace BookStore.Api.Models;

public enum OrderStatus { InProgress = 0, Completed = 1, Canceled = 2 }

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? Address { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Book> Books { get; set; } = new();
}

public class Publisher
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Book> Books { get; set; } = new();
}

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Author { get; set; } = "";
    public string? Asin { get; set; }
    public int Year { get; set; }
    public string ImageUrl { get; set; } = "";
    public decimal Price { get; set; }
    public decimal DiscountPercent { get; set; }          // e.g. 25
    public string? DiscountCode { get; set; }             // e.g. Ne212 (informational; validated via Coupons)
    public int Stock { get; set; }
    public int SoldCount { get; set; }                    // used for Best Seller
    public double AverageRating { get; set; }
    public int ReviewsCount { get; set; }
    public decimal? FlashSalePrice { get; set; }
    public DateTime? FlashSaleEndsAt { get; set; }
    public bool IsActive { get; set; } = true;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public int? PublisherId { get; set; }
    public Publisher? Publisher { get; set; }
    public List<Review> Reviews { get; set; } = new();
}

public class Review
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public Book? Book { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    public int Rating { get; set; }                       // 1..5
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class WishlistItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int BookId { get; set; }
    public Book? Book { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class Cart
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string? CouponCode { get; set; }
    public List<CartItem> Items { get; set; } = new();
}

public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public Cart? Cart { get; set; }
    public int BookId { get; set; }
    public Book? Book { get; set; }
    public int Quantity { get; set; }
}

public class Coupon
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public decimal Percent { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Order
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.InProgress;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string ShippingAddress { get; set; } = "";
    public string? Phone { get; set; }
    public string PaymentMethod { get; set; } = "CashOnDelivery";
    public string? CouponCode { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Shipping { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int BookId { get; set; }
    public string Title { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}

public class ContactMessage
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Subject { get; set; }
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
