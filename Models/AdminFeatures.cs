using System.ComponentModel.DataAnnotations;

namespace BiSweat.Models;

public class SiteSettings
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Duyuru metni zorunludur.")]
    [StringLength(180)]
    public string AnnouncementText { get; set; } = "2.500 TL üzeri siparişlerde ücretsiz hızlı kargo";

    [StringLength(140)]
    public string AnnouncementSubtext { get; set; } = "420 GSM 3 İplik Ağır Pamuk Koleksiyonu";

    [Range(0, 100000)]
    public decimal FreeShippingThreshold { get; set; } = 2500m;

    [Range(0, 5000)]
    public decimal StandardShippingFee { get; set; } = 119m;

    public bool DropBannerEnabled { get; set; } = true;

    [StringLength(120)]
    public string DropTitle { get; set; } = "BiSweat × Beşiktaş 1903 Sınırlı Seri Drop";

    [StringLength(220)]
    public string DropSubtitle { get; set; } = "440 GSM nakış armalı siyah & beyaz lisanslı seri sınırlı stokla yayında.";

    public DateTime DropTargetDateUtc { get; set; } = DateTime.UtcNow.AddDays(3);

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class AdminActivityLog
{
    public int Id { get; set; }

    [StringLength(140)]
    public string AdminEmail { get; set; } = "admin@bisweat.com";

    [StringLength(40)]
    public string ActionType { get; set; } = "Genel";

    [StringLength(120)]
    public string EntityName { get; set; } = string.Empty;

    [StringLength(400)]
    public string Details { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
