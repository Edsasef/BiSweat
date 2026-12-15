using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BiSweat.Models;

public class Product
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [StringLength(140)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(160)]
    public string Slug { get; set; } = string.Empty;

    [Required]
    [StringLength(32)]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [StringLength(240)]
    public string ShortDescription { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Column(TypeName = "decimal(10,2)")]
    [Range(1, 999999)]
    public decimal Price { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? OriginalPrice { get; set; }

    [Required]
    [StringLength(40)]
    public string ColorName { get; set; } = string.Empty;

    [Required]
    [StringLength(16)]
    public string ColorHex { get; set; } = "#111315";

    [Required]
    [StringLength(40)]
    public string FitType { get; set; } = "Oversize";

    public int FabricWeightGsm { get; set; } = 420;

    [StringLength(140)]
    public string FabricComposition { get; set; } = "%100 Organik 3 İplik Şardonlu Pamuk";

    [Required]
    [StringLength(60)]
    public string AvailableSizes { get; set; } = "XS,S,M,L,XL,XXL";

    [Range(0, 100000)]
    public int StockQuantity { get; set; }

    [Required]
    [StringLength(300)]
    public string ImageUrl { get; set; } = string.Empty;

    [StringLength(32)]
    public string? BadgeText { get; set; }

    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [NotMapped]
    public List<string> SizeList => AvailableSizes
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .ToList();

    [NotMapped]
    public bool HasDiscount => OriginalPrice.HasValue && OriginalPrice.Value > Price;

    [NotMapped]
    public int DiscountPercent => HasDiscount
        ? (int)Math.Round((1 - (Price / OriginalPrice!.Value)) * 100)
        : 0;
}
