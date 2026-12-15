using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BiSweat.Models;

public class Coupon
{
    public int Id { get; set; }

    [Required]
    [StringLength(32)]
    public string Code { get; set; } = string.Empty;

    [StringLength(160)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(16)]
    public string DiscountType { get; set; } = "Percent"; // Percent or Fixed

    [Column(TypeName = "decimal(10,2)")]
    public decimal DiscountValue { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal MinOrderAmount { get; set; }

    public int MaxUses { get; set; } = 500;
    public int UsedCount { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public decimal CalculateDiscount(decimal subtotal)
    {
        if (!IsActive || subtotal < MinOrderAmount) return 0m;
        if (ExpiresAt.HasValue && DateTime.UtcNow > ExpiresAt.Value) return 0m;
        if (MaxUses > 0 && UsedCount >= MaxUses) return 0m;

        var raw = DiscountType.Equals("Fixed", StringComparison.OrdinalIgnoreCase)
            ? DiscountValue
            : Math.Round(subtotal * (DiscountValue / 100m), 2);

        return Math.Min(subtotal, Math.Max(0m, raw));
    }
}

public class WishlistItem
{
    public int Id { get; set; }
    public int CustomerUserId { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ProductReview
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Required]
    [StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(140)]
    public string CustomerEmail { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    [StringLength(32)]
    public string FitFeedback { get; set; } = "Tam Kalıp"; // Dar, Tam Kalıp, Bol

    [Required]
    [StringLength(800)]
    public string Comment { get; set; } = string.Empty;

    public bool IsVerifiedBuyer { get; set; }
    public bool IsApproved { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class StockNotification
{
    public int Id { get; set; }
    public int ProductId { get; set; }

    [Required]
    [StringLength(140)]
    public string ProductName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [StringLength(16)]
    public string PreferredSize { get; set; } = "M";

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
}
