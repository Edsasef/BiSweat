using System.Diagnostics;
using BiSweat.Data;
using BiSweat.Models;
using BiSweat.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            FeaturedProducts = await _db.Products
                .Include(p => p.Category)
                .Where(p => p.IsActive && p.IsFeatured)
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .ToListAsync(),

            NewArrivals = await _db.Products
                .Include(p => p.Category)
                .Where(p => p.IsActive)
                .OrderByDescending(p => p.CreatedAt)
                .Take(4)
                .ToListAsync(),

            Categories = await _db.Categories
                .Include(c => c.Products.Where(p => p.IsActive))
                .OrderBy(c => c.SortOrder)
                .ToListAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubscribeNewsletter(string email, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            TempData["NewsletterError"] = "Lütfen geçerli bir e-posta adresi girin.";
        }
        else
        {
            var normalized = email.Trim().ToLowerInvariant();
            var exists = await _db.NewsletterSubscribers.AnyAsync(s => s.Email == normalized);
            if (!exists)
            {
                _db.NewsletterSubscribers.Add(new NewsletterSubscriber
                {
                    Email = normalized,
                    SubscribedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
                TempData["NewsletterSuccess"] = "BiSweat Hareket Kulübü'ne katıldınız. Yeni drop'lar ilk size ulaşacak.";
            }
            else
            {
                TempData["NewsletterSuccess"] = "Bu e-posta adresi zaten bültenimize kayıtlı.";
            }
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl + "#site-footer");

        return Redirect("/#site-footer");
    }

    [HttpGet]
    public async Task<IActionResult> OrderTrack(string? orderNumber = null)
    {
        ViewBag.SearchedNumber = orderNumber;
        if (string.IsNullOrWhiteSpace(orderNumber))
            return View((Order?)null);

        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber.ToUpper() == orderNumber.Trim().ToUpper());

        if (order == null)
            ViewBag.NotFoundMessage = "Bu sipariş numarası ile eşleşen bir kayıt bulunamadı.";

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
            return RedirectToAction(nameof(OrderTrack));

        var normalized = orderNumber.Trim().ToUpperInvariant();
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber.ToUpper() == normalized);

        if (order == null)
        {
            TempData["OrderTrackError"] = "İptal edilecek sipariş bulunamadı.";
            return RedirectToAction(nameof(OrderTrack), new { orderNumber });
        }

        if (order.Status is not ("Beklemede" or "Hazırlanıyor"))
        {
            TempData["OrderTrackError"] = $"{order.OrderNumber} numaralı sipariş \"{order.Status}\" durumunda olduğu için iptal edilemez.";
            return RedirectToAction(nameof(OrderTrack), new { orderNumber = order.OrderNumber });
        }

        order.Status = "İptal";
        foreach (var item in order.Items)
        {
            var product = await _db.Products.FindAsync(item.ProductId);
            if (product != null)
                product.StockQuantity += item.Quantity;
        }

        await _db.SaveChangesAsync();
        TempData["OrderTrackSuccess"] = $"{order.OrderNumber} numaralı sipariş iptal edildi.";
        return RedirectToAction(nameof(OrderTrack), new { orderNumber = order.OrderNumber });
    }

    public IActionResult SizeGuide()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
