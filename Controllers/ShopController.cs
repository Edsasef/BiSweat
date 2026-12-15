using BiSweat.Data;
using BiSweat.Models;
using BiSweat.Models.ViewModels;
using BiSweat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Controllers;

public class ShopController : Controller
{
    private readonly AppDbContext _db;
    private readonly WishlistService _wishlist;

    public ShopController(AppDbContext db, WishlistService wishlist)
    {
        _db = db;
        _wishlist = wishlist;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? category,
        string? color,
        string? size,
        string? fit,
        decimal? minPrice,
        decimal? maxPrice,
        bool inStockOnly = false,
        string sort = "featured")
    {
        var allActive = await _db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .ToListAsync();

        var query = allActive.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.ShortDescription.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.ColorName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (p.Category != null && p.Category.Name.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(p => p.Category != null && p.Category.Slug.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(color))
        {
            query = query.Where(p => p.ColorName.Equals(color, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(size))
        {
            query = query.Where(p => p.SizeList.Any(s => s.Equals(size, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(fit))
        {
            query = query.Where(p => p.FitType.Equals(fit, StringComparison.OrdinalIgnoreCase));
        }

        if (minPrice.HasValue)
        {
            query = query.Where(p => p.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= maxPrice.Value);
        }

        if (inStockOnly)
        {
            query = query.Where(p => p.StockQuantity > 0);
        }

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "newest" => query.OrderByDescending(p => p.CreatedAt),
            "gsm_desc" => query.OrderByDescending(p => p.FabricWeightGsm),
            _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAt)
        };

        var filteredList = query.ToList();

        var vm = new ShopFilterViewModel
        {
            Search = search,
            Category = category,
            Color = color,
            Size = size,
            Fit = fit,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            InStockOnly = inStockOnly,
            Sort = sort,
            Products = filteredList,
            TotalCount = filteredList.Count,
            Categories = await _db.Categories.OrderBy(c => c.SortOrder).ToListAsync(),
            AvailableColors = allActive
                .GroupBy(p => p.ColorName)
                .Select(g => (Name: g.Key, Hex: g.First().ColorHex))
                .OrderBy(c => c.Name)
                .ToList(),
            AvailableFits = allActive
                .Select(p => p.FitType)
                .Distinct()
                .OrderBy(f => f)
                .ToList()
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return RedirectToAction(nameof(Index));

        var product = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);

        if (product == null)
            return NotFound();

        var related = await _db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.Id != product.Id)
            .OrderByDescending(p => p.CategoryId == product.CategoryId)
            .ThenByDescending(p => p.IsFeatured)
            .Take(4)
            .ToListAsync();

        var reviews = await _db.ProductReviews
            .Where(r => r.ProductId == product.Id && r.IsApproved)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var wishIds = await _wishlist.GetWishlistedProductIdsAsync();

        var vm = new ProductDetailViewModel
        {
            Product = product,
            RelatedProducts = related,
            Reviews = reviews,
            AverageRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.Rating), 1) : 5.0,
            IsWishlisted = wishIds.Contains(product.Id)
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int productId, string slug, string customerName, string customerEmail, int rating, string fitFeedback, string comment)
    {
        if (string.IsNullOrWhiteSpace(customerName) || string.IsNullOrWhiteSpace(customerEmail) || string.IsNullOrWhiteSpace(comment))
        {
            TempData["ReviewError"] = "Lütfen ad, e-posta ve yorum alanlarını eksiksiz doldurun.";
            return Redirect($"/Urun/{slug}#reviews");
        }

        var normalizedEmail = customerEmail.Trim().ToLowerInvariant();
        var isVerified = await _db.Orders
            .Include(o => o.Items)
            .AnyAsync(o => o.CustomerEmail.ToLower() == normalizedEmail && o.Status != "İptal" && o.Items.Any(i => i.ProductId == productId));

        _db.ProductReviews.Add(new ProductReview
        {
            ProductId = productId,
            CustomerName = customerName.Trim(),
            CustomerEmail = normalizedEmail,
            Rating = Math.Clamp(rating, 1, 5),
            FitFeedback = fitFeedback is "Dar" or "Bol" ? fitFeedback : "Tam Kalıp",
            Comment = comment.Trim(),
            IsVerifiedBuyer = isVerified,
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["ReviewSuccess"] = isVerified
            ? "Yorumunuz Doğrulanmış Alıcı rozeti ile yayınlandı. Teşekkürler!"
            : "Değerlendirmeniz yayınlandı. Teşekkürler!";

        return Redirect($"/Urun/{slug}#reviews");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NotifyStock(int productId, string slug, string email, string preferredSize = "M")
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null || string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            TempData["StockNotifyError"] = "Lütfen geçerli bir e-posta adresi girin.";
            return Redirect($"/Urun/{slug}#stock-notify");
        }

        _db.StockNotifications.Add(new StockNotification
        {
            ProductId = product.Id,
            ProductName = product.Name,
            Email = email.Trim().ToLowerInvariant(),
            PreferredSize = string.IsNullOrWhiteSpace(preferredSize) ? "M" : preferredSize.ToUpperInvariant(),
            RequestedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["StockNotifySuccess"] = $"Kaydınız alındı! {product.Name} ({preferredSize}) stoğa girdiğinde {email.Trim()} adresine haber vereceğiz.";
        return Redirect($"/Urun/{slug}#stock-notify");
    }
}
