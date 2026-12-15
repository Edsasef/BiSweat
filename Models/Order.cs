using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BiSweat.Models;

public class Order
{
    public int Id { get; set; }

    [Required]
    [StringLength(24)]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(140)]
    public string CustomerEmail { get; set; } = string.Empty;

    [Required]
    [StringLength(32)]
    public string CustomerPhone { get; set; } = string.Empty;

    [Required]
    [StringLength(300)]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string City { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string District { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Notes { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Subtotal { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal DiscountAmount { get; set; }

    [StringLength(32)]
    public string? CouponCode { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal ShippingCost { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; }

    [Required]
    [StringLength(32)]
    public string Status { get; set; } = "Hazırlanıyor";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int ProductId { get; set; }

    [Required]
    [StringLength(140)]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(300)]
    public string ProductImageUrl { get; set; } = string.Empty;

    [Required]
    [StringLength(16)]
    public string SelectedSize { get; set; } = "M";

    [Column(TypeName = "decimal(10,2)")]
    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    [NotMapped]
    public decimal LineTotal => UnitPrice * Quantity;
}
