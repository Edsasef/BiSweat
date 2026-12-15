using System.Security.Claims;
using BiSweat.Data;
using BiSweat.Models;
using BiSweat.Models.ViewModels;
using BiSweat.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        var auth = await HttpContext.AuthenticateAsync("CustomerCookie");
        if (auth.Succeeded)
            return RedirectToAction(nameof(Profile));

        return View(new CustomerLoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(CustomerLoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var user = await _db.CustomerUsers.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

        if (user == null || !PasswordService.VerifyPassword(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        await SignInCustomerAsync(user, model.RememberMe);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var auth = await HttpContext.AuthenticateAsync("CustomerCookie");
        if (auth.Succeeded)
            return RedirectToAction(nameof(Profile));

        return View(new CustomerRegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(CustomerRegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var exists = await _db.CustomerUsers.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
        if (exists)
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi ile kayıtlı bir hesap zaten var.");
            return View(model);
        }

        var user = new CustomerUser
        {
            FullName = model.FullName.Trim(),
            Email = normalizedEmail,
            PasswordHash = PasswordService.HashPassword(model.Password),
            Phone = model.Phone?.Trim() ?? string.Empty,
            City = model.City?.Trim() ?? string.Empty,
            District = model.District?.Trim() ?? string.Empty,
            Address = model.Address?.Trim() ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        _db.CustomerUsers.Add(user);
        await _db.SaveChangesAsync();

        await SignInCustomerAsync(user, true);

        TempData["ProfileMessage"] = "BiSweat hesabınız oluşturuldu. Hoş geldiniz!";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize(AuthenticationSchemes = "CustomerCookie")]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await GetCurrentCustomerAsync();
        if (user == null)
        {
            await HttpContext.SignOutAsync("CustomerCookie");
            return RedirectToAction(nameof(Login));
        }

        var orders = await _db.Orders
            .Include(o => o.Items)
            .Where(o => o.CustomerEmail.ToLower() == user.Email.ToLower())
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var vm = new CustomerProfileViewModel
        {
            Customer = user,
            Orders = orders
        };

        return View(vm);
    }

    [Authorize(AuthenticationSchemes = "CustomerCookie")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(string fullName, string? phone, string? city, string? district, string? address)
    {
        var user = await GetCurrentCustomerAsync();
        if (user == null) return RedirectToAction(nameof(Login));

        if (!string.IsNullOrWhiteSpace(fullName))
            user.FullName = fullName.Trim();

        user.Phone = phone?.Trim() ?? string.Empty;
        user.City = city?.Trim() ?? string.Empty;
        user.District = district?.Trim() ?? string.Empty;
        user.Address = address?.Trim() ?? string.Empty;

        await _db.SaveChangesAsync();
        await SignInCustomerAsync(user, true);

        TempData["ProfileMessage"] = "Profil ve teslimat bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize(AuthenticationSchemes = "CustomerCookie")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int orderId)
    {
        var user = await GetCurrentCustomerAsync();
        if (user == null) return RedirectToAction(nameof(Login));

        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerEmail.ToLower() == user.Email.ToLower());

        if (order == null)
        {
            TempData["ProfileError"] = "Sipariş bulunamadı.";
            return RedirectToAction(nameof(Profile));
        }

        if (order.Status is not ("Beklemede" or "Hazırlanıyor"))
        {
            TempData["ProfileError"] = $"{order.OrderNumber} numaralı sipariş \"{order.Status}\" durumunda olduğu için iptal edilemez.";
            return RedirectToAction(nameof(Profile));
        }

        order.Status = "İptal";
        foreach (var item in order.Items)
        {
            var product = await _db.Products.FindAsync(item.ProductId);
            if (product != null)
                product.StockQuantity += item.Quantity;
        }

        await _db.SaveChangesAsync();
        TempData["ProfileMessage"] = $"{order.OrderNumber} numaralı siparişiniz iptal edildi.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("CustomerCookie");
        return RedirectToAction("Index", "Home");
    }

    private async Task<CustomerUser?> GetCurrentCustomerAsync()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out int id)) return null;
        return await _db.CustomerUsers.FindAsync(id);
    }

    private async Task SignInCustomerAsync(CustomerUser user, bool isPersistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, "Customer")
        };

        var identity = new ClaimsIdentity(claims, "CustomerCookie");
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync("CustomerCookie", principal, new AuthenticationProperties
        {
            IsPersistent = isPersistent,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
        });
    }
}
