using BiSweat.Services;
using Microsoft.AspNetCore.Mvc;

namespace BiSweat.Controllers;

public class WishlistController : Controller
{
    private readonly WishlistService _wishlist;

    public WishlistController(WishlistService wishlist)
    {
        _wishlist = wishlist;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var products = await _wishlist.GetWishlistProductsAsync();
        return View(products);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int productId, string? returnUrl = null)
    {
        var (added, count) = await _wishlist.ToggleAsync(productId);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return Json(new
            {
                success = true,
                added,
                count,
                message = added ? "Ürün favorilerinize eklendi." : "Ürün favorilerinizden çıkarıldı."
            });
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }
}
