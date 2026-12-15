using BiSweat.Data;
using BiSweat.Models;
using BiSweat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Controllers;

public class MobilOnayController : Controller
{
    private readonly AppDbContext _db;
    private readonly PaymentApprovalStore _approvals;

    public MobilOnayController(AppDbContext db, PaymentApprovalStore approvals)
    {
        _db = db;
        _approvals = approvals;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? token = null, string? tab = null)
    {
        PaymentApprovalSession? session = !string.IsNullOrWhiteSpace(token)
            ? _approvals.Get(token)
            : _approvals.GetLatestPending();

        var applications = await _db.BankApplications
            .OrderByDescending(a => a.CreatedAt)
            .Take(20)
            .ToListAsync();

        var activeTab = !string.IsNullOrWhiteSpace(tab)
            ? tab.ToLowerInvariant()
            : (!string.IsNullOrWhiteSpace(token) ? "approvals" : "home");

        var customerName = session?.CardHolderName;
        if (string.IsNullOrWhiteSpace(customerName))
        {
            customerName = User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(User.Identity.Name)
                ? User.Identity.Name
                : "Kerem Arslan";
        }

        ViewBag.ActiveTab = activeTab;
        ViewBag.RequestedToken = token;
        ViewBag.CustomerName = customerName;
        ViewBag.Applications = applications;

        return View(session);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Decide(string token, string decision)
    {
        if (string.Equals(decision, "approve", StringComparison.OrdinalIgnoreCase))
        {
            _approvals.TryApprove(token);
        }
        else if (string.Equals(decision, "reject", StringComparison.OrdinalIgnoreCase))
        {
            _approvals.TryReject(token);
        }

        return RedirectToAction(nameof(Index), new { token, tab = "approvals" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitApplication(
        string productType,
        string? applicantName,
        decimal requestedAmount,
        int termMonths = 0,
        string? extraOption = null,
        string? returnToken = null)
    {
        if (string.IsNullOrWhiteSpace(productType))
            productType = "İhtiyaç Kredisi";

        var name = string.IsNullOrWhiteSpace(applicantName)
            ? (User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(User.Identity.Name) ? User.Identity.Name : "Kerem Arslan")
            : applicantName.Trim();

        decimal monthlyInstallment = 0m;
        string summary;
        string status = "Ön Onaylı";

        if (productType.Contains("Kredi", StringComparison.OrdinalIgnoreCase) && !productType.Contains("Kart", StringComparison.OrdinalIgnoreCase))
        {
            var months = termMonths is > 0 and <= 36 ? termMonths : 12;
            const double monthlyRate = 0.0349;
            var factor = Math.Pow(1 + monthlyRate, months);
            monthlyInstallment = Math.Round(requestedAmount * (decimal)((monthlyRate * factor) / (factor - 1)), 2);
            termMonths = months;
            summary = $"{requestedAmount:N0} ₺ · {months} Ay Vade · Aylık {monthlyInstallment:N2} ₺";
        }
        else if (productType.Contains("Kart", StringComparison.OrdinalIgnoreCase))
        {
            var tier = string.IsNullOrWhiteSpace(extraOption) ? "Tosun World Platinum" : extraOption;
            productType = tier;
            summary = $"{requestedAmount:N0} ₺ Talep Edilen Limit · Temassız & Sanal Kart Aktif";
        }
        else if (productType.Contains("Vadeli", StringComparison.OrdinalIgnoreCase))
        {
            var days = termMonths > 0 ? termMonths : 32;
            var netReturn = Math.Round(requestedAmount * 0.44m * days / 365m * 0.90m, 2);
            termMonths = days;
            monthlyInstallment = netReturn;
            summary = $"{requestedAmount:N0} ₺ · {days} Gün · Tahmini Net Getiri +{netReturn:N2} ₺";
            status = "Hesap Açıldı";
        }
        else if (productType.Contains("Esnek", StringComparison.OrdinalIgnoreCase))
        {
            summary = $"{requestedAmount:N0} ₺ KMH Limiti · Anında Kullanıma Hazır";
        }
        else
        {
            var plan = string.IsNullOrWhiteSpace(extraOption) ? "Geniş Kapsamlı Paket" : extraOption;
            summary = $"{plan} · Yıllık Prim {requestedAmount:N0} ₺";
            status = "Poliçe Hazır";
        }

        var count = await _db.BankApplications.CountAsync();
        var appNumber = $"TB-BSV-{DateTime.UtcNow:yyyy}-{4103 + count}";

        _db.BankApplications.Add(new BankApplication
        {
            ApplicationNumber = appNumber,
            ProductType = productType.Trim(),
            ApplicantName = name,
            RequestedAmount = requestedAmount,
            TermMonths = termMonths,
            MonthlyInstallment = monthlyInstallment,
            Summary = summary,
            Status = status,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        TempData["BankToast"] = $"{productType} başvurunuz alındı ({appNumber}) — {status}.";
        return RedirectToAction(nameof(Index), new { token = returnToken, tab = "apply" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelApplication(int id, string? returnToken = null)
    {
        var app = await _db.BankApplications.FindAsync(id);
        if (app != null)
        {
            app.Status = "İptal Edildi";
            await _db.SaveChangesAsync();
            TempData["BankToast"] = $"{app.ApplicationNumber} numaralı başvuru iptal edildi.";
        }

        return RedirectToAction(nameof(Index), new { token = returnToken, tab = "apply" });
    }
}
