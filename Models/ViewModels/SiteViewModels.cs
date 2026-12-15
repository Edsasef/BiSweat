using System.ComponentModel.DataAnnotations;
using BiSweat.Models;

namespace BiSweat.Models.ViewModels;

public class HomeViewModel
{
    public List<Product> FeaturedProducts { get; set; } = new();
    public List<Product> NewArrivals { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
}

public class ShopFilterViewModel
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public string? Color { get; set; }
    public string? Size { get; set; }
    public string? Fit { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool InStockOnly { get; set; }
    public string Sort { get; set; } = "featured";

    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public List<(string Name, string Hex)> AvailableColors { get; set; } = new();
    public List<string> AvailableSizes { get; set; } = new() { "XS", "S", "M", "L", "XL", "XXL" };
    public List<string> AvailableFits { get; set; } = new();
    public int TotalCount { get; set; }

    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(Search) ||
        !string.IsNullOrWhiteSpace(Category) ||
        !string.IsNullOrWhiteSpace(Color) ||
        !string.IsNullOrWhiteSpace(Size) ||
        !string.IsNullOrWhiteSpace(Fit) ||
        MinPrice.HasValue ||
        MaxPrice.HasValue ||
        InStockOnly;
}

public class ProductDetailViewModel
{
    public Product Product { get; set; } = null!;
    public List<Product> RelatedProducts { get; set; } = new();
    public List<ProductReview> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public bool IsWishlisted { get; set; }
}

public class CartItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSlug { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public string SelectedSize { get; set; } = "M";
    public string? CustomSummary { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}

public class CartViewModel
{
    public List<CartItem> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public string? AppliedCouponCode { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal FreeShippingThreshold { get; set; } = 2500m;
    public decimal Total => Math.Max(0m, Subtotal - DiscountAmount + ShippingCost);
    public decimal RemainingForFreeShipping => Math.Max(0, FreeShippingThreshold - Math.Max(0, Subtotal - DiscountAmount));
    public int TotalQuantity => Items.Sum(i => i.Quantity);
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(120)]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string CustomerEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(32)]
    public string CustomerPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "İl zorunludur.")]
    [StringLength(60)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "İlçe zorunludur.")]
    [StringLength(60)]
    public string District { get; set; } = string.Empty;

    [Required(ErrorMessage = "Teslimat adresi zorunludur.")]
    [StringLength(300)]
    public string ShippingAddress { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Notes { get; set; }

    public CartViewModel Cart { get; set; } = new();
}

public class AdminLoginViewModel
{
    [Required(ErrorMessage = "E-posta gereklidir.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre gereklidir.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class AdminDashboardViewModel
{
    public string Range { get; set; } = "all";
    public int TotalProducts { get; set; }
    public int ActiveProducts { get; set; }
    public int TotalStockUnits { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal AverageOrderValue { get; set; }
    public int TotalSubscribers { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalReviews { get; set; }
    public int ActiveCoupons { get; set; }
    public int PendingBankApps { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
    public List<Product> LowStockProducts { get; set; } = new();
    public List<AdminActivityLog> RecentLogs { get; set; } = new();
    public List<string> CategoryChartLabels { get; set; } = new();
    public List<int> CategoryChartCounts { get; set; } = new();
    public List<string> TopProductLabels { get; set; } = new();
    public List<int> TopProductSales { get; set; } = new();
    public List<string> RevenueLabels { get; set; } = new();
    public List<decimal> RevenueValues { get; set; } = new();
    public List<string> OrderStatusLabels { get; set; } = new();
    public List<int> OrderStatusCounts { get; set; } = new();
}

public class AdminCustomerDetailViewModel
{
    public CustomerUser Customer { get; set; } = null!;
    public List<Order> Orders { get; set; } = new();
    public List<Product> WishlistProducts { get; set; } = new();
    public List<ProductReview> Reviews { get; set; } = new();
    public decimal TotalSpent { get; set; }
    public int TotalItemsBought { get; set; }
}

public class AdminProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [StringLength(140)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "SKU kodu zorunludur.")]
    [StringLength(32)]
    public string Sku { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Kısa açıklama zorunludur.")]
    [StringLength(240)]
    public string ShortDescription { get; set; } = string.Empty;

    [Required(ErrorMessage = "Detaylı açıklama zorunludur.")]
    public string Description { get; set; } = string.Empty;

    [Range(1, 999999, ErrorMessage = "Geçerli bir fiyat girin.")]
    public decimal Price { get; set; }

    public decimal? OriginalPrice { get; set; }

    [Required(ErrorMessage = "Renk adı zorunludur.")]
    [StringLength(40)]
    public string ColorName { get; set; } = "Karbon Siyah";

    [Required]
    [StringLength(16)]
    public string ColorHex { get; set; } = "#16181A";

    [Required]
    [StringLength(40)]
    public string FitType { get; set; } = "Oversize";

    [Range(150, 700)]
    public int FabricWeightGsm { get; set; } = 420;

    [StringLength(140)]
    public string FabricComposition { get; set; } = "%100 Organik 3 İplik Şardonlu Pamuk";

    [Required]
    [StringLength(60)]
    public string AvailableSizes { get; set; } = "XS,S,M,L,XL,XXL";

    [Range(0, 100000)]
    public int StockQuantity { get; set; } = 25;

    public string ImageUrl { get; set; } = "/images/products/prod-carbon-hoodie.png";

    public IFormFile? ImageFile { get; set; }

    [StringLength(32)]
    public string? BadgeText { get; set; }

    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;

    public List<Category> Categories { get; set; } = new();
    public List<string> AvailableImages { get; set; } = new();
}

public class CustomerLoginViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = true;
    public string? ReturnUrl { get; set; }
}

public class CustomerRegisterViewModel
{
    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(140)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    [StringLength(32)]
    public string? Phone { get; set; }

    [StringLength(60)]
    public string? City { get; set; }

    [StringLength(60)]
    public string? District { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }
}

public class CustomerProfileViewModel
{
    public CustomerUser Customer { get; set; } = null!;
    public List<Order> Orders { get; set; } = new();
}

public class PendingCheckoutData
{
    public string TransactionId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class PaymentPortalViewModel
{
    public string TransactionId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kart üzerindeki ad soyad zorunludur.")]
    [StringLength(120)]
    public string CardHolderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kart numarası zorunludur.")]
    [StringLength(24, MinimumLength = 16, ErrorMessage = "Geçerli bir 16 haneli kart numarası girin.")]
    public string CardNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Son kullanma tarihi zorunludur.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])\s?/\s?\d{2}$", ErrorMessage = "AA/YY formatında girin (örn: 08/29).")]
    public string ExpiryDate { get; set; } = string.Empty;

    [Required(ErrorMessage = "CVV güvenlik kodu zorunludur.")]
    [RegularExpression(@"^\d{3,4}$", ErrorMessage = "3 veya 4 haneli CVV girin.")]
    public string Cvv { get; set; } = string.Empty;

    public int Installments { get; set; } = 1;

    public PendingCheckoutData Delivery { get; set; } = new();
    public CartViewModel Cart { get; set; } = new();
}
