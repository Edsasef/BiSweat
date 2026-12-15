using BiSweat.Data;
using BiSweat.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var envPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(envPort) && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{envPort}");
}

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var dataDir = Environment.GetEnvironmentVariable("DATA_DIR");
var dbPath = !string.IsNullOrWhiteSpace(dataDir)
    ? Path.Combine(dataDir, "bisweat.db")
    : Path.Combine(builder.Environment.ContentRootPath, "Data", "bisweat.db");
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "BiSweat.Session";
});

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "CustomerCookie";
    })
    .AddCookie("CustomerCookie", options =>
    {
        options.LoginPath = "/Hesap/Giris";
        options.LogoutPath = "/Hesap/Cikis";
        options.AccessDeniedPath = "/Hesap/Giris";
        options.Cookie.Name = "BiSweat.CustomerAuth";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    })
    .AddCookie("AdminCookie", options =>
    {
        options.LoginPath = "/Admin/Login";
        options.LogoutPath = "/Admin/Logout";
        options.AccessDeniedPath = "/Admin/Login";
        options.Cookie.Name = "BiSweat.AdminAuth";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddScoped<SiteSettingsService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<WishlistService>();
builder.Services.AddSingleton<PaymentApprovalStore>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    DbInitializer.Initialize(db);
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok", app = "BiSweat" }));

app.MapControllerRoute(
    name: "product-detail",
    pattern: "Urun/{slug}",
    defaults: new { controller = "Shop", action = "Details" });

app.MapControllerRoute(
    name: "shop",
    pattern: "Koleksiyon",
    defaults: new { controller = "Shop", action = "Index" });

app.MapControllerRoute(
    name: "studio",
    pattern: "Tasarim",
    defaults: new { controller = "Studio", action = "Index" });

app.MapControllerRoute(
    name: "wishlist",
    pattern: "Favoriler",
    defaults: new { controller = "Wishlist", action = "Index" });

app.MapControllerRoute(
    name: "wishlist-toggle",
    pattern: "Favoriler/Toggle",
    defaults: new { controller = "Wishlist", action = "Toggle" });

app.MapControllerRoute(
    name: "cart",
    pattern: "Sepet",
    defaults: new { controller = "Cart", action = "Index" });

app.MapControllerRoute(
    name: "checkout",
    pattern: "Odeme",
    defaults: new { controller = "Checkout", action = "Index" });

app.MapControllerRoute(
    name: "payment-portal",
    pattern: "GuvenliOdeme",
    defaults: new { controller = "Checkout", action = "PaymentPortal" });

app.MapControllerRoute(
    name: "payment-portal-complete",
    pattern: "GuvenliOdeme/Tamamla",
    defaults: new { controller = "Checkout", action = "CompletePayment" });

app.MapControllerRoute(
    name: "payment-portal-wait",
    pattern: "GuvenliOdeme/OnayBekleniyor/{token}",
    defaults: new { controller = "Checkout", action = "WaitingApproval" });

app.MapControllerRoute(
    name: "payment-portal-status",
    pattern: "GuvenliOdeme/Durum/{token}",
    defaults: new { controller = "Checkout", action = "ApprovalStatus" });

app.MapControllerRoute(
    name: "payment-portal-finalize",
    pattern: "GuvenliOdeme/OnayTamamla/{token}",
    defaults: new { controller = "Checkout", action = "FinalizeApprovedOrder" });

app.MapControllerRoute(
    name: "payment-portal-cancel",
    pattern: "GuvenliOdeme/Iptal",
    defaults: new { controller = "Checkout", action = "CancelPayment" });

app.MapControllerRoute(
    name: "tosun-bank-home",
    pattern: "TosunBank",
    defaults: new { controller = "MobilOnay", action = "Index" });

app.MapControllerRoute(
    name: "tosun-bank-apply",
    pattern: "TosunBank/Basvur",
    defaults: new { controller = "MobilOnay", action = "SubmitApplication" });

app.MapControllerRoute(
    name: "tosun-bank-cancel-app",
    pattern: "TosunBank/BasvuruIptal",
    defaults: new { controller = "MobilOnay", action = "CancelApplication" });

app.MapControllerRoute(
    name: "mobile-bank-approval",
    pattern: "MobilOnay/{token?}",
    defaults: new { controller = "MobilOnay", action = "Index" });

app.MapControllerRoute(
    name: "mobile-bank-decide",
    pattern: "MobilOnay/{token}/Karar",
    defaults: new { controller = "MobilOnay", action = "Decide" });

app.MapControllerRoute(
    name: "account-login",
    pattern: "Hesap/Giris",
    defaults: new { controller = "Account", action = "Login" });

app.MapControllerRoute(
    name: "account-register",
    pattern: "Hesap/Kayit",
    defaults: new { controller = "Account", action = "Register" });

app.MapControllerRoute(
    name: "account-profile",
    pattern: "Hesap/Profil",
    defaults: new { controller = "Account", action = "Profile" });

app.MapControllerRoute(
    name: "account-logout",
    pattern: "Hesap/Cikis",
    defaults: new { controller = "Account", action = "Logout" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
