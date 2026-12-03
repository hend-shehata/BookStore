using BookStore.Api.DTOs;
using BookStore.Api.Models;

namespace BookStore.Api.Services;

public static class BookMapper
{
    public static bool IsFlashSaleActive(this Book b) =>
        b.FlashSalePrice.HasValue && b.FlashSaleEndsAt.HasValue && b.FlashSaleEndsAt > DateTime.UtcNow;

    public static decimal EffectivePrice(this Book b) =>
        b.IsFlashSaleActive()
            ? b.FlashSalePrice!.Value
            : Math.Round(b.Price * (1 - b.DiscountPercent / 100m), 2);

    public static BookDto ToDto(this Book b) => new(
        b.Id, b.Title, b.Description, b.Author, b.Asin, b.Year, b.ImageUrl,
        b.CategoryId, b.Category?.Name, b.PublisherId, b.Publisher?.Name,
        b.Price, b.DiscountPercent, b.DiscountCode, b.EffectivePrice(),
        b.Stock, b.AverageRating, b.ReviewsCount,
        b.IsFlashSaleActive(), b.FlashSalePrice, b.FlashSaleEndsAt);
}
