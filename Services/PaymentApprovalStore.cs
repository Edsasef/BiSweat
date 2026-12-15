using System.Collections.Concurrent;
using System.Security.Cryptography;
using BiSweat.Models.ViewModels;
using QRCoder;

namespace BiSweat.Services;

public class PaymentApprovalSession
{
    public string Token { get; set; } = string.Empty;
    public string TransactionId { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected, Expired, Completed
    public string CardHolderName { get; set; } = string.Empty;
    public string CardBrand { get; set; } = "Visa";
    public string CardLast4 { get; set; } = "0000";
    public int Installments { get; set; } = 1;
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? CouponCode { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal TotalAmount { get; set; }
    public PendingCheckoutData Delivery { get; set; } = new();
    public List<CartItem> Items { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(5);
    public DateTime? DecidedAt { get; set; }
    public string? CreatedOrderNumber { get; set; }

    public bool IsExpired => Status == "Pending" && DateTime.UtcNow > ExpiresAt;
}

public class PaymentApprovalStore
{
    private readonly ConcurrentDictionary<string, PaymentApprovalSession> _sessions = new(StringComparer.OrdinalIgnoreCase);

    public PaymentApprovalSession Create(PaymentApprovalSession session)
    {
        var token = $"TB-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}";
        session.Token = token;
        session.Status = "Pending";
        session.CreatedAt = DateTime.UtcNow;
        session.ExpiresAt = DateTime.UtcNow.AddMinutes(5);
        _sessions[token] = session;
        CleanupOld();
        return session;
    }

    public PaymentApprovalSession? Get(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        if (!_sessions.TryGetValue(token.Trim(), out var session)) return null;

        if (session.IsExpired)
            session.Status = "Expired";

        return session;
    }

    public PaymentApprovalSession? GetLatestPending()
    {
        return _sessions.Values
            .Where(s => !s.IsExpired && s.Status == "Pending")
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefault();
    }

    public bool TryApprove(string token)
    {
        var session = Get(token);
        if (session == null || session.Status != "Pending") return false;
        session.Status = "Approved";
        session.DecidedAt = DateTime.UtcNow;
        return true;
    }

    public bool TryReject(string token)
    {
        var session = Get(token);
        if (session == null || session.Status != "Pending") return false;
        session.Status = "Rejected";
        session.DecidedAt = DateTime.UtcNow;
        return true;
    }

    public bool TryMarkCompleted(string token, string orderNumber)
    {
        var session = Get(token);
        if (session == null) return false;
        session.Status = "Completed";
        session.CreatedOrderNumber = orderNumber;
        return true;
    }

    public static string GenerateQrSvg(string url)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        var svgQr = new SvgQRCode(data);
        return svgQr.GetGraphic(
            pixelsPerModule: 6,
            darkColorHex: "#0B3B3C",
            lightColorHex: "#FFFFFF",
            drawQuietZones: true);
    }

    private void CleanupOld()
    {
        var cutoff = DateTime.UtcNow.AddHours(-2);
        foreach (var kv in _sessions)
        {
            if (kv.Value.CreatedAt < cutoff)
                _sessions.TryRemove(kv.Key, out _);
        }
    }
}
