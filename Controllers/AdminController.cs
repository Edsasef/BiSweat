using System.Security.Claims;
using BiSweat.Data;
using BiSweat.Models;
using BiSweat.Models.ViewModels;
using BiSweat.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Controllers;

[Authorize(AuthenticationSchemes = "AdminCookie")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly SiteSettingsService _settings;

    private static readonly string[] AllowedOrderStatuses =
    {
        "Beklemede", "Hazırlanıyor", "Kargoda", "Teslim Edildi", "İptal"
    };

    private static readonly string[] AllowedBankStatuses =
    {
        "Onaylandı", "İnceleniyor", "Reddedildi", "İptal"
    };

    public AdminController(AppDbContext db, IWebHostEnvironment env, SiteSettingsService settings)
    {
        _db = db;
        _env = env;
        _settings = settings;
    }

    private string CurrentAdminEmail =>
        User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "admin@bisweat.com";

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        var adminAuth = await HttpContext.AuthenticateAsync("AdminCookie");
        if (adminAuth.Succeeded)
            return RedirectToAction(nameof(Index));

        return View(new AdminLoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();
        var admin = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Email.ToLower() == email);

        if (admin == null || !PasswordService.VerifyPassword(model.Password, admin.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.Id.ToString()),
            new(ClaimTypes.Name, admin.FullName),
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.Role, admin.Role)
        };

        var identity = new ClaimsIdentity(claims, "AdminCookie");
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync("AdminCookie", principal, new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        });

        await _settings.LogActivityAsync(admin.Email, "Oturum", "Admin Panel", "Yönetici oturumu açıldı.");

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("AdminCookie");
        return RedirectToAction("Index", "Home");
    }

    public async Task<IActionResult> Index(string? range = "all")
    {
        var vm = await BuildDashboardAsync(range);
        return View(vm);
    }

    public async Task<IActionResult> ExecutiveReport(string? range = "all")
    {
        var vm = await BuildDashboardAsync(range);
        return View(vm);
    }

    private async Task<AdminDashboardViewModel> BuildDashboardAsync(string? range)
    {
        var normalizedRange = range is "7d" or "30d" ? range : "all";
        DateTime? cutoff = normalizedRange switch
        {
            "7d" => DateTime.UtcNow.AddDays(-7),
            "30d" => DateTime.UtcNow.AddDays(-30),
            _ => null
        };

        var products = await _db.Products.Include(p => p.Category).ToListAsync();
        var allOrders = await _db.Orders.Include(o => o.Items).OrderByDescending(o => o.CreatedAt).ToListAsync();
        var filteredOrders = cutoff.HasValue ? allOrders.Where(o => o.CreatedAt >= cutoff.Value).ToList() : allOrders;

        var subscriberCount = await _db.NewsletterSubscribers.CountAsync();
        var customerCount = await _db.CustomerUsers.CountAsync();
        var reviewCount = await _db.ProductReviews.CountAsync();
        var activeCouponCount = await _db.Coupons.CountAsync(c => c.IsActive);
        var pendingBankApps = await _db.BankApplications.CountAsync(b => b.Status == "İnceleniyor" || b.Status == "Ön Onaylı");
        var recentLogs = await _db.AdminActivityLogs.OrderByDescending(l => l.CreatedAt).Take(8).ToListAsync();

        var catGroups = products
            .GroupBy(p => p.Category?.Name ?? "Diğer")
            .OrderByDescending(g => g.Count())
            .ToList();

        var activeOrders = filteredOrders.Where(o => o.Status != "İptal").ToList();
        var topProducts = activeOrders
            .SelectMany(o => o.Items)
            .GroupBy(i => i.ProductName)
            .Select(g => new { Name = g.Key, Qty = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Qty)
            .Take(5)
            .ToList();

        var revByDay = activeOrders
            .GroupBy(o => o.CreatedAt.ToLocalTime().Date)
            .OrderBy(g => g.Key)
            .TakeLast(10)
            .ToList();

        var statusOrder = new[] { "Beklemede", "Hazırlanıyor", "Kargoda", "Teslim Edildi", "İptal" };
        var statusCounts = statusOrder.Select(st => filteredOrders.Count(o => o.Status == st)).ToList();

        var totalRevenue = activeOrders.Sum(o => o.TotalAmount);
        var avgOrder = activeOrders.Count > 0 ? totalRevenue / activeOrders.Count : 0m;

        return new AdminDashboardViewModel
        {
            Range = normalizedRange,
            TotalProducts = products.Count,
            ActiveProducts = products.Count(p => p.IsActive),
            TotalStockUnits = products.Sum(p => p.StockQuantity),
            TotalOrders = filteredOrders.Count,
            PendingOrders = filteredOrders.Count(o => o.Status is "Beklemede" or "Hazırlanıyor"),
            TotalRevenue = totalRevenue,
            AverageOrderValue = avgOrder,
            TotalSubscribers = subscriberCount,
            TotalCustomers = customerCount,
            TotalReviews = reviewCount,
            ActiveCoupons = activeCouponCount,
            PendingBankApps = pendingBankApps,
            RecentOrders = filteredOrders.Take(6).ToList(),
            LowStockProducts = products.Where(p => p.StockQuantity <= 10).OrderBy(p => p.StockQuantity).Take(6).ToList(),
            RecentLogs = recentLogs,
            CategoryChartLabels = catGroups.Select(g => g.Key).ToList(),
            CategoryChartCounts = catGroups.Select(g => g.Count()).ToList(),
            TopProductLabels = topProducts.Select(x => x.Name.Length > 28 ? x.Name[..28] + "…" : x.Name).ToList(),
            TopProductSales = topProducts.Select(x => x.Qty).ToList(),
            RevenueLabels = revByDay.Select(g => g.Key.ToString("dd MMM")).ToList(),
            RevenueValues = revByDay.Select(g => g.Sum(o => o.TotalAmount)).ToList(),
            OrderStatusLabels = statusOrder.ToList(),
            OrderStatusCounts = statusCounts
        };
    }

    public async Task<IActionResult> Products(string? q = null, int? categoryId = null)
    {
        var query = _db.Products.Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p => p.Name.Contains(term) || p.Sku.Contains(term) || p.ColorName.Contains(term));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        ViewBag.Query = q;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = await _db.Categories.OrderBy(c => c.SortOrder).ToListAsync();

        var list = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> CreateProduct()
    {
        var vm = new AdminProductFormViewModel
        {
            Categories = await _db.Categories.OrderBy(c => c.SortOrder).ToListAsync(),
            AvailableImages = GetAvailableProductImages(),
            Sku = $"BSW-SW-{await _db.Products.CountAsync() + 101}"
        };
        return View("ProductForm", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(AdminProductFormViewModel model)
    {
        model.Categories = await _db.Categories.OrderBy(c => c.SortOrder).ToListAsync();
        model.AvailableImages = GetAvailableProductImages();

        if (!ModelState.IsValid)
            return View("ProductForm", model);

        var imageUrl = await HandleImageUploadAsync(model.ImageFile, model.ImageUrl);
        var baseSlug = SlugHelper.ToSlug(model.Name);
        var slug = baseSlug;
        int suffix = 2;
        while (await _db.Products.AnyAsync(p => p.Slug == slug))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var product = new Product
        {
            Name = model.Name.Trim(),
            Slug = slug,
            Sku = model.Sku.Trim().ToUpperInvariant(),
            CategoryId = model.CategoryId,
            ShortDescription = model.ShortDescription.Trim(),
            Description = model.Description.Trim(),
            Price = model.Price,
            OriginalPrice = model.OriginalPrice,
            ColorName = model.ColorName.Trim(),
            ColorHex = model.ColorHex.Trim(),
            FitType = model.FitType.Trim(),
            FabricWeightGsm = model.FabricWeightGsm,
            FabricComposition = model.FabricComposition.Trim(),
            AvailableSizes = model.AvailableSizes.Trim().ToUpperInvariant(),
            StockQuantity = model.StockQuantity,
            ImageUrl = imageUrl,
            BadgeText = string.IsNullOrWhiteSpace(model.BadgeText) ? null : model.BadgeText.Trim(),
            IsFeatured = model.IsFeatured,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        await _settings.LogActivityAsync(CurrentAdminEmail, "Ürün", product.Sku, $"Yeni ürün eklendi: {product.Name} ({product.Price:N0} ₺, Stok: {product.StockQuantity}).");

        TempData["AdminMessage"] = $"\"{product.Name}\" başarıyla eklendi.";
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();

        var vm = new AdminProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Sku = product.Sku,
            CategoryId = product.CategoryId,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            Price = product.Price,
            OriginalPrice = product.OriginalPrice,
            ColorName = product.ColorName,
            ColorHex = product.ColorHex,
            FitType = product.FitType,
            FabricWeightGsm = product.FabricWeightGsm,
            FabricComposition = product.FabricComposition,
            AvailableSizes = product.AvailableSizes,
            StockQuantity = product.StockQuantity,
            ImageUrl = product.ImageUrl,
            BadgeText = product.BadgeText,
            IsFeatured = product.IsFeatured,
            IsActive = product.IsActive,
            Categories = await _db.Categories.OrderBy(c => c.SortOrder).ToListAsync(),
            AvailableImages = GetAvailableProductImages()
        };

        return View("ProductForm", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(AdminProductFormViewModel model)
    {
        model.Categories = await _db.Categories.OrderBy(c => c.SortOrder).ToListAsync();
        model.AvailableImages = GetAvailableProductImages();

        if (!ModelState.IsValid)
            return View("ProductForm", model);

        var product = await _db.Products.FindAsync(model.Id);
        if (product == null) return NotFound();

        product.Name = model.Name.Trim();
        product.Sku = model.Sku.Trim().ToUpperInvariant();
        product.CategoryId = model.CategoryId;
        product.ShortDescription = model.ShortDescription.Trim();
        product.Description = model.Description.Trim();
        product.Price = model.Price;
        product.OriginalPrice = model.OriginalPrice;
        product.ColorName = model.ColorName.Trim();
        product.ColorHex = model.ColorHex.Trim();
        product.FitType = model.FitType.Trim();
        product.FabricWeightGsm = model.FabricWeightGsm;
        product.FabricComposition = model.FabricComposition.Trim();
        product.AvailableSizes = model.AvailableSizes.Trim().ToUpperInvariant();
        product.StockQuantity = model.StockQuantity;
        product.ImageUrl = await HandleImageUploadAsync(model.ImageFile, model.ImageUrl);
        product.BadgeText = string.IsNullOrWhiteSpace(model.BadgeText) ? null : model.BadgeText.Trim();
        product.IsFeatured = model.IsFeatured;
        product.IsActive = model.IsActive;

        await _db.SaveChangesAsync();
        await _settings.LogActivityAsync(CurrentAdminEmail, "Ürün", product.Sku, $"Ürün güncellendi: {product.Name} ({product.Price:N0} ₺, Stok: {product.StockQuantity}).");

        TempData["AdminMessage"] = $"\"{product.Name}\" güncellendi.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleProductActive(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product != null)
        {
            product.IsActive = !product.IsActive;
            await _db.SaveChangesAsync();
            TempData["AdminMessage"] = $"\"{product.Name}\" durumu {(product.IsActive ? "Aktif" : "Pasif")} olarak güncellendi.";
        }
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickUpdateProduct(int id, decimal price, int stockQuantity)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();

        var oldPrice = product.Price;
        var oldStock = product.StockQuantity;

        product.Price = Math.Max(1m, Math.Round(price, 0));
        product.StockQuantity = Math.Max(0, stockQuantity);
        await _db.SaveChangesAsync();

        await _settings.LogActivityAsync(CurrentAdminEmail, "Stok/Fiyat", product.Sku,
            $"Hızlı güncelleme: {oldPrice:N0} ₺ → {product.Price:N0} ₺, Stok {oldStock} → {product.StockQuantity}.");

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return Json(new { success = true, price = product.Price, stock = product.StockQuantity, message = $"{product.Sku} kaydedildi." });
        }

        TempData["AdminMessage"] = $"\"{product.Name}\" hızlı güncellendi (Fiyat: {product.Price:N0} ₺, Stok: {product.StockQuantity}).";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkRestockLow(int threshold = 5, int addAmount = 20)
    {
        addAmount = Math.Clamp(addAmount, 1, 500);
        var lowProducts = await _db.Products.Where(p => p.IsActive && p.StockQuantity <= threshold).ToListAsync();
        foreach (var p in lowProducts)
        {
            p.StockQuantity += addAmount;
        }
        await _db.SaveChangesAsync();

        await _settings.LogActivityAsync(CurrentAdminEmail, "Toplu İşlem", "Kritik Stok",
            $"{lowProducts.Count} kritik stoklu ürüne +{addAmount} adet stok eklendi.");

        TempData["AdminMessage"] = lowProducts.Count > 0
            ? $"{lowProducts.Count} kritik stoklu ürüne +{addAmount} adet stok eklendi."
            : $"Stoku {threshold} ve altında aktif ürün bulunmadı.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkCategoryDiscount(int? categoryId, decimal discountPercent, bool clearDiscount = false)
    {
        var query = _db.Products.AsQueryable();
        string scopeLabel = "Tüm Ürünler";
        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
            var cat = await _db.Categories.FindAsync(categoryId.Value);
            scopeLabel = cat?.Name ?? "Seçili Kategori";
        }

        var items = await query.ToListAsync();
        if (clearDiscount)
        {
            int restored = 0;
            foreach (var p in items.Where(x => x.OriginalPrice.HasValue && x.OriginalPrice.Value > x.Price))
            {
                p.Price = p.OriginalPrice!.Value;
                p.OriginalPrice = null;
                restored++;
            }
            await _db.SaveChangesAsync();
            await _settings.LogActivityAsync(CurrentAdminEmail, "Toplu İşlem", scopeLabel,
                $"{restored} üründe sezon indirimi kaldırıldı ve liste fiyatına dönüldü.");
            TempData["AdminMessage"] = $"{scopeLabel} kapsamında {restored} ürün liste fiyatına döndürüldü.";
            return RedirectToAction(nameof(Products));
        }

        discountPercent = Math.Clamp(discountPercent, 1m, 70m);
        foreach (var p in items)
        {
            var basePrice = p.OriginalPrice ?? p.Price;
            p.OriginalPrice = basePrice;
            p.Price = Math.Max(99m, Math.Round(basePrice * (1m - discountPercent / 100m), 0));
        }
        await _db.SaveChangesAsync();

        await _settings.LogActivityAsync(CurrentAdminEmail, "Toplu İşlem", scopeLabel,
            $"{items.Count} ürüne %{discountPercent:0} sezon indirimi uygulandı.");
        TempData["AdminMessage"] = $"{scopeLabel} ({items.Count} ürün) için %{discountPercent:0} indirim uygulandı.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product != null)
        {
            var sku = product.Sku;
            var name = product.Name;
            _db.Products.Remove(product);
            await _db.SaveChangesAsync();
            await _settings.LogActivityAsync(CurrentAdminEmail, "Ürün", sku, $"Ürün silindi: {name}.");
            TempData["AdminMessage"] = $"\"{name}\" silindi.";
        }
        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Orders(string? status = null)
    {
        var query = _db.Orders.Include(o => o.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.Status == status);

        ViewBag.SelectedStatus = status;
        ViewBag.Statuses = AllowedOrderStatuses;

        var list = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> OrderDetail(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();
        ViewBag.Statuses = AllowedOrderStatuses;
        return View(order);
    }

    public async Task<IActionResult> OrderInvoice(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();
        return View(order);
    }

    public async Task<IActionResult> ShippingLabel(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int id, string status, string? returnTo = null)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order != null && AllowedOrderStatuses.Contains(status))
        {
            var wasCanceled = order.Status == "İptal";
            var isNowCanceled = status == "İptal";

            if (!wasCanceled && isNowCanceled)
            {
                foreach (var item in order.Items)
                {
                    var product = await _db.Products.FindAsync(item.ProductId);
                    if (product != null)
                        product.StockQuantity += item.Quantity;
                }
            }
            else if (wasCanceled && !isNowCanceled)
            {
                foreach (var item in order.Items)
                {
                    var product = await _db.Products.FindAsync(item.ProductId);
                    if (product != null)
                        product.StockQuantity = Math.Max(0, product.StockQuantity - item.Quantity);
                }
            }

            var oldStatus = order.Status;
            order.Status = status;
            await _db.SaveChangesAsync();
            await _settings.LogActivityAsync(CurrentAdminEmail, "Sipariş", order.OrderNumber,
                $"Durum değiştirildi: {oldStatus} → {status}.");
            TempData["AdminMessage"] = $"{order.OrderNumber} sipariş durumu \"{status}\" olarak güncellendi.";
        }

        if (returnTo == "detail")
            return RedirectToAction(nameof(OrderDetail), new { id });

        return RedirectToAction(nameof(Orders));
    }

    public async Task<IActionResult> Categories()
    {
        var categories = await _db.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
        return View(categories);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(string name, string? description)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            var slug = SlugHelper.ToSlug(name);
            if (!await _db.Categories.AnyAsync(c => c.Slug == slug))
            {
                var nextOrder = (await _db.Categories.MaxAsync(c => (int?)c.SortOrder) ?? 0) + 1;
                _db.Categories.Add(new Category
                {
                    Name = name.Trim(),
                    Slug = slug,
                    Description = description?.Trim() ?? string.Empty,
                    SortOrder = nextOrder
                });
                await _db.SaveChangesAsync();
                TempData["AdminMessage"] = $"\"{name}\" kategorisi eklendi.";
            }
            else
            {
                TempData["AdminError"] = "Bu isimde bir kategori zaten mevcut.";
            }
        }
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
        if (category != null)
        {
            if (category.Products.Any())
            {
                TempData["AdminError"] = $"\"{category.Name}\" kategorisinde ürün bulunduğu için silinemez.";
            }
            else
            {
                _db.Categories.Remove(category);
                await _db.SaveChangesAsync();
                TempData["AdminMessage"] = $"\"{category.Name}\" kategorisi silindi.";
            }
        }
        return RedirectToAction(nameof(Categories));
    }

    public async Task<IActionResult> Subscribers()
    {
        var list = await _db.NewsletterSubscribers
            .OrderByDescending(s => s.SubscribedAt)
            .ToListAsync();
        ViewBag.StockNotifications = await _db.StockNotifications
            .OrderByDescending(s => s.RequestedAt)
            .ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Coupons()
    {
        var list = await _db.Coupons.OrderByDescending(c => c.CreatedAt).ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCoupon(string code, string? description, string discountType, decimal discountValue, decimal minOrderAmount, int maxUses = 500)
    {
        if (string.IsNullOrWhiteSpace(code) || discountValue <= 0)
        {
            TempData["AdminError"] = "Kupon kodu ve indirim değeri zorunludur.";
            return RedirectToAction(nameof(Coupons));
        }

        var normalized = code.Trim().ToUpperInvariant();
        if (await _db.Coupons.AnyAsync(c => c.Code == normalized))
        {
            TempData["AdminError"] = $"\"{normalized}\" kodu zaten tanımlı.";
            return RedirectToAction(nameof(Coupons));
        }

        _db.Coupons.Add(new Coupon
        {
            Code = normalized,
            Description = description?.Trim() ?? string.Empty,
            DiscountType = discountType == "Fixed" ? "Fixed" : "Percent",
            DiscountValue = discountValue,
            MinOrderAmount = Math.Max(0, minOrderAmount),
            MaxUses = Math.Max(1, maxUses),
            ExpiresAt = DateTime.UtcNow.AddMonths(6),
            IsActive = true
        });
        await _db.SaveChangesAsync();
        await _settings.LogActivityAsync(CurrentAdminEmail, "Kupon", normalized,
            $"Yeni kupon oluşturuldu ({(discountType == "Fixed" ? $"{discountValue:N0} ₺" : $"%{discountValue:0}")}).");
        TempData["AdminMessage"] = $"{normalized} kuponu oluşturuldu.";
        return RedirectToAction(nameof(Coupons));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCoupon(int id)
    {
        var c = await _db.Coupons.FindAsync(id);
        if (c != null)
        {
            c.IsActive = !c.IsActive;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Coupons));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCoupon(int id)
    {
        var c = await _db.Coupons.FindAsync(id);
        if (c != null)
        {
            _db.Coupons.Remove(c);
            await _db.SaveChangesAsync();
            TempData["AdminMessage"] = $"{c.Code} kuponu silindi.";
        }
        return RedirectToAction(nameof(Coupons));
    }

    public async Task<IActionResult> Reviews()
    {
        var list = await _db.ProductReviews
            .Include(r => r.Product)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleReview(int id)
    {
        var r = await _db.ProductReviews.FindAsync(id);
        if (r != null)
        {
            r.IsApproved = !r.IsApproved;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var r = await _db.ProductReviews.FindAsync(id);
        if (r != null)
        {
            _db.ProductReviews.Remove(r);
            await _db.SaveChangesAsync();
            await _settings.LogActivityAsync(CurrentAdminEmail, "Yorum", $"#{id}", $"Müşteri yorumu silindi ({r.CustomerName}).");
            TempData["AdminMessage"] = "Yorum silindi.";
        }
        return RedirectToAction(nameof(Reviews));
    }

    public async Task<IActionResult> ExportOrdersCsv()
    {
        var orders = await _db.Orders.Include(o => o.Items).OrderByDescending(o => o.CreatedAt).ToListAsync();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("SiparisNo;Musteri;Eposta;Telefon;Sehir;Ilce;UrunAdedi;Kupon;IndirimTL;ToplamTL;Durum;Tarih");
        foreach (var o in orders)
        {
            sb.AppendLine($"{o.OrderNumber};{o.CustomerName};{o.CustomerEmail};{o.CustomerPhone};{o.City};{o.District};{o.Items.Sum(i => i.Quantity)};{o.CouponCode ?? "-"};{o.DiscountAmount:0.00};{o.TotalAmount:0.00};{o.Status};{o.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}");
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"BiSweat-Siparisler-{DateTime.Now:yyyyMMdd}.csv");
    }

    public async Task<IActionResult> ExportProductsCsv()
    {
        var products = await _db.Products.Include(p => p.Category).OrderBy(p => p.Sku).ToListAsync();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("SKU;UrunAdi;Kategori;Renk;Kalip;GSM;FiyatTL;Stok;Durum");
        foreach (var p in products)
        {
            sb.AppendLine($"{p.Sku};{p.Name};{p.Category?.Name ?? "-"};{p.ColorName};{p.FitType};{p.FabricWeightGsm};{p.Price:0.00};{p.StockQuantity};{(p.IsActive ? "Aktif" : "Pasif")}");
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"BiSweat-Urunler-Stok-{DateTime.Now:yyyyMMdd}.csv");
    }

    public async Task<IActionResult> Users()
    {
        var users = await _db.CustomerUsers
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();

        var orderStats = await _db.Orders
            .Where(o => o.Status != "İptal")
            .GroupBy(o => o.CustomerEmail.ToLower())
            .Select(g => new { Email = g.Key, Count = g.Count(), Total = g.Sum(x => x.TotalAmount) })
            .ToListAsync();

        ViewBag.OrderStats = orderStats.ToDictionary(x => x.Email, x => (x.Count, x.Total));
        return View(users);
    }

    public async Task<IActionResult> UserDetail(int id)
    {
        var user = await _db.CustomerUsers.FindAsync(id);
        if (user == null) return NotFound();

        var emailLower = user.Email.ToLowerInvariant();
        var orders = await _db.Orders
            .Include(o => o.Items)
            .Where(o => o.CustomerEmail.ToLower() == emailLower)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var wishProducts = await _db.WishlistItems
            .Include(w => w.Product)
            .Where(w => w.CustomerUserId == user.Id && w.Product != null)
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => w.Product!)
            .ToListAsync();

        var reviews = await _db.ProductReviews
            .Include(r => r.Product)
            .Where(r => r.CustomerEmail.ToLower() == emailLower)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var activeOrders = orders.Where(o => o.Status != "İptal").ToList();
        var vm = new AdminCustomerDetailViewModel
        {
            Customer = user,
            Orders = orders,
            WishlistProducts = wishProducts,
            Reviews = reviews,
            TotalSpent = activeOrders.Sum(o => o.TotalAmount),
            TotalItemsBought = activeOrders.Sum(o => o.Items.Sum(i => i.Quantity))
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var current = await _settings.GetSettingsAsync();
        return View(current);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Settings(SiteSettings model, string? dropDateLocal)
    {
        if (!string.IsNullOrWhiteSpace(dropDateLocal) && DateTime.TryParse(dropDateLocal, out var parsedLocal))
        {
            model.DropTargetDateUtc = DateTime.SpecifyKind(parsedLocal, DateTimeKind.Local).ToUniversalTime();
        }
        else if (model.DropTargetDateUtc == default)
        {
            model.DropTargetDateUtc = DateTime.UtcNow.AddDays(3);
        }

        if (!ModelState.IsValid)
            return View(model);

        await _settings.SaveSettingsAsync(model);
        await _settings.LogActivityAsync(CurrentAdminEmail, "Ayarlar", "SiteSettings",
            $"Mağaza ayarları güncellendi (Ücretsiz Kargo: {model.FreeShippingThreshold:N0} ₺, Drop Bandı: {(model.DropBannerEnabled ? "Açık" : "Kapalı")}).");

        TempData["AdminMessage"] = "Mağaza ve kampanya ayarları kaydedildi. Değişiklikler sitede anında yayında.";
        return RedirectToAction(nameof(Settings));
    }

    public async Task<IActionResult> ActivityLogs(string? type = null)
    {
        var query = _db.AdminActivityLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(l => l.ActionType == type);

        ViewBag.SelectedType = type;
        ViewBag.ActionTypes = await _db.AdminActivityLogs
            .Select(l => l.ActionType)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync();

        var logs = await query.OrderByDescending(l => l.CreatedAt).Take(200).ToListAsync();
        return View(logs);
    }

    public async Task<IActionResult> BankApplications(string? status = null)
    {
        var query = _db.BankApplications.AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(b => b.Status == status);

        ViewBag.SelectedStatus = status;
        ViewBag.Statuses = AllowedBankStatuses;

        var list = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateBankApplicationStatus(int id, string status)
    {
        var app = await _db.BankApplications.FindAsync(id);
        if (app != null && AllowedBankStatuses.Contains(status))
        {
            var prev = app.Status;
            app.Status = status;
            await _db.SaveChangesAsync();
            await _settings.LogActivityAsync(CurrentAdminEmail, "Tosun Bank", app.ApplicationNumber,
                $"{app.ProductType} başvuru durumu güncellendi: {prev} → {status}.");
            TempData["AdminMessage"] = $"{app.ApplicationNumber} başvurusu \"{status}\" olarak güncellendi.";
        }
        return RedirectToAction(nameof(BankApplications));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSubscriber(int id)
    {
        var sub = await _db.NewsletterSubscribers.FindAsync(id);
        if (sub != null)
        {
            _db.NewsletterSubscribers.Remove(sub);
            await _db.SaveChangesAsync();
            TempData["AdminMessage"] = $"{sub.Email} abonelikten çıkarıldı.";
        }
        return RedirectToAction(nameof(Subscribers));
    }

    private List<string> GetAvailableProductImages()
    {
        var folder = Path.Combine(_env.WebRootPath, "images", "products");
        if (!Directory.Exists(folder))
            return new List<string>();

        return Directory.GetFiles(folder)
            .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
            .Select(f => "/images/products/" + Path.GetFileName(f))
            .OrderBy(f => f)
            .ToList();
    }

    private async Task<string> HandleImageUploadAsync(IFormFile? file, string fallbackUrl)
    {
        if (file == null || file.Length == 0)
            return string.IsNullOrWhiteSpace(fallbackUrl) ? "/images/products/prod-carbon-hoodie.jpg" : fallbackUrl;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        if (!allowed.Contains(ext))
            return fallbackUrl;

        var folder = Path.Combine(_env.WebRootPath, "images", "products");
        Directory.CreateDirectory(folder);

        var fileName = $"upload-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6]}{ext}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/images/products/{fileName}";
    }
}
