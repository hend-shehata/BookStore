# Book Store API (ASP.NET Core 9 + EF Core + JWT + Scalar)

Backend كامل لموقع Book Store (EraaSoft): Auth, Books, Cart, Wishlist, Orders, Profile, Contact + لوحة Admin.

## التشغيل

```bash
dotnet restore

# أول مرة فقط: إنشاء الـ migration والداتابيز
dotnet tool install --global dotnet-ef        # لو مش متسطبة
dotnet ef migrations add InitialCreate
dotnet ef database update

dotnet run
```

- Scalar UI: `https://localhost:<port>/scalar/v1`
- OpenAPI JSON: `https://localhost:<port>/openapi/v1.json`
- غيّر `ConnectionStrings:Default` و `Jwt:Key` في `appsettings.json` (الـ Key لازم يبقى طويل وسري).
- أول تشغيل بيعمل Seed: Roles + Admin + Categories + كتب تجريبية + كوبون.
  - **Admin**: `admin@bookstore.com` / `Admin@12345` (غيّره قبل أي نشر)

## الاستخدام من Scalar
1. `POST /api/auth/login` وانسخ الـ `token`.
2. من زر **Authorization → Bearer** الصق الـ token.
3. جرّب باقي الـ endpoints.

## الـ Endpoints (بالنسبة لصفحات الموقع)

| الصفحة / الزر | Method | Endpoint |
|---|---|---|
| Sign Up | POST | `/api/auth/register` |
| Login | POST | `/api/auth/login` |
| Log Out | — | client-side: امسح الـ token |
| Header dropdown / Profile | GET | `/api/profile` |
| Update information | PUT | `/api/profile` |
| Change password | PUT | `/api/profile/password` |
| Profile image | POST | `/api/profile/image` (multipart `file`) |
| Books (search/filter/sort/paging) | GET | `/api/books?search=&categoryId=&publisherId=&year=&minPrice=&maxPrice=&sort=&page=&pageSize=` |
| Book details | GET | `/api/books/{id}` |
| Home: Best Seller | GET | `/api/books/best-sellers` |
| Home: Recommended | GET | `/api/books/recommended` |
| Home: Flash Sale + countdown | GET | `/api/books/flash-sale` |
| Reviews list / add | GET / POST | `/api/books/{id}/reviews` |
| Sidebar categories / publishers / years | GET | `/api/categories`, `/api/publishers`, `/api/years` |
| Cart page | GET | `/api/cart` |
| Header cart badge | GET | `/api/cart/count` |
| Add To Cart | POST | `/api/cart/items` `{bookId, quantity}` |
| + / - quantity | PUT | `/api/cart/items/{bookId}` `{quantity}` |
| Remove | DELETE | `/api/cart/items/{bookId}` |
| Apply discount code | POST / DELETE | `/api/cart/coupon` |
| Check out | POST | `/api/orders` `{address, phone, paymentMethod}` |
| Order History (tabs) | GET | `/api/orders?status=InProgress\|Completed\|Canceled` |
| View order detail | GET | `/api/orders/{id}` |
| Cancel order | POST | `/api/orders/{id}/cancel` |
| Wishlist page | GET | `/api/wishlist` |
| Wishlist badge | GET | `/api/wishlist/count` |
| Heart button | POST / DELETE | `/api/wishlist/{bookId}` |
| Move to cart | POST | `/api/wishlist/{bookId}/move-to-cart` |
| Contact us | POST | `/api/contact` |

### Admin (role = Admin)
`/api/admin/stats`, `books` (POST/PUT/DELETE), `categories`, `publishers`, `orders` (GET + `PUT /{id}/status`), `coupons`, `messages`.

## ملاحظات تصميم
- السعر النهائي (`finalPrice`) = سعر الـ Flash Sale لو شغال، وإلا السعر بعد خصم الكتاب. كود الخصم في الكارت بيتحسب فوقه.
- الضريبة والشحن من `appsettings.json` → `Store:TaxRate`, `Store:ShippingFee`.
- Checkout بيتم داخل Transaction: بيخصم من الـ Stock ويزوّد SoldCount ويفضّي الكارت.
- لو الفرونت على دومين تاني ضيفه في `Cors:Origins`.
- الصور في الداتا التجريبية مسارات نسبية (`/images/book-1.jpg`) زي الفرونت.
