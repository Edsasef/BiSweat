using System.Security.Claims;
using System.Text.Json;
using BiSweat.Data;
using BiSweat.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Services;

public class WishlistService
{
    private const string GuestWishlistKey = "BiSweat_Wishlist_V1";
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;

    public WishlistService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    private async Task<int?> GetCustomerIdAsync()
    {
        var ctx = _http.HttpContext;
        if (ctx == null) return null;
        var auth = await ctx.AuthenticateAsync("CustomerCookie");
        if (!auth.Succeeded) return null;
        var raw = auth.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out int id) ? id : null;
    }

    private HashSet<int> GetGuestIds()
    {
        var json = _http.HttpContext?.Session.GetString(GuestWishlistKey);
        if (string.IsNullOrEmpty(json)) return new HashSet<int>();
        return JsonSerializer.Deserialize<HashSet<int>>(json) ?? new HashSet<int>();
    }

    private void SaveGuestIds(HashSet<int> ids)
    {
        _http.HttpContext?.Session.SetString(GuestWishlistKey, JsonSerializer.Serialize(ids));
    }

    public async Task<HashSet<int>> GetWishlistedProductIdsAsync()
    {
        var custId = await GetCustomerIdAsync();
        if (custId.HasValue)
        {
            var ids = await _db.WishlistItems
                .Where(w => w.CustomerUserId == custId.Value)
                .Select(w => w.ProductId)
                .ToListAsync();
            return ids.ToHashSet();
        }
        return GetGuestIds();
    }

    public async Task<(bool Added, int Count)> ToggleAsync(int productId)
    {
        var custId = await GetCustomerIdAsync();
        if (custId.HasValue)
        {
            var existing = await _db.WishlistItems
                .FirstOrDefaultAsync(w => w.CustomerUserId == custId.Value && w.ProductId == productId);

            bool added;
            if (existing != null)
            {
                _db.WishlistItems.Remove(existing);
                added = false;
            }
            else
            {
                _db.WishlistItems.Add(new WishlistItem
                {
                    CustomerUserId = custId.Value,
                    ProductId = productId,
                    CreatedAt = DateTime.UtcNow
                });
                added = true;
            }
            await _db.SaveChangesAsync();
            var count = await _db.WishlistItems.CountAsync(w => w.CustomerUserId == custId.Value);
            return (added, count);
        }
        else
        {
            var ids = GetGuestIds();
            bool added;
            if (ids.Contains(productId)) { ids.Remove(productId); added = false; }
            else { ids.Add(productId); added = true; }
            SaveGuestIds(ids);
            return (added, ids.Count);
        }
    }

    public async Task<List<Product>> GetWishlistProductsAsync()
    {
        var ids = await GetWishlistedProductIdsAsync();
        if (ids.Count == 0) return new List<Product>();
        return await _db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive && ids.Contains(p.Id))
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<int> GetCountAsync()
    {
        return (await GetWishlistedProductIdsAsync()).Count;
    }
}
