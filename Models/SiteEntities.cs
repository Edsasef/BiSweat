using System.ComponentModel.DataAnnotations;

namespace BiSweat.Models;

public class NewsletterSubscriber
{
    public int Id { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(160)]
    public string Email { get; set; } = string.Empty;

    public DateTime SubscribedAt { get; set; } = DateTime.UtcNow;
}

public class AdminUser
{
    public int Id { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(140)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(40)]
    public string Role { get; set; } = "Admin";
}

public class CustomerUser
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(140)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [StringLength(32)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(60)]
    public string City { get; set; } = string.Empty;

    [StringLength(60)]
    public string District { get; set; } = string.Empty;

    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BankApplication
{
    public int Id { get; set; }

    [Required]
    [StringLength(28)]
    public string ApplicationNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string ProductType { get; set; } = string.Empty; // İhtiyaç Kredisi, Kredi Kartı, Vadeli Mevduat, Esnek Hesap, Sigorta

    [Required]
    [StringLength(120)]
    public string ApplicantName { get; set; } = string.Empty;

    public decimal RequestedAmount { get; set; }

    public int TermMonths { get; set; }

    public decimal MonthlyInstallment { get; set; }

    [StringLength(240)]
    public string Summary { get; set; } = string.Empty;

    [Required]
    [StringLength(32)]
    public string Status { get; set; } = "Ön Onaylı";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
