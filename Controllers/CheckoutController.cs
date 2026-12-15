using System.Text.Json;
using BiSweat.Data;
using BiSweat.Models;
using BiSweat.Models.ViewModels;
using BiSweat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Controllers;

public class CheckoutController : Controller
{
    private const string PendingCheckoutSessionKey = "BiSweat_PendingCheckout_V1";

    private readonly AppDbContext _db;
    private readonly CartService _cart;
    private readonly PaymentApprovalStore _approvals;

    public CheckoutController(AppDbContext db, CartService cart, PaymentApprovalStore approvals)
    {
        _db = db;
        _cart = cart;
        _approvals = approvals;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = _cart.GetCart();
        if (cart.Items.Count == 0)
            return RedirectToAction("Index", "Cart");

        var vm = new CheckoutViewModel { Cart = cart };

        var pending = GetPendingCheckout();
        if (pending != null)
        {
            vm.CustomerName = pending.CustomerName;
            vm.CustomerEmail = pending.CustomerEmail;
            vm.CustomerPhone = pending.CustomerPhone;
            vm.City = pending.City;
            vm.District = pending.District;
            vm.ShippingAddress = pending.ShippingAddress;
            vm.Notes = pending.Notes;
        }
        else
        {
            var idClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (User.Identity?.IsAuthenticated == true && int.TryParse(idClaim, out int customerId))
            {
                var customer = await _db.CustomerUsers.FindAsync(customerId);
                if (customer != null)
                {
                    vm.CustomerName = customer.FullName;
                    vm.CustomerEmail = customer.Email;
                    vm.CustomerPhone = customer.Phone;
                    vm.City = customer.City;
                    vm.District = customer.District;
                    vm.ShippingAddress = customer.Address;
                }
            }
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(CheckoutViewModel model)
    {
        var cart = _cart.GetCart();
        model.Cart = cart;

        if (cart.Items.Count == 0)
            return RedirectToAction("Index", "Cart");

        if (!ModelState.IsValid)
            return View(model);

        var pending = new PendingCheckoutData
        {
            TransactionId = $"TRX-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100000, 999999)}",
            CustomerName = model.CustomerName.Trim(),
            CustomerEmail = model.CustomerEmail.Trim(),
            CustomerPhone = model.CustomerPhone.Trim(),
            City = model.City.Trim(),
            District = model.District.Trim(),
            ShippingAddress = model.ShippingAddress.Trim(),
            Notes = model.Notes?.Trim()
        };

        SavePendingCheckout(pending);
        return RedirectToAction(nameof(PaymentPortal));
    }

    [HttpGet]
    public IActionResult PaymentPortal()
    {
        var cart = _cart.GetCart();
        var pending = GetPendingCheckout();

        if (cart.Items.Count == 0)
            return RedirectToAction("Index", "Cart");

        if (pending == null)
            return RedirectToAction(nameof(Index));

        var vm = new PaymentPortalViewModel
        {
            TransactionId = pending.TransactionId,
            CardHolderName = pending.CustomerName.ToUpperInvariant(),
            Delivery = pending,
            Cart = cart,
            Installments = 1
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CompletePayment(PaymentPortalViewModel model)
    {
        var cart = _cart.GetCart();
        var pending = GetPendingCheckout();

        if (cart.Items.Count == 0)
            return RedirectToAction("Index", "Cart");

        if (pending == null)
            return RedirectToAction(nameof(Index));

        model.Cart = cart;
        model.Delivery = pending;
        model.TransactionId = pending.TransactionId;

        var digitsOnly = new string((model.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digitsOnly.Length < 15 || digitsOnly.Length > 16)
        {
            ModelState.AddModelError(nameof(model.CardNumber), "Lütfen 16 haneli geçerli bir kart numarası girin.");
        }

        if (!ModelState.IsValid)
            return View("PaymentPortal", model);

        var last4 = digitsOnly.Length >= 4 ? digitsOnly[^4..] : "0000";
        var cardBrand = digitsOnly.StartsWith("4") ? "Visa"
            : digitsOnly.StartsWith("5") || digitsOnly.StartsWith("2") ? "Mastercard"
            : digitsOnly.StartsWith("9792") ? "Troy"
            : digitsOnly.StartsWith("3") ? "Amex"
            : "Kart";

        var approval = _approvals.Create(new PaymentApprovalSession
        {
            TransactionId = pending.TransactionId,
            CardHolderName = model.CardHolderName.Trim().ToUpperInvariant(),
            CardBrand = cardBrand,
            CardLast4 = last4,
            Installments = model.Installments is 1 or 3 or 6 ? model.Installments : 1,
            Subtotal = cart.Subtotal,
            DiscountAmount = cart.DiscountAmount,
            CouponCode = cart.AppliedCouponCode,
            ShippingCost = cart.ShippingCost,
            TotalAmount = cart.Total,
            Delivery = pending,
            Items = cart.Items.Select(i => new CartItem
            {
                ProductId = i.ProductId,
                ProductName = string.IsNullOrEmpty(i.CustomSummary) ? i.ProductName : $"{i.ProductName} ({i.CustomSummary})",
                ProductSlug = i.ProductSlug,
                ImageUrl = i.ImageUrl,
                ColorName = i.ColorName,
                SelectedSize = i.SelectedSize,
                CustomSummary = i.CustomSummary,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity
            }).ToList()
        });

        return RedirectToAction(nameof(WaitingApproval), new { token = approval.Token });
    }

    [HttpGet]
    public IActionResult WaitingApproval(string token)
    {
        var session = _approvals.Get(token);
        if (session == null)
            return RedirectToAction(nameof(PaymentPortal));

        if (session.Status == "Completed" && !string.IsNullOrEmpty(session.CreatedOrderNumber))
            return RedirectToAction(nameof(Confirmation), new { orderNumber = session.CreatedOrderNumber });

        var lanBase = NetworkHelper.GetLanBaseUrl(Request);
        var mobileUrl = $"{lanBase}/MobilOnay/{session.Token}";
        var localMobileUrl = $"/MobilOnay/{session.Token}";

        ViewBag.MobileUrl = mobileUrl;
        ViewBag.LocalMobileUrl = localMobileUrl;
        ViewBag.QrSvg = PaymentApprovalStore.GenerateQrSvg(mobileUrl);

        return View(session);
    }

    [HttpGet]
    public IActionResult ApprovalStatus(string token)
    {
        var session = _approvals.Get(token);
        if (session == null)
            return Json(new { status = "NotFound", remainingSeconds = 0 });

        var remaining = Math.Max(0, (int)(session.ExpiresAt - DateTime.UtcNow).TotalSeconds);
        return Json(new
        {
            status = session.Status,
            remainingSeconds = remaining,
            orderNumber = session.CreatedOrderNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalizeApprovedOrder(string token)
    {
        var session = _approvals.Get(token);
        if (session == null)
            return RedirectToAction(nameof(Index));

        if (session.Status == "Completed" && !string.IsNullOrEmpty(session.CreatedOrderNumber))
            return RedirectToAction(nameof(Confirmation), new { orderNumber = session.CreatedOrderNumber });

        if (session.Status != "Approved")
            return RedirectToAction(nameof(WaitingApproval), new { token });

        var orderCount = await _db.Orders.CountAsync();
        var orderNumber = $"BSW-{DateTime.UtcNow:yyyy}-{1044 + orderCount}";

        var installmentText = session.Installments > 1 ? $"{session.Installments} Taksit" : "Tek Çekim";
        var paymentSummary = $"Tosun Bank Mobil Onaylı ({session.CardBrand} •••• {session.CardLast4} · {installmentText} · {session.TransactionId})";

        var combinedNotes = string.IsNullOrWhiteSpace(session.Delivery.Notes)
            ? paymentSummary
            : $"{session.Delivery.Notes} | {paymentSummary}";

        var order = new Order
        {
            OrderNumber = orderNumber,
            CustomerName = session.Delivery.CustomerName,
            CustomerEmail = session.Delivery.CustomerEmail,
            CustomerPhone = session.Delivery.CustomerPhone,
            City = session.Delivery.City,
            District = session.Delivery.District,
            ShippingAddress = session.Delivery.ShippingAddress,
            Notes = combinedNotes.Length > 300 ? combinedNotes[..300] : combinedNotes,
            Subtotal = session.Subtotal,
            DiscountAmount = session.DiscountAmount,
            CouponCode = session.CouponCode,
            ShippingCost = session.ShippingCost,
            TotalAmount = session.TotalAmount,
            Status = "Hazırlanıyor",
            CreatedAt = DateTime.UtcNow
        };

        foreach (var item in session.Items)
        {
            var trimmedName = item.ProductName.Length > 140 ? item.ProductName[..140] : item.ProductName;
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = trimmedName,
                ProductImageUrl = item.ImageUrl,
                SelectedSize = item.SelectedSize,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity
            });

            if (item.ProductId > 0)
            {
                var dbProduct = await _db.Products.FindAsync(item.ProductId);
                if (dbProduct != null)
                {
                    dbProduct.StockQuantity = Math.Max(0, dbProduct.StockQuantity - item.Quantity);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(session.CouponCode))
        {
            var usedCoupon = await _db.Coupons.FirstOrDefaultAsync(c => c.Code == session.CouponCode);
            if (usedCoupon != null) usedCoupon.UsedCount++;
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        _approvals.TryMarkCompleted(token, order.OrderNumber);
        _cart.Clear();
        ClearPendingCheckout();

        return RedirectToAction(nameof(Confirmation), new { orderNumber = order.OrderNumber });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CancelPayment()
    {
        TempData["CheckoutInfo"] = "Ödeme işlemi iptal edildi. Teslimat bilgilerinizi kontrol ederek tekrar devam edebilirsiniz.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(string orderNumber)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

        if (order == null)
            return RedirectToAction("Index", "Home");

        return View(order);
    }

    private PendingCheckoutData? GetPendingCheckout()
    {
        var json = HttpContext.Session.GetString(PendingCheckoutSessionKey);
        if (string.IsNullOrEmpty(json)) return null;
        return JsonSerializer.Deserialize<PendingCheckoutData>(json);
    }

    private void SavePendingCheckout(PendingCheckoutData data)
    {
        HttpContext.Session.SetString(PendingCheckoutSessionKey, JsonSerializer.Serialize(data));
    }

    private void ClearPendingCheckout()
    {
        HttpContext.Session.Remove(PendingCheckoutSessionKey);
    }
}
