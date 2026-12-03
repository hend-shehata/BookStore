using BookStore.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Publisher> Publishers => Set<Publisher>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Book>(e =>
        {
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.DiscountPercent).HasPrecision(5, 2);
            e.Property(x => x.FlashSalePrice).HasPrecision(18, 2);
            e.HasIndex(x => x.Title);
        });

        b.Entity<Coupon>(e =>
        {
            e.Property(x => x.Percent).HasPrecision(5, 2);
            e.HasIndex(x => x.Code).IsUnique();
        });

        b.Entity<Order>(e =>
        {
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Discount).HasPrecision(18, 2);
            e.Property(x => x.Shipping).HasPrecision(18, 2);
            e.Property(x => x.Tax).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<OrderItem>().Property(x => x.UnitPrice).HasPrecision(18, 2);

        b.Entity<Review>(e =>
        {
            e.HasIndex(x => new { x.BookId, x.UserId }).IsUnique();   // one review per user per book
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<WishlistItem>().HasIndex(x => new { x.UserId, x.BookId }).IsUnique();
        b.Entity<Cart>().HasIndex(x => x.UserId).IsUnique();
        b.Entity<CartItem>().HasIndex(x => new { x.CartId, x.BookId }).IsUnique();
    }
}

public static class DbSeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    public static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        foreach (var r in new[] { AdminRole, UserRole })
            if (!await roles.RoleExistsAsync(r)) await roles.CreateAsync(new IdentityRole(r));

        if (await users.FindByEmailAsync("admin@bookstore.com") is null)
        {
            var admin = new ApplicationUser
            {
                UserName = "admin@bookstore.com",
                Email = "admin@bookstore.com",
                FirstName = "Admin",
                LastName = "User",
                EmailConfirmed = true
            };
            await users.CreateAsync(admin, "Admin@12345");
            await users.AddToRoleAsync(admin, AdminRole);
        }

        if (await db.Categories.AnyAsync()) return;

        var cats = new[] { "Business", "Kids", "Art", "History", "Self Help", "Romance", "Fantasy", "Music", "Cooking" }
            .Select(n => new Category { Name = n }).ToList();
        db.Categories.AddRange(cats);

        var pubs = new[] { "Plata Publishing", "EraaSoft Press", "Nile Books" }
            .Select(n => new Publisher { Name = n }).ToList();
        db.Publishers.AddRange(pubs);
        await db.SaveChangesAsync();

        int Cat(string name) => cats.First(c => c.Name == name).Id;
        string[] imgs = { "book-1.jpg", "book-2.png", "book-3.jpg", "book-4.jpg", "book-5.jpg", "book-6.jpg", "book-7.png", "book-8.png" };
        var now = DateTime.UtcNow;
        var n = 0;

        Book B(string title, string author, int year, decimal price, string cat, int sold,
               double rating, int reviews, int stock = 40, decimal disc = 0, string? code = null,
               decimal? flash = null)
        {
            var i = n++;
            return new Book
            {
                Title = title,
                Author = author,
                Year = year,
                Price = price,
                CategoryId = Cat(cat),
                PublisherId = pubs[i % pubs.Count].Id,
                Description = $"{title} by {author}. A popular title in our {cat} collection.",
                ImageUrl = $"/images/{imgs[i % imgs.Length]}",
                Asin = $"B0{(1000000 + i * 7919):D7}",
                SoldCount = sold,
                AverageRating = rating,
                ReviewsCount = reviews,
                Stock = stock,
                DiscountPercent = disc,
                DiscountCode = code,
                FlashSalePrice = flash,
                FlashSaleEndsAt = flash is null ? null : now.AddDays(30)
            };
        }

        db.Books.AddRange(
            B("Rich Dad And Poor Dad", "Robert T. Kiyosaki", 1999, 40, "Business", 520, 4.5, 210, disc: 25, code: "Ne212"),
            B("The Psychology of Money", "Morgan Housel", 2020, 35, "Business", 410, 4.7, 340),
            B("Atomic Habits", "James Clear", 2018, 38, "Self Help", 650, 4.8, 520, disc: 10),
            B("Deep Work", "Cal Newport", 2016, 32, "Self Help", 230, 4.4, 150, stock: 4, flash: 22),
            B("Sapiens", "Yuval Noah Harari", 2011, 45, "History", 380, 4.6, 410, stock: 4, flash: 30),
            B("The Guns of August", "Barbara Tuchman", 1962, 28, "History", 90, 4.3, 75),
            B("The Hobbit", "J.R.R. Tolkien", 1937, 30, "Fantasy", 440, 4.7, 480),
            B("Pride and Prejudice", "Jane Austen", 1813, 20, "Romance", 300, 4.5, 390, disc: 15),
            B("The Story of Art", "E.H. Gombrich", 1950, 50, "Art", 120, 4.4, 95, stock: 4, flash: 35),
            B("Charlotte's Web", "E.B. White", 1952, 18, "Kids", 270, 4.6, 260),
            B("Salt Fat Acid Heat", "Samin Nosrat", 2017, 42, "Cooking", 160, 4.5, 140),
            B("The Rest Is Noise", "Alex Ross", 2007, 33, "Music", 70, 4.2, 60));

        db.Coupons.AddRange(
            new Coupon { Code = "Ne212", Percent = 25 },
            new Coupon { Code = "WELCOME10", Percent = 10 });

        await db.SaveChangesAsync();
    }
}
