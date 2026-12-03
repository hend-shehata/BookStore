using System.ComponentModel.DataAnnotations;
using BookStore.Api.Models;

namespace BookStore.Api.DTOs;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public record CountDto(int Count);

// ---------- Auth ----------
public class RegisterRequest
{
    [Required, MaxLength(50)] public string FirstName { get; set; } = "";
    [Required, MaxLength(50)] public string LastName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(8)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";
    public bool AgreeTerms { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public record AuthResponse(string Token, DateTime ExpiresAt, ProfileDto User);

public record ProfileDto(string Id, string FirstName, string LastName, string Email,
                         string? PhoneNumber, string? Address, string? ImageUrl, IList<string> Roles);

public class UpdateProfileRequest
{
    [Required, MaxLength(50)] public string FirstName { get; set; } = "";
    [Required, MaxLength(50)] public string LastName { get; set; } = "";
    [EmailAddress] public string? Email { get; set; }
    [Phone] public string? PhoneNumber { get; set; }
    [MaxLength(300)] public string? Address { get; set; }
}

public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = "";
    [Required, MinLength(8)] public string NewPassword { get; set; } = "";
    [Required, Compare(nameof(NewPassword))] public string ConfirmNewPassword { get; set; } = "";
}

// ---------- Catalog ----------
public record CategoryDto(int Id, string Name, int BooksCount);
public record PublisherDto(int Id, string Name);

public record BookDto(
    int Id, string Title, string Description, string Author, string? Asin, int Year, string ImageUrl,
    int CategoryId, string? Category, int? PublisherId, string? Publisher,
    decimal Price, decimal DiscountPercent, string? DiscountCode, decimal FinalPrice,
    int Stock, double AverageRating, int ReviewsCount,
    bool IsFlashSale, decimal? FlashSalePrice, DateTime? FlashSaleEndsAt);

public class BookQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public int? PublisherId { get; set; }
    public int? Year { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public class BookUpsertRequest
{
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required] public string Description { get; set; } = "";
    [Required, MaxLength(150)] public string Author { get; set; } = "";
    public string? Asin { get; set; }
    [Range(1000, 3000)] public int Year { get; set; }
    [Required] public string ImageUrl { get; set; } = "";
    [Range(0.01, 100000)] public decimal Price { get; set; }
    [Range(0, 100)] public decimal DiscountPercent { get; set; }
    public string? DiscountCode { get; set; }
    [Range(0, int.MaxValue)] public int Stock { get; set; }
    public int CategoryId { get; set; }
    public int? PublisherId { get; set; }
    public decimal? FlashSalePrice { get; set; }
    public DateTime? FlashSaleEndsAt { get; set; }
    public bool IsActive { get; set; } = true;
}

public class NameRequest { [Required, MaxLength(100)] public string Name { get; set; } = ""; }

public record ReviewDto(int Id, int BookId, string UserName, int Rating, string? Comment, DateTime CreatedAt);

public class CreateReviewRequest
{
    [Range(1, 5)] public int Rating { get; set; }
    [MaxLength(1000)] public string? Comment { get; set; }
}

public record WishlistItemDto(int Id, DateTime AddedAt, BookDto Book);

public record CartItemDto(int BookId, string Title, string Author, string? Asin, string ImageUrl,
                          decimal UnitPrice, int Quantity, decimal LineTotal, int Stock);

public record CartDto(IReadOnlyList<CartItemDto> Items, int ItemsCount, string? CouponCode,
                      decimal Subtotal, decimal Discount, decimal Shipping, decimal Tax, decimal Total);

public class AddToCartRequest
{
    public int BookId { get; set; }
    [Range(1, 100)] public int Quantity { get; set; } = 1;
}

public class UpdateQuantityRequest { [Range(1, 100)] public int Quantity { get; set; } }
public class ApplyCouponRequest { [Required] public string Code { get; set; } = ""; }

public class CheckoutRequest
{
    [Required, MaxLength(300)] public string Address { get; set; } = "";
    [Phone] public string? Phone { get; set; }
    public string PaymentMethod { get; set; } = "CashOnDelivery";
}

public record OrderSummaryDto(int Id, string OrderNumber, OrderStatus Status, DateTime CreatedAt,
                              string Address, decimal Total, int ItemsCount);

public record OrderItemDto(int BookId, string Title, string ImageUrl, decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderDetailDto(int Id, string OrderNumber, OrderStatus Status, DateTime CreatedAt,
                             string Address, string? Phone, string PaymentMethod, string? CouponCode,
                             decimal Subtotal, decimal Discount, decimal Shipping, decimal Tax, decimal Total,
                             IReadOnlyList<OrderItemDto> Items);

public class UpdateOrderStatusRequest { public OrderStatus Status { get; set; } }

public class CouponRequest
{
    [Required, MaxLength(50)] public string Code { get; set; } = "";
    [Range(1, 100)] public decimal Percent { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ContactRequest
{
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [MaxLength(150)] public string? Subject { get; set; }
    [Required, MaxLength(2000)] public string Message { get; set; } = "";
}
