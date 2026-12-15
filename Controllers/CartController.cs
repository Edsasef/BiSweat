using BiSweat.Data;
using BiSweat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Controllers;

public class CartController : Controller
{
    private readonly AppDbContext _db;
    private readonly CartService _cart;

    public CartController(AppDbContext db, CartService cart)
    {
        _db = db;
        _cart = cart;
    }

    public IActionResult Index()
    {
        var vm = _cart.GetCart();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, string size = "M", int quantity = 1, string? returnUrl = null)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
        if (product == null || product.StockQuantity <= 0)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return BadRequest(new { success = false, message = "Ürün stokta bulunmuyor." });

            TempData["CartMessage"] = "Seçilen ürün şu an stokta bulunmuyor.";
            return Redirect(returnUrl ?? "/Koleksiyon");
        }

        var selectedSize = string.IsNullOrWhiteSpace(size) ? product.SizeList.FirstOrDefault() ?? "M" : size;
        _cart.AddItem(product, selectedSize, quantity);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            var cartVm = _cart.GetCart();
            return Json(new
            {
                success = true,
                count = cartVm.TotalQuantity,
                subtotal = cartVm.Subtotal,
                message = $"{product.Name} ({selectedSize}) sepete eklendi."
            });
        }

        TempData["CartSuccess"] = $"{product.Name} ({selectedSize}) sepetinize eklendi.";
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateQuantity(int productId, string size, int quantity)
    {
        _cart.UpdateQuantity(productId, size, quantity);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int productId, string size)
    {
        _cart.RemoveItem(productId, size);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            TempData["CouponError"] = "Lütfen bir kupon kodu girin.";
            return RedirectToAction(nameof(Index));
        }

        var normalized = code.Trim().ToUpperInvariant();
        var coupon = await _db.Coupons.FirstOrDefaultAsync(c => c.Code == normalized);
        var cart = _cart.GetCart();

        if (coupon == null || !coupon.IsActive)
        {
            TempData["CouponError"] = $"\"{normalized}\" geçerli veya aktif bir kupon kodu değil.";
            return RedirectToAction(nameof(Index));
        }

        if (coupon.ExpiresAt.HasValue && DateTime.UtcNow > coupon.ExpiresAt.Value)
        {
            TempData["CouponError"] = $"\"{normalized}\" kuponunun kullanım süresi dolmuş.";
            return RedirectToAction(nameof(Index));
        }

        if (coupon.MaxUses > 0 && coupon.UsedCount >= coupon.MaxUses)
        {
            TempData["CouponError"] = $"\"{normalized}\" kuponu kullanım limitine ulaşmış.";
            return RedirectToAction(nameof(Index));
        }

        if (cart.Subtotal < coupon.MinOrderAmount)
        {
            TempData["CouponError"] = $"\"{normalized}\" kuponu için minimum sepet tutarı {coupon.MinOrderAmount:N0} ₺ olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        _cart.SetAppliedCouponCode(coupon.Code);
        var discount = coupon.CalculateDiscount(cart.Subtotal);
        TempData["CouponSuccess"] = $"{coupon.Code} uygulandı — {discount:N0} ₺ indirim kazandınız!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveCoupon()
    {
        _cart.SetAppliedCouponCode(null);
        TempData["CouponSuccess"] = "Kupon kodu kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }
}
