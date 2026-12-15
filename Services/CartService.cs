using System.Text.Json;
using BiSweat.Data;
using BiSweat.Models;
using BiSweat.Models.ViewModels;

namespace BiSweat.Services;

public class CartService
{
    private const string CartSessionKey = "BiSweat_Cart_V1";
    private const string CouponSessionKey = "BiSweat_Coupon_V1";
    public const decimal FreeShippingThreshold = 2500m;
    public const decimal StandardShippingFee = 119m;

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AppDbContext _db;
    private readonly SiteSettingsService _settingsService;

    public CartService(IHttpContextAccessor httpContextAccessor, AppDbContext db, SiteSettingsService settingsService)
    {
        _httpContextAccessor = httpContextAccessor;
        _db = db;
        _settingsService = settingsService;
    }

    private ISession Session => _httpContextAccessor.HttpContext!.Session;

    public List<CartItem> GetItems()
    {
        var json = Session.GetString(CartSessionKey);
        if (string.IsNullOrEmpty(json))
            return new List<CartItem>();

        return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
    }

    private void SaveItems(List<CartItem> items)
    {
        Session.SetString(CartSessionKey, JsonSerializer.Serialize(items));
    }

    public string? GetAppliedCouponCode()
    {
        return Session.GetString(CouponSessionKey);
    }

    public void SetAppliedCouponCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            Session.Remove(CouponSessionKey);
        else
            Session.SetString(CouponSessionKey, code.Trim().ToUpperInvariant());
    }

    public CartViewModel GetCart()
    {
        var items = GetItems();
        var subtotal = items.Sum(i => i.LineTotal);

        string? appliedCode = GetAppliedCouponCode();
        decimal discount = 0m;

        if (!string.IsNullOrWhiteSpace(appliedCode) && subtotal > 0)
        {
            var coupon = _db.Coupons.FirstOrDefault(c => c.Code == appliedCode);
            if (coupon != null)
            {
                discount = coupon.CalculateDiscount(subtotal);
                if (discount <= 0)
                    appliedCode = null;
            }
            else
            {
                appliedCode = null;
            }
        }
        else
        {
            appliedCode = null;
        }

        var settings = _settingsService.GetSettings();
        var threshold = settings.FreeShippingThreshold;
        var stdFee = settings.StandardShippingFee;
        var netAfterDiscount = Math.Max(0m, subtotal - discount);
        var shipping = items.Count == 0 ? 0m : (netAfterDiscount >= threshold ? 0m : stdFee);

        return new CartViewModel
        {
            Items = items,
            Subtotal = subtotal,
            AppliedCouponCode = appliedCode,
            DiscountAmount = discount,
            ShippingCost = shipping,
            FreeShippingThreshold = threshold
        };
    }

    public void AddItem(Product product, string size, int quantity = 1)
    {
        if (quantity < 1) quantity = 1;
        var items = GetItems();
        var existing = items.FirstOrDefault(i => i.ProductId == product.Id && string.IsNullOrEmpty(i.CustomSummary) && i.SelectedSize.Equals(size, StringComparison.OrdinalIgnoreCase));

        if (existing != null)
        {
            existing.Quantity = Math.Min(existing.Quantity + quantity, Math.Max(1, product.StockQuantity));
        }
        else
        {
            items.Add(new CartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ProductSlug = product.Slug,
                ImageUrl = product.ImageUrl,
                ColorName = product.ColorName,
                SelectedSize = size.ToUpperInvariant(),
                UnitPrice = product.Price,
                Quantity = Math.Min(quantity, Math.Max(1, product.StockQuantity))
            });
        }

        SaveItems(items);
    }

    public void AddCustomItem(string name, string colorName, string size, decimal price, string imageUrl, string customSummary)
    {
        var items = GetItems();
        items.Add(new CartItem
        {
            ProductId = -Random.Shared.Next(1000, 999999),
            ProductName = name,
            ProductSlug = string.Empty,
            ImageUrl = imageUrl,
            ColorName = colorName,
            SelectedSize = size.ToUpperInvariant(),
            CustomSummary = customSummary,
            UnitPrice = price,
            Quantity = 1
        });
        SaveItems(items);
    }

    public void UpdateQuantity(int productId, string size, int quantity)
    {
        var items = GetItems();
        var item = items.FirstOrDefault(i => i.ProductId == productId && i.SelectedSize.Equals(size, StringComparison.OrdinalIgnoreCase));
        if (item == null) return;

        if (quantity <= 0)
            items.Remove(item);
        else
            item.Quantity = Math.Min(quantity, 20);

        SaveItems(items);
    }

    public void RemoveItem(int productId, string size)
    {
        var items = GetItems();
        items.RemoveAll(i => i.ProductId == productId && i.SelectedSize.Equals(size, StringComparison.OrdinalIgnoreCase));
        SaveItems(items);
    }

    public void Clear()
    {
        Session.Remove(CartSessionKey);
        Session.Remove(CouponSessionKey);
    }

    public int GetTotalCount()
    {
        return GetItems().Sum(i => i.Quantity);
    }
}
