using BiSweat.Services;
using Microsoft.AspNetCore.Mvc;

namespace BiSweat.Controllers;

public class StudioController : Controller
{
    private readonly CartService _cart;
    private readonly IWebHostEnvironment _env;

    public StudioController(CartService cart, IWebHostEnvironment env)
    {
        _cart = cart;
        _env = env;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(
        string modelType,
        string colorName,
        string stripeName,
        string fitType,
        string size,
        string? chestText,
        string? backText,
        string? backNumber,
        string? previewDataUrl)
    {
        var (modelLabel, price) = modelType switch
        {
            "crewneck" => ("Özel Tasarım Crewneck", 1990m),
            "halfzip" => ("Özel Tasarım Half-Zip", 2190m),
            _ => ("Özel Tasarım Hoodie", 2290m)
        };

        string savedImg = "/images/products/prod-carbon-hoodie.jpg";

        if (!string.IsNullOrWhiteSpace(previewDataUrl) && previewDataUrl.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var base64 = previewDataUrl["data:image/png;base64,".Length..];
                var bytes = Convert.FromBase64String(base64);
                if (bytes.Length > 0 && bytes.Length < 4_000_000)
                {
                    var dir = Path.Combine(_env.WebRootPath, "images", "custom");
                    Directory.CreateDirectory(dir);
                    var fileName = $"studio-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6]}.png";
                    await System.IO.File.WriteAllBytesAsync(Path.Combine(dir, fileName), bytes);
                    savedImg = $"/images/custom/{fileName}";
                }
            }
            catch { }
        }

        var parts = new List<string>
        {
            $"Kalıp: {fitType}",
            $"Şerit: {stripeName}"
        };
        if (!string.IsNullOrWhiteSpace(chestText)) parts.Add($"Göğüs: '{chestText.Trim()}'");
        if (!string.IsNullOrWhiteSpace(backText)) parts.Add($"Sırt: '{backText.Trim()}'");
        if (!string.IsNullOrWhiteSpace(backNumber)) parts.Add($"No: {backNumber.Trim()}");

        var summary = string.Join(" · ", parts);
        var productName = $"BiSweat Custom Studio — {modelLabel}";

        _cart.AddCustomItem(productName, colorName, string.IsNullOrWhiteSpace(size) ? "L" : size, price, savedImg, summary);

        TempData["CartSuccess"] = "Özel tasarım sweatshirtünüz sepete eklendi!";
        return RedirectToAction("Index", "Cart");
    }
}
