using BiSweat.Data;
using BiSweat.Models;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Services;

public class SiteSettingsService
{
    private readonly AppDbContext _db;
    private SiteSettings? _cached;

    public SiteSettingsService(AppDbContext db)
    {
        _db = db;
    }

    public SiteSettings GetSettings()
    {
        if (_cached != null) return _cached;

        _cached = _db.SiteSettings.AsNoTracking().OrderBy(s => s.Id).FirstOrDefault()
                  ?? new SiteSettings();
        return _cached;
    }

    public async Task<SiteSettings> GetSettingsAsync()
    {
        if (_cached != null) return _cached;

        _cached = await _db.SiteSettings.AsNoTracking().OrderBy(s => s.Id).FirstOrDefaultAsync()
                  ?? new SiteSettings();
        return _cached;
    }

    public async Task SaveSettingsAsync(SiteSettings input)
    {
        var existing = await _db.SiteSettings.OrderBy(s => s.Id).FirstOrDefaultAsync();
        if (existing == null)
        {
            input.UpdatedAt = DateTime.UtcNow;
            _db.SiteSettings.Add(input);
        }
        else
        {
            existing.AnnouncementText = input.AnnouncementText.Trim();
            existing.AnnouncementSubtext = input.AnnouncementSubtext.Trim();
            existing.FreeShippingThreshold = Math.Max(0m, input.FreeShippingThreshold);
            existing.StandardShippingFee = Math.Max(0m, input.StandardShippingFee);
            existing.DropBannerEnabled = input.DropBannerEnabled;
            existing.DropTitle = input.DropTitle.Trim();
            existing.DropSubtitle = input.DropSubtitle.Trim();
            existing.DropTargetDateUtc = input.DropTargetDateUtc;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        _cached = null;
    }

    public async Task LogActivityAsync(string? adminEmail, string actionType, string entityName, string details)
    {
        _db.AdminActivityLogs.Add(new AdminActivityLog
        {
            AdminEmail = string.IsNullOrWhiteSpace(adminEmail) ? "admin@bisweat.com" : adminEmail,
            ActionType = actionType,
            EntityName = entityName,
            Details = details,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
