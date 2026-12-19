using BiSweat.Models;
using BiSweat.Services;
using Microsoft.EntityFrameworkCore;

namespace BiSweat.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext db)
    {
        db.Database.EnsureCreated();

        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "CustomerUsers" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerUsers" PRIMARY KEY AUTOINCREMENT,
                "FullName" TEXT NOT NULL,
                "Email" TEXT NOT NULL,
                "PasswordHash" TEXT NOT NULL,
                "Phone" TEXT NOT NULL DEFAULT '',
                "City" TEXT NOT NULL DEFAULT '',
                "District" TEXT NOT NULL DEFAULT '',
                "Address" TEXT NOT NULL DEFAULT '',
                "CreatedAt" TEXT NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_CustomerUsers_Email" ON "CustomerUsers" ("Email");
            CREATE TABLE IF NOT EXISTS "BankApplications" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_BankApplications" PRIMARY KEY AUTOINCREMENT,
                "ApplicationNumber" TEXT NOT NULL,
                "ProductType" TEXT NOT NULL,
                "ApplicantName" TEXT NOT NULL,
                "RequestedAmount" TEXT NOT NULL,
                "TermMonths" INTEGER NOT NULL,
                "MonthlyInstallment" TEXT NOT NULL,
                "Summary" TEXT NOT NULL DEFAULT '',
                "Status" TEXT NOT NULL,
                "CreatedAt" TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS "Coupons" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Coupons" PRIMARY KEY AUTOINCREMENT,
                "Code" TEXT NOT NULL,
                "Description" TEXT NOT NULL DEFAULT '',
                "DiscountType" TEXT NOT NULL,
                "DiscountValue" TEXT NOT NULL,
                "MinOrderAmount" TEXT NOT NULL,
                "MaxUses" INTEGER NOT NULL,
                "UsedCount" INTEGER NOT NULL,
                "ExpiresAt" TEXT NULL,
                "IsActive" INTEGER NOT NULL,
                "CreatedAt" TEXT NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_Coupons_Code" ON "Coupons" ("Code");
            CREATE TABLE IF NOT EXISTS "WishlistItems" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_WishlistItems" PRIMARY KEY AUTOINCREMENT,
                "CustomerUserId" INTEGER NOT NULL,
                "ProductId" INTEGER NOT NULL,
                "CreatedAt" TEXT NOT NULL,
                CONSTRAINT "FK_WishlistItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_WishlistItems_CustomerUserId_ProductId" ON "WishlistItems" ("CustomerUserId", "ProductId");
            CREATE TABLE IF NOT EXISTS "ProductReviews" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductReviews" PRIMARY KEY AUTOINCREMENT,
                "ProductId" INTEGER NOT NULL,
                "CustomerName" TEXT NOT NULL,
                "CustomerEmail" TEXT NOT NULL,
                "Rating" INTEGER NOT NULL,
                "FitFeedback" TEXT NOT NULL,
                "Comment" TEXT NOT NULL,
                "IsVerifiedBuyer" INTEGER NOT NULL,
                "IsApproved" INTEGER NOT NULL,
                "CreatedAt" TEXT NOT NULL,
                CONSTRAINT "FK_ProductReviews_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "StockNotifications" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_StockNotifications" PRIMARY KEY AUTOINCREMENT,
                "ProductId" INTEGER NOT NULL,
                "ProductName" TEXT NOT NULL,
                "Email" TEXT NOT NULL,
                "PreferredSize" TEXT NOT NULL,
                "RequestedAt" TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS "SiteSettings" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SiteSettings" PRIMARY KEY AUTOINCREMENT,
                "AnnouncementText" TEXT NOT NULL,
                "AnnouncementSubtext" TEXT NOT NULL DEFAULT '',
                "FreeShippingThreshold" TEXT NOT NULL,
                "StandardShippingFee" TEXT NOT NULL,
                "DropBannerEnabled" INTEGER NOT NULL,
                "DropTitle" TEXT NOT NULL DEFAULT '',
                "DropSubtitle" TEXT NOT NULL DEFAULT '',
                "DropTargetDateUtc" TEXT NOT NULL,
                "UpdatedAt" TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS "AdminActivityLogs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_AdminActivityLogs" PRIMARY KEY AUTOINCREMENT,
                "AdminEmail" TEXT NOT NULL,
                "ActionType" TEXT NOT NULL,
                "EntityName" TEXT NOT NULL,
                "Details" TEXT NOT NULL,
                "CreatedAt" TEXT NOT NULL
            );
            """);

        EnsureOrderCouponColumns(db);
        SeedSiteSettings(db);
        SeedActivityLogs(db);
        SeedCustomerUsers(db);
        SeedBankApplications(db);
        SeedCoupons(db);

        if (!db.AdminUsers.Any())
        {
            db.AdminUsers.Add(new AdminUser
            {
                Email = "admin@bisweat.com",
                FullName = "BiSweat Yönetici",
                Role = "Admin",
                PasswordHash = PasswordService.HashPassword("BiSweat2026!")
            });
            db.SaveChanges();
        }

        if (!db.Categories.Any())
        {
            var categories = new List<Category>
            {
                new() { Name = "Kapüşonlu Hoodie", Slug = "kapusonlu-hoodie", Description = "Çift katmanlı yapısal kapüşon ve 420 GSM ağır pamuk dokulu performans hoodie serisi.", SortOrder = 1 },
                new() { Name = "Crewneck", Slug = "crewneck", Description = "Reglan kol kesimi ve formunu koruyan ribana yakalı günlük spor crewneck modeller.", SortOrder = 2 },
                new() { Name = "Half-Zip", Slug = "half-zip", Description = "Isınma ve soğuma anları için nefes alan dik yakalı yarım fermuarlı sweatshirtler.", SortOrder = 3 },
                new() { Name = "Antrenman", Slug = "antrenman", Description = "Hareket kabiliyetini artıran ergonomik dikişli teknik performans sweatshirtleri.", SortOrder = 4 },
                new() { Name = "Oversize", Slug = "oversize", Description = "Düşük omuzlu, kutu kalıplı sokak ve spor kültürünü birleştiren ağır gramajlı seri.", SortOrder = 5 }
            };

            db.Categories.AddRange(categories);
            db.SaveChanges();
        }

        if (!db.Products.Any())
        {
            var catMap = db.Categories.ToDictionary(c => c.Slug, c => c.Id);

            var products = new List<Product>
            {
                new()
                {
                    Name = "BiSweat Carbon Apex 420 Hoodie",
                    Slug = "bisweat-carbon-apex-420-hoodie",
                    Sku = "BSW-HD-001",
                    CategoryId = catMap["kapusonlu-hoodie"],
                    ShortDescription = "420 GSM 3 iplik karbon siyah ağır gramajlı performans hoodie. Turuncu uçlu kordon detayı.",
                    Description = "Pistten şehre taşınan keskin hatlar. BiSweat Carbon Apex 420 Hoodie, %100 organik 3 iplik ağır pamuk kumaşı ile soğuk sabah koşularında ve antrenman sonrası toparlanma anlarında formunu kaybetmeden üstün ısı dengesi sunar. Çift katmanlı dik duran kapüşonu, güçlendirilmiş kanguru cebi ve ikonik turuncu metal kordon uçları ile tasarlandı.",
                    Price = 1890m,
                    OriginalPrice = 2190m,
                    ColorName = "Karbon Siyah",
                    ColorHex = "#17191C",
                    FitType = "Oversize",
                    FabricWeightGsm = 420,
                    FabricComposition = "%100 Organik 3 İplik Şardonlu Pamuk",
                    AvailableSizes = "XS,S,M,L,XL,XXL",
                    StockQuantity = 34,
                    ImageUrl = "/images/products/prod-carbon-hoodie.jpg",
                    BadgeText = "Çok Satan",
                    IsFeatured = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-12)
                },
                new()
                {
                    Name = "BiSweat Chalk Studio Crewneck",
                    Slug = "bisweat-chalk-studio-crewneck",
                    Sku = "BSW-CR-002",
                    CategoryId = catMap["crewneck"],
                    ShortDescription = "Kırık beyaz ağır pamuklu, reglan kollu ve göğüs baskılı ikonik BiSweat crewneck.",
                    Description = "Minimalist spor mirasını modern kesimle buluşturan Chalk Studio Crewneck, omuz hareketlerini kısıtlamayan reglan kol yapısına sahiptir. 410 GSM tok dokulu kumaşı yıkamalarda çekme yapmaz; ön göğüste yüksek yoğunluklu BiSweat tipografik baskısı yer alır.",
                    Price = 1650m,
                    OriginalPrice = null,
                    ColorName = "Kırık Beyaz",
                    ColorHex = "#ECEAE4",
                    FitType = "Oversize",
                    FabricWeightGsm = 410,
                    FabricComposition = "%100 Uzun Elyaflı Pamuk (3 İplik)",
                    AvailableSizes = "XS,S,M,L,XL",
                    StockQuantity = 28,
                    ImageUrl = "/images/products/prod-chalk-crewneck.jpg",
                    BadgeText = "Yeni Sezon",
                    IsFeatured = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-9)
                },
                new()
                {
                    Name = "BiSweat Pace Navy Half-Zip",
                    Slug = "bisweat-pace-navy-half-zip",
                    Sku = "BSW-HZ-003",
                    CategoryId = catMap["half-zip"],
                    ShortDescription = "Gece laciverti dik yaka yarım fermuarlı teknik polar sweatshirt. Kontrast fermuar detay.",
                    Description = "Yüksek tempolu ısınma turlarında hızlı hava akışı sağlayan mat siyah yarım fermuar ve kontrast turuncu fermuar tutucusu ile öne çıkar. Yan panellerdeki ergonomik dikiş hatları atletik bir silüet oluşturur.",
                    Price = 1990m,
                    OriginalPrice = 2290m,
                    ColorName = "Gece Lacivert",
                    ColorHex = "#1E2A3A",
                    FitType = "Athletic Fit",
                    FabricWeightGsm = 380,
                    FabricComposition = "%85 Pamuk, %15 Geri Dönüştürülmüş Polyester",
                    AvailableSizes = "S,M,L,XL,XXL",
                    StockQuantity = 19,
                    ImageUrl = "/images/products/prod-navy-halfzip.jpg",
                    BadgeText = "İndirim",
                    IsFeatured = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-7)
                },
                new()
                {
                    Name = "BiSweat Ember Track Hoodie",
                    Slug = "bisweat-ember-track-hoodie",
                    Sku = "BSW-HD-004",
                    CategoryId = catMap["kapusonlu-hoodie"],
                    ShortDescription = "Kinetik yanık turuncu scuba yakalı antrenman hoodie. Gizli yan fermuarlı cep.",
                    Description = "Pist enerjisini renginde taşıyan Ember Track Hoodie, yüksek scuba yaka formuyla rüzgâra karşı ek koruma sağlar. Gizli yan cep bölmeleri antrenman sırasında anahtar ve kartlarınızı güvenle taşır.",
                    Price = 1950m,
                    OriginalPrice = null,
                    ColorName = "Kinetik Turuncu",
                    ColorHex = "#D94E28",
                    FitType = "Regular",
                    FabricWeightGsm = 400,
                    FabricComposition = "%90 Organik Pamuk, %10 Teknik Elastan Karışım",
                    AvailableSizes = "XS,S,M,L,XL",
                    StockQuantity = 15,
                    ImageUrl = "/images/products/prod-ember-hoodie.jpg",
                    BadgeText = "Sınırlı Seri",
                    IsFeatured = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                },
                new()
                {
                    Name = "BiSweat Moss Heavy Oversize Crew",
                    Slug = "bisweat-moss-heavy-oversize-crew",
                    Sku = "BSW-OV-005",
                    CategoryId = catMap["oversize"],
                    ShortDescription = "Derin yosun yeşili düşük omuzlu 440 GSM ağır gramaj oversize sweatshirt.",
                    Description = "Koleksiyonumuzun en ağır dokulu parçası. 440 GSM yoğun örgü kumaşı ve geniş kutu kesimi sayesinde sokak stilinde güçlü bir duruş sergiler. Kalın 2x2 ribana manşetler gün boyu formunu korur.",
                    Price = 1790m,
                    OriginalPrice = 1990m,
                    ColorName = "Yosun Haki",
                    ColorHex = "#414D3B",
                    FitType = "Oversize",
                    FabricWeightGsm = 440,
                    FabricComposition = "%100 Ağır Gramaj Şardonsuz Diagona Pamuk",
                    AvailableSizes = "S,M,L,XL,XXL",
                    StockQuantity = 22,
                    ImageUrl = "/images/products/prod-moss-oversize.jpg",
                    BadgeText = "440 GSM",
                    IsFeatured = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-4)
                },
                new()
                {
                    Name = "BiSweat Aero Melange Tech Zip",
                    Slug = "bisweat-aero-melange-tech-zip",
                    Sku = "BSW-TR-006",
                    CategoryId = catMap["antrenman"],
                    ShortDescription = "Gri melanj ter uzaklaştıran panelli, tam fermuarlı atletik antrenman sweatshirtü.",
                    Description = "Açık hava koşuları ve yoğun fonksiyonel antrenmanlar için tasarlanan Aero Melange Tech Zip, yanlardaki antrasit nefes alan panelleri ile vücut ısısını dengede tutar. Hafif yapısı çantada yer kaplamaz.",
                    Price = 1850m,
                    OriginalPrice = null,
                    ColorName = "Gri Melanj",
                    ColorHex = "#A5A9AE",
                    FitType = "Athletic Fit",
                    FabricWeightGsm = 340,
                    FabricComposition = "%72 Pamuk, %24 Performans Polyester, %4 Elastan",
                    AvailableSizes = "XS,S,M,L,XL,XXL",
                    StockQuantity = 41,
                    ImageUrl = "/images/products/prod-melange-tech.jpg",
                    BadgeText = "Performans",
                    IsFeatured = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },
                new()
                {
                    Name = "BiSweat Cobalt Washed Boxy Hoodie",
                    Slug = "bisweat-cobalt-washed-boxy-hoodie",
                    Sku = "BSW-OV-007",
                    CategoryId = catMap["oversize"],
                    ShortDescription = "Enzim yıkamalı arduvaz kobalt mavi, kutu kalıplı ağır pamuk hoodie.",
                    Description = "Özel enzim yıkama işlemiyle ilk giyişte dahi yumuşak ve karakteristik bir doku sunan Cobalt Washed Boxy Hoodie, kısa tutulan gövde boyu ve geniş omuz kesimi ile dinamik bir oran yakalar.",
                    Price = 1920m,
                    OriginalPrice = 2150m,
                    ColorName = "Kobalt Mavi",
                    ColorHex = "#395273",
                    FitType = "Oversize",
                    FabricWeightGsm = 430,
                    FabricComposition = "%100 Enzim Yıkamalı 3 İplik Pamuk",
                    AvailableSizes = "S,M,L,XL",
                    StockQuantity = 6,
                    ImageUrl = "/images/products/prod-cobalt-hoodie.jpg",
                    BadgeText = "Son Stoklar",
                    IsFeatured = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new()
                {
                    Name = "BiSweat Sand Core Half-Zip",
                    Slug = "bisweat-sand-core-half-zip",
                    Sku = "BSW-HZ-008",
                    CategoryId = catMap["half-zip"],
                    ShortDescription = "Taş beji ton-sür-ton fermuarlı, göğüs nakış logolu günlük spor half-zip.",
                    Description = "Sade mimari dikiş hatları ve sıcak taş beji tonuyla antrenman sonrası şehir temposuna zahmetsizce uyum sağlar. Tonal mat fermuarı ve sol göğüste ince BiSweat nakış amblemi bulunur.",
                    Price = 1820m,
                    OriginalPrice = null,
                    ColorName = "Taş Beji",
                    ColorHex = "#CFC3B1",
                    FitType = "Regular",
                    FabricWeightGsm = 390,
                    FabricComposition = "%95 Organik Pamuk, %5 Elastan Ribana",
                    AvailableSizes = "XS,S,M,L,XL",
                    StockQuantity = 24,
                    ImageUrl = "/images/products/prod-sand-halfzip.jpg",
                    BadgeText = "Yeni",
                    IsFeatured = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                }
            };

            db.Products.AddRange(products);
            db.SaveChanges();
        }

        SeedExtraProducts(db);
        SeedLicensedBjkProduct(db);
        SeedProductReviews(db);

        if (!db.Orders.Any())
        {
            var carbon = db.Products.First(p => p.Sku == "BSW-HD-001");
            var chalk = db.Products.First(p => p.Sku == "BSW-CR-002");
            var navy = db.Products.First(p => p.Sku == "BSW-HZ-003");
            var ember = db.Products.First(p => p.Sku == "BSW-HD-004");

            var sampleOrders = new List<Order>
            {
                new()
                {
                    OrderNumber = "BSW-2026-1041",
                    CustomerName = "Kerem Arslan",
                    CustomerEmail = "kerem.arslan@example.com",
                    CustomerPhone = "123456",
                    City = "İstanbul",
                    District = "Kadıköy",
                    ShippingAddress = "Caferağa Mah. Moda Cad. No:48 D:6",
                    Subtotal = 3540m,
                    ShippingCost = 0m,
                    TotalAmount = 3540m,
                    Status = "Teslim Edildi",
                    CreatedAt = DateTime.UtcNow.AddDays(-4),
                    Items = new List<OrderItem>
                    {
                        new() { ProductId = carbon.Id, ProductName = carbon.Name, ProductImageUrl = carbon.ImageUrl, SelectedSize = "L", UnitPrice = carbon.Price, Quantity = 1 },
                        new() { ProductId = chalk.Id, ProductName = chalk.Name, ProductImageUrl = chalk.ImageUrl, SelectedSize = "M", UnitPrice = chalk.Price, Quantity = 1 }
                    }
                },
                new()
                {
                    OrderNumber = "BSW-2026-1042",
                    CustomerName = "Selin Demirtaş",
                    CustomerEmail = "selin.d@example.com",
                    CustomerPhone = "123456",
                    City = "Ankara",
                    District = "Çankaya",
                    ShippingAddress = "Tunalı Hilmi Cad. Bülten Sok. No:12 D:4",
                    Subtotal = 1990m,
                    ShippingCost = 119m,
                    TotalAmount = 2109m,
                    Status = "Kargoda",
                    CreatedAt = DateTime.UtcNow.AddDays(-2),
                    Items = new List<OrderItem>
                    {
                        new() { ProductId = navy.Id, ProductName = navy.Name, ProductImageUrl = navy.ImageUrl, SelectedSize = "S", UnitPrice = navy.Price, Quantity = 1 }
                    }
                },
                new()
                {
                    OrderNumber = "BSW-2026-1043",
                    CustomerName = "Emre Kaya",
                    CustomerEmail = "emre.kaya@example.com",
                    CustomerPhone = "123456",
                    City = "İzmir",
                    District = "Karşıyaka",
                    ShippingAddress = "Bostanlı Mah. Cemal Gürsel Cad. No:204 D:9",
                    Subtotal = 3900m,
                    ShippingCost = 0m,
                    TotalAmount = 3900m,
                    Status = "Hazırlanıyor",
                    CreatedAt = DateTime.UtcNow.AddHours(-6),
                    Items = new List<OrderItem>
                    {
                        new() { ProductId = ember.Id, ProductName = ember.Name, ProductImageUrl = ember.ImageUrl, SelectedSize = "XL", UnitPrice = ember.Price, Quantity = 2 }
                    }
                }
            };

            db.Orders.AddRange(sampleOrders);
            db.SaveChanges();
        }

        if (!db.NewsletterSubscribers.Any())
        {
            db.NewsletterSubscribers.AddRange(
                new NewsletterSubscriber { Email = "mert.yilmaz@example.com", SubscribedAt = DateTime.UtcNow.AddDays(-10) },
                new NewsletterSubscriber { Email = "zeynep.koc@example.com", SubscribedAt = DateTime.UtcNow.AddDays(-6) },
                new NewsletterSubscriber { Email = "deniz.aksoy@example.com", SubscribedAt = DateTime.UtcNow.AddDays(-2) }
            );
            db.SaveChanges();
        }
    }

    private static void SeedExtraProducts(AppDbContext db)
    {
        if (db.Products.Count() >= 38)
            return;

        var catMap = db.Categories.ToDictionary(c => c.Slug, c => c.Id);
        var existingSkus = db.Products.Select(p => p.Sku).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var extraProducts = new List<Product>
        {
            // Kapüşonlu Hoodie (+6)
            new()
            {
                Name = "BiSweat Obsidian Core Hoodie",
                Slug = "bisweat-obsidian-core-hoodie",
                Sku = "BSW-HD-009",
                CategoryId = catMap["kapusonlu-hoodie"],
                ShortDescription = "Mat obsidyen siyah, 430 GSM 3 iplik yoğun dokuma günlük spor hoodie.",
                Description = "Antrenman öncesi ve sonrası sıcaklığı dengeleyen Obsidian Core Hoodie, güçlendirilmiş omuz dikişleri ve çift katmanlı yapısal kapüşonuyla uzun ömürlü performans sunar.",
                Price = 1940m,
                OriginalPrice = 2190m,
                ColorName = "Karbon Siyah",
                ColorHex = "#17191C",
                FitType = "Oversize",
                FabricWeightGsm = 430,
                FabricComposition = "%100 Organik 3 İplik Pamuk",
                AvailableSizes = "XS,S,M,L,XL,XXL",
                StockQuantity = 27,
                ImageUrl = "/images/products/prod-carbon-hoodie.jpg",
                BadgeText = "430 GSM",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            },
            new()
            {
                Name = "BiSweat Flare Tempo Hoodie",
                Slug = "bisweat-flare-tempo-hoodie",
                Sku = "BSW-HD-010",
                CategoryId = catMap["kapusonlu-hoodie"],
                ShortDescription = "Yüksek görünürlüklü yanık turuncu, rüzgâr kesen scuba yakalı koşu hoodie.",
                Description = "Akşam koşuları ve açık hava antrenmanları için tasarlanan Flare Tempo Hoodie, nefes alan iç dokusu ve formunu koruyan ribana manşetleriyle hareket özgürlüğü sağlar.",
                Price = 1980m,
                OriginalPrice = null,
                ColorName = "Kinetik Turuncu",
                ColorHex = "#D94E28",
                FitType = "Regular",
                FabricWeightGsm = 400,
                FabricComposition = "%92 Organik Pamuk, %8 Elastan",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 21,
                ImageUrl = "/images/products/prod-ember-hoodie.jpg",
                BadgeText = "Yeni",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-14)
            },
            new()
            {
                Name = "BiSweat Glacier Cobalt Hoodie",
                Slug = "bisweat-glacier-cobalt-hoodie",
                Sku = "BSW-HD-011",
                CategoryId = catMap["kapusonlu-hoodie"],
                ShortDescription = "Yıkamalı kobalt mavi, düşük omuzlu kutu kesim ağır gramaj hoodie.",
                Description = "Soğuk havalarda katmanlı spor stili için geliştirilen Glacier Cobalt Hoodie, enzim yıkama sonrası ekstra yumuşak iç yüzey ve geniş kanguru cep sunar.",
                Price = 1890m,
                OriginalPrice = 2150m,
                ColorName = "Kobalt Mavi",
                ColorHex = "#395273",
                FitType = "Oversize",
                FabricWeightGsm = 420,
                FabricComposition = "%100 Enzim Yıkamalı Pamuk",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 18,
                ImageUrl = "/images/products/prod-cobalt-hoodie.jpg",
                BadgeText = "İndirim",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-13)
            },
            new()
            {
                Name = "BiSweat Night Run Stealth Hoodie",
                Slug = "bisweat-night-run-stealth-hoodie",
                Sku = "BSW-HD-012",
                CategoryId = catMap["kapusonlu-hoodie"],
                ShortDescription = "Siyah atletik kesim, gizli anahtar cepli ve başparmak delikli performans hoodie.",
                Description = "Gece şehir koşuları için sade ve keskin silüet. Night Run Stealth Hoodie, rüzgârı kesen sıkı örgü dış yüzeyi ve teri hızla uzaklaştıran iç dokusuyla öne çıkar.",
                Price = 2050m,
                OriginalPrice = null,
                ColorName = "Karbon Siyah",
                ColorHex = "#17191C",
                FitType = "Athletic Fit",
                FabricWeightGsm = 390,
                FabricComposition = "%82 Pamuk, %18 Performans Polyester",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 31,
                ImageUrl = "/images/products/prod-carbon-hoodie.jpg",
                BadgeText = "Performans",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-12)
            },
            new()
            {
                Name = "BiSweat Ignite Pro Training Hoodie",
                Slug = "bisweat-ignite-pro-training-hoodie",
                Sku = "BSW-HD-013",
                CategoryId = catMap["kapusonlu-hoodie"],
                ShortDescription = "Kinetik turuncu esnek yan panelli, yoğun antrenman sonrası toparlanma hoodie.",
                Description = "Salondan çıkarken vücut ısısını koruyan Ignite Pro Training Hoodie, kol altı körüklü dikiş yapısı sayesinde üst gövde hareketlerinde çekme yapmaz.",
                Price = 1920m,
                OriginalPrice = 2240m,
                ColorName = "Kinetik Turuncu",
                ColorHex = "#D94E28",
                FitType = "Athletic Fit",
                FabricWeightGsm = 385,
                FabricComposition = "%88 Pamuk, %12 Teknik Elastan",
                AvailableSizes = "S,M,L,XL",
                StockQuantity = 16,
                ImageUrl = "/images/products/prod-ember-hoodie.jpg",
                BadgeText = "İndirim",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-11)
            },
            new()
            {
                Name = "BiSweat Slate Storm Heavy Hoodie",
                Slug = "bisweat-slate-storm-heavy-hoodie",
                Sku = "BSW-HD-014",
                CategoryId = catMap["kapusonlu-hoodie"],
                ShortDescription = "Arduvaz kobalt 445 GSM ekstra ağır pamuklu kışlık spor hoodie.",
                Description = "Kış ayları için üretilen en tok hoodie modelimiz. 445 GSM yoğun dokuma gövdesi ve çift iğne dikişli manşetleriyle soğuğa karşı güçlü koruma sağlar.",
                Price = 2120m,
                OriginalPrice = null,
                ColorName = "Kobalt Mavi",
                ColorHex = "#395273",
                FitType = "Oversize",
                FabricWeightGsm = 445,
                FabricComposition = "%100 Ağır 3 İplik Şardonlu Pamuk",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 23,
                ImageUrl = "/images/products/prod-cobalt-hoodie.jpg",
                BadgeText = "445 GSM",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            },

            // Crewneck (+6)
            new()
            {
                Name = "BiSweat Ivory Court Crewneck",
                Slug = "bisweat-ivory-court-crewneck",
                Sku = "BSW-CR-015",
                CategoryId = catMap["crewneck"],
                ShortDescription = "Kırık beyaz reglan kollu, tenis ve kort kültüründen ilham alan spor crewneck.",
                Description = "Klasik kort stilini modern ağır pamukla buluşturan Ivory Court Crewneck, geniş yaka ribanası ve tok duruşuyla gün boyu konfor sunar.",
                Price = 1690m,
                OriginalPrice = 1890m,
                ColorName = "Kırık Beyaz",
                ColorHex = "#ECEAE4",
                FitType = "Regular",
                FabricWeightGsm = 400,
                FabricComposition = "%100 Uzun Elyaflı Organik Pamuk",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 29,
                ImageUrl = "/images/products/prod-chalk-crewneck.jpg",
                BadgeText = "İndirim",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            },
            new()
            {
                Name = "BiSweat Forest Track Crewneck",
                Slug = "bisweat-forest-track-crewneck",
                Sku = "BSW-CR-016",
                CategoryId = catMap["crewneck"],
                ShortDescription = "Yosun haki tonunda 420 GSM şardonsuz mevsimlik atletik crewneck.",
                Description = "Bahar ve sonbahar antrenmanları için terletmeyen şardonsuz diagona örgü. Göğüste kontrast krem BiSweat tipografisi ile tamamlandı.",
                Price = 1720m,
                OriginalPrice = null,
                ColorName = "Yosun Haki",
                ColorHex = "#414D3B",
                FitType = "Regular",
                FabricWeightGsm = 420,
                FabricComposition = "%100 Şardonsuz 3 İplik Pamuk",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 32,
                ImageUrl = "/images/products/prod-moss-oversize.jpg",
                BadgeText = "Mevsimlik",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-14)
            },
            new()
            {
                Name = "BiSweat Chalk Club Raglan Crew",
                Slug = "bisweat-chalk-club-raglan-crew",
                Sku = "BSW-CR-017",
                CategoryId = catMap["crewneck"],
                ShortDescription = "Kırık beyaz sportif reglan kesim, göğüs baskılı BiSweat Club crewneck.",
                Description = "Koşu kulübü koleksiyonunun favorisi. Reglan kol dikişleri omuz hattında tam hareket serbestisi sağlarken 410 GSM kumaş dik duruşunu korur.",
                Price = 1640m,
                OriginalPrice = null,
                ColorName = "Kırık Beyaz",
                ColorHex = "#ECEAE4",
                FitType = "Oversize",
                FabricWeightGsm = 410,
                FabricComposition = "%100 Organik Pamuk",
                AvailableSizes = "XS,S,M,L,XL,XXL",
                StockQuantity = 26,
                ImageUrl = "/images/products/prod-chalk-crewneck.jpg",
                BadgeText = "Kulüp Serisi",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-13)
            },
            new()
            {
                Name = "BiSweat Olive Field Heavy Crew",
                Slug = "bisweat-olive-field-heavy-crew",
                Sku = "BSW-CR-018",
                CategoryId = catMap["crewneck"],
                ShortDescription = "Derin yosun yeşili, kalın 2x2 ribanalı 435 GSM ağır gramaj crewneck.",
                Description = "Açık saha antrenmanlarından ilham alan Olive Field Heavy Crew, yaka altında üçgen ribana destek parçası ve güçlendirilmiş yan dikişlere sahiptir.",
                Price = 1780m,
                OriginalPrice = 1990m,
                ColorName = "Yosun Haki",
                ColorHex = "#414D3B",
                FitType = "Oversize",
                FabricWeightGsm = 435,
                FabricComposition = "%100 Ağır 3 İplik Pamuk",
                AvailableSizes = "S,M,L,XL",
                StockQuantity = 19,
                ImageUrl = "/images/products/prod-moss-oversize.jpg",
                BadgeText = "435 GSM",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-12)
            },
            new()
            {
                Name = "BiSweat Chalk Lite Studio Crew",
                Slug = "bisweat-chalk-lite-studio-crew",
                Sku = "BSW-CR-019",
                CategoryId = catMap["crewneck"],
                ShortDescription = "Hafif 350 GSM nefes alan kırık beyaz stüdyo ve pilates crewneck.",
                Description = "İç mekan antrenmanları için daha hafif gramajda geliştirildi. Yumuşak Fransız havlu iç dokusu sayesinde dört mevsim rahatlıkla giyilir.",
                Price = 1520m,
                OriginalPrice = null,
                ColorName = "Kırık Beyaz",
                ColorHex = "#ECEAE4",
                FitType = "Regular",
                FabricWeightGsm = 350,
                FabricComposition = "%95 Organik Pamuk, %5 Elastan",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 38,
                ImageUrl = "/images/products/prod-chalk-crewneck.jpg",
                BadgeText = "Hafif Seri",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-11)
            },
            new()
            {
                Name = "BiSweat Pine Recovery Crewneck",
                Slug = "bisweat-pine-recovery-crewneck",
                Sku = "BSW-CR-020",
                CategoryId = catMap["crewneck"],
                ShortDescription = "Yosun haki renkli, antrenman sonrası konfor için şardonlu yumuşak crewneck.",
                Description = "Yoğun seans sonrası maksimum rahatlık sunan iç şardonlu doku. Sade tasarım çizgisiyle eşofman altı ve şortlarla kolayca kombinlenir.",
                Price = 1690m,
                OriginalPrice = null,
                ColorName = "Yosun Haki",
                ColorHex = "#414D3B",
                FitType = "Regular",
                FabricWeightGsm = 405,
                FabricComposition = "%100 Şardonlu Organik Pamuk",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 24,
                ImageUrl = "/images/products/prod-moss-oversize.jpg",
                BadgeText = null,
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-9)
            },

            // Half-Zip (+6)
            new()
            {
                Name = "BiSweat Midnight Warmup Half-Zip",
                Slug = "bisweat-midnight-warmup-half-zip",
                Sku = "BSW-HZ-021",
                CategoryId = catMap["half-zip"],
                ShortDescription = "Gece laciverti dik yaka, kontrast turuncu çekme uçlu ısınma half-zip.",
                Description = "Soğuk sabah ısınmaları için yüksek yaka koruması. Hızlı açılan yarım fermuar sayesinde tempo arttığında anında havalandırma sağlar.",
                Price = 1960m,
                OriginalPrice = 2250m,
                ColorName = "Gece Lacivert",
                ColorHex = "#1E2A3A",
                FitType = "Athletic Fit",
                FabricWeightGsm = 375,
                FabricComposition = "%86 Pamuk, %14 Geri Dönüştürülmüş Polyester",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 25,
                ImageUrl = "/images/products/prod-navy-halfzip.jpg",
                BadgeText = "İndirim",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            },
            new()
            {
                Name = "BiSweat Dune Minimal Half-Zip",
                Slug = "bisweat-dune-minimal-half-zip",
                Sku = "BSW-HZ-022",
                CategoryId = catMap["half-zip"],
                ShortDescription = "Taş beji tonal mat fermuarlı, minimal nakışlı günlük spor half-zip.",
                Description = "Şehir yaşamı ile aktif günler arasında köprü kuran Dune Minimal Half-Zip, dik duran yumuşak yakası ve net kalıbıyla seçkin bir görünüm verir.",
                Price = 1860m,
                OriginalPrice = null,
                ColorName = "Taş Beji",
                ColorHex = "#CFC3B1",
                FitType = "Regular",
                FabricWeightGsm = 395,
                FabricComposition = "%95 Organik Pamuk, %5 Elastan",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 30,
                ImageUrl = "/images/products/prod-sand-halfzip.jpg",
                BadgeText = "Yeni Sezon",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-14)
            },
            new()
            {
                Name = "BiSweat Harbor Tech Half-Zip",
                Slug = "bisweat-harbor-tech-half-zip",
                Sku = "BSW-HZ-023",
                CategoryId = catMap["half-zip"],
                ShortDescription = "Lacivert ergonomik omuz dikişli, nefes alan teknik yarım fermuar sweatshirt.",
                Description = "Sahil koşularında esintiyi kesen sıkı dokulu dış yüzey. Fermuar içi çene koruma bandı ile sürtünmesiz kullanım sunar.",
                Price = 2040m,
                OriginalPrice = null,
                ColorName = "Gece Lacivert",
                ColorHex = "#1E2A3A",
                FitType = "Athletic Fit",
                FabricWeightGsm = 360,
                FabricComposition = "%80 Pamuk, %20 Teknik Polyester",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 22,
                ImageUrl = "/images/products/prod-navy-halfzip.jpg",
                BadgeText = "Performans",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-12)
            },
            new()
            {
                Name = "BiSweat Stone Loft Boxy Half-Zip",
                Slug = "bisweat-stone-loft-boxy-half-zip",
                Sku = "BSW-HZ-024",
                CategoryId = catMap["half-zip"],
                ShortDescription = "Taş beji kutu kesim, 420 GSM kalın pamuklu oversize half-zip.",
                Description = "Geniş omuz kesimi ve kısa gövde oranıyla modern spor sokak stilini yansıtır. Gizli yan cepler günlük eşyalarınızı düzenli tutar.",
                Price = 1940m,
                OriginalPrice = 2140m,
                ColorName = "Taş Beji",
                ColorHex = "#CFC3B1",
                FitType = "Oversize",
                FabricWeightGsm = 420,
                FabricComposition = "%100 Organik 3 İplik Pamuk",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 17,
                ImageUrl = "/images/products/prod-sand-halfzip.jpg",
                BadgeText = "420 GSM",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-11)
            },
            new()
            {
                Name = "BiSweat Deep Navy Sprint Half-Zip",
                Slug = "bisweat-deep-navy-sprint-half-zip",
                Sku = "BSW-HZ-025",
                CategoryId = catMap["half-zip"],
                ShortDescription = "Yüksek tempolu antrenmanlar için hafif ve esnek lacivert sprint half-zip.",
                Description = "345 GSM hafif performans kumaşıyla hareketi hızlandırır. Hızlı kuruyan elyaf karışımı terleme sonrası serinlik hissini önler.",
                Price = 1880m,
                OriginalPrice = null,
                ColorName = "Gece Lacivert",
                ColorHex = "#1E2A3A",
                FitType = "Athletic Fit",
                FabricWeightGsm = 345,
                FabricComposition = "%74 Pamuk, %22 Polyester, %4 Elastan",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 33,
                ImageUrl = "/images/products/prod-navy-halfzip.jpg",
                BadgeText = null,
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            },
            new()
            {
                Name = "BiSweat Oat Trail Quarter-Zip",
                Slug = "bisweat-oat-trail-quarter-zip",
                Sku = "BSW-HZ-026",
                CategoryId = catMap["half-zip"],
                ShortDescription = "Taş beji doğa yürüyüşü ve hafta sonu sporları için sıcak iç dokulu half-zip.",
                Description = "Sabah doğa yürüyüşleri ve kamp molaları için şardonlu sıcak iç yüzey. Formunu bozmayan ribana etek ucu soğuk havayı dışarıda tutar.",
                Price = 1890m,
                OriginalPrice = null,
                ColorName = "Taş Beji",
                ColorHex = "#CFC3B1",
                FitType = "Regular",
                FabricWeightGsm = 410,
                FabricComposition = "%94 Pamuk, %6 Elastan",
                AvailableSizes = "S,M,L,XL",
                StockQuantity = 20,
                ImageUrl = "/images/products/prod-sand-halfzip.jpg",
                BadgeText = "Outdoor",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-8)
            },

            // Antrenman (+6)
            new()
            {
                Name = "BiSweat Kinetic Melange Full-Zip",
                Slug = "bisweat-kinetic-melange-full-zip",
                Sku = "BSW-TR-027",
                CategoryId = catMap["antrenman"],
                ShortDescription = "Gri melanj tam fermuarlı, nefes alan yan panelli fonksiyonel antrenman üstü.",
                Description = "HIIT ve ağırlık antrenmanları sırasında kolayca çıkarılabilen tam boy mat fermuar. Yan antrasit paneller ısı transferini hızlandırır.",
                Price = 1890m,
                OriginalPrice = 2090m,
                ColorName = "Gri Melanj",
                ColorHex = "#A5A9AE",
                FitType = "Athletic Fit",
                FabricWeightGsm = 340,
                FabricComposition = "%72 Pamuk, %24 Performans Polyester, %4 Elastan",
                AvailableSizes = "XS,S,M,L,XL,XXL",
                StockQuantity = 36,
                ImageUrl = "/images/products/prod-melange-tech.jpg",
                BadgeText = "İndirim",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            },
            new()
            {
                Name = "BiSweat Pulse Carbon Tech Sweat",
                Slug = "bisweat-pulse-carbon-tech-sweat",
                Sku = "BSW-TR-028",
                CategoryId = catMap["antrenman"],
                ShortDescription = "Karbon siyah 4 yönlü esneyen teknik kumaşlı yüksek tempo antrenman sweatshirtü.",
                Description = "Dinamik esneme ve sprint seanslarında vücudu saran ancak sıkmayan kalıp. Düz kilit dikiş teknolojisi ciltte tahrişi önler.",
                Price = 1920m,
                OriginalPrice = null,
                ColorName = "Karbon Siyah",
                ColorHex = "#17191C",
                FitType = "Athletic Fit",
                FabricWeightGsm = 350,
                FabricComposition = "%76 Pamuk, %20 Polyester, %4 Elastan",
                AvailableSizes = "S,M,L,XL",
                StockQuantity = 28,
                ImageUrl = "/images/products/prod-carbon-hoodie.jpg",
                BadgeText = "4-Way Stretch",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-13)
            },
            new()
            {
                Name = "BiSweat Velocity Ash Zip Hoodie",
                Slug = "bisweat-velocity-ash-zip-hoodie",
                Sku = "BSW-TR-029",
                CategoryId = catMap["antrenman"],
                ShortDescription = "Gri melanj hafif performans fermuarlı üst, reflektif göğüs baskılı.",
                Description = "Sabah erken saatlerde yapılan pist çalışmaları için yüksek görünürlüklü detaylar ve ultra hafif nefes alan örgü yapı.",
                Price = 1840m,
                OriginalPrice = null,
                ColorName = "Gri Melanj",
                ColorHex = "#A5A9AE",
                FitType = "Athletic Fit",
                FabricWeightGsm = 330,
                FabricComposition = "%70 Pamuk, %26 Polyester, %4 Elastan",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 35,
                ImageUrl = "/images/products/prod-melange-tech.jpg",
                BadgeText = "Hafif",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-12)
            },
            new()
            {
                Name = "BiSweat Stride Navy Motion Top",
                Slug = "bisweat-stride-navy-motion-top",
                Sku = "BSW-TR-030",
                CategoryId = catMap["antrenman"],
                ShortDescription = "Gece laciverti nem kontrolü sağlayan, kol altı havalandırmalı antrenman üstü.",
                Description = "Uzun mesafe koşucularının geri bildirimleriyle geliştirilen Stride Motion Top, teri hızla buharlaştırır ve rüzgârda üşümeyi engeller.",
                Price = 1910m,
                OriginalPrice = 2150m,
                ColorName = "Gece Lacivert",
                ColorHex = "#1E2A3A",
                FitType = "Athletic Fit",
                FabricWeightGsm = 345,
                FabricComposition = "%78 Pamuk, %18 Polyester, %4 Elastan",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 24,
                ImageUrl = "/images/products/prod-navy-halfzip.jpg",
                BadgeText = "Koşu Serisi",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-11)
            },
            new()
            {
                Name = "BiSweat Circuit Ember Dry Sweat",
                Slug = "bisweat-circuit-ember-dry-sweat",
                Sku = "BSW-TR-031",
                CategoryId = catMap["antrenman"],
                ShortDescription = "Kinetik turuncu hızlı kuruyan teknik kumaş, istasyon antrenmanı sweatshirtü.",
                Description = "Cross-training ve kondisyon derslerinde enerjinizi yansıtan canlı ton. Esnek ribana bilekler antrenman sırasında yukarı kaymaz.",
                Price = 1870m,
                OriginalPrice = null,
                ColorName = "Kinetik Turuncu",
                ColorHex = "#D94E28",
                FitType = "Regular",
                FabricWeightGsm = 360,
                FabricComposition = "%80 Pamuk, %20 Dry-Tech Polyester",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 22,
                ImageUrl = "/images/products/prod-ember-hoodie.jpg",
                BadgeText = "Dry-Tech",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-9)
            },
            new()
            {
                Name = "BiSweat Tempo Grey Gym Zip",
                Slug = "bisweat-tempo-grey-gym-zip",
                Sku = "BSW-TR-032",
                CategoryId = catMap["antrenman"],
                ShortDescription = "Gri melanj çift fermuar cepli, salon ve açık hava antrenman ceketi.",
                Description = "Telefon ve kulaklık kutusu için güvenli fermuarlı yan cepler. Günlük spor çantanızın vazgeçilmez orta katmanı.",
                Price = 1950m,
                OriginalPrice = null,
                ColorName = "Gri Melanj",
                ColorHex = "#A5A9AE",
                FitType = "Regular",
                FabricWeightGsm = 355,
                FabricComposition = "%75 Pamuk, %22 Polyester, %3 Elastan",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 30,
                ImageUrl = "/images/products/prod-melange-tech.jpg",
                BadgeText = "Çok Satan",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-7)
            },

            // Oversize (+6)
            new()
            {
                Name = "BiSweat Concrete 450 Drop Crew",
                Slug = "bisweat-concrete-450-drop-crew",
                Sku = "BSW-OV-033",
                CategoryId = catMap["oversize"],
                ShortDescription = "Yosun haki 450 GSM ekstra ağır, düşük omuzlu sokak-spor oversize crewneck.",
                Description = "Mimari hatlara sahip 450 GSM yoğun dokuma. Kalın bel ve bilek ribanaları sayesinde vücuttan ayrı, heykelsi bir oversize duruş yakalar.",
                Price = 1860m,
                OriginalPrice = 2090m,
                ColorName = "Yosun Haki",
                ColorHex = "#414D3B",
                FitType = "Oversize",
                FabricWeightGsm = 450,
                FabricComposition = "%100 Ekstra Ağır 3 İplik Pamuk",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 25,
                ImageUrl = "/images/products/prod-moss-oversize.jpg",
                BadgeText = "450 GSM",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            },
            new()
            {
                Name = "BiSweat Raw Chalk Boxy Crew",
                Slug = "bisweat-raw-chalk-boxy-crew",
                Sku = "BSW-OV-034",
                CategoryId = catMap["oversize"],
                ShortDescription = "Ham kırık beyaz geniş kalıp, göğüs baskılı 430 GSM kutu kesim sweatshirt.",
                Description = "Kısa tutulan gövde ve geniş kol hacmiyle modern sokak oranlarını yakalar. Yıkama sonrası formunu koruyan ön çekmeli kumaş.",
                Price = 1740m,
                OriginalPrice = null,
                ColorName = "Kırık Beyaz",
                ColorHex = "#ECEAE4",
                FitType = "Oversize",
                FabricWeightGsm = 430,
                FabricComposition = "%100 Organik 3 İplik Pamuk",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 29,
                ImageUrl = "/images/products/prod-chalk-crewneck.jpg",
                BadgeText = "Boxy Fit",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-14)
            },
            new()
            {
                Name = "BiSweat Shadow 440 Boxy Hoodie",
                Slug = "bisweat-shadow-440-boxy-hoodie",
                Sku = "BSW-OV-035",
                CategoryId = catMap["oversize"],
                ShortDescription = "Karbon siyah kordonsuz sade yaka, 440 GSM ağır kutu kesim oversize hoodie.",
                Description = "Minimalist sokak spor estetiği. Geniş kapüşonu ve yüksek gramajlı gövdesiyle tek başına güçlü bir katman oluşturur.",
                Price = 2090m,
                OriginalPrice = 2350m,
                ColorName = "Karbon Siyah",
                ColorHex = "#17191C",
                FitType = "Oversize",
                FabricWeightGsm = 440,
                FabricComposition = "%100 Ağır 3 İplik Şardonlu Pamuk",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 20,
                ImageUrl = "/images/products/prod-carbon-hoodie.jpg",
                BadgeText = "Sınırlı Seri",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-12)
            },
            new()
            {
                Name = "BiSweat Indigo Acid Wash Hoodie",
                Slug = "bisweat-indigo-acid-wash-hoodie",
                Sku = "BSW-OV-036",
                CategoryId = catMap["oversize"],
                ShortDescription = "Kobalt mavi özel yıkama efektli, 430 GSM oversize sokak hoodie.",
                Description = "Her parçada benzersiz doku oluşturan doğal taş yıkama bitişi. Kalın ribana detayları ve geniş omuz kesimi ile zahmetsiz stil.",
                Price = 1990m,
                OriginalPrice = null,
                ColorName = "Kobalt Mavi",
                ColorHex = "#395273",
                FitType = "Oversize",
                FabricWeightGsm = 430,
                FabricComposition = "%100 Özel Yıkamalı 3 İplik Pamuk",
                AvailableSizes = "S,M,L,XL",
                StockQuantity = 14,
                ImageUrl = "/images/products/prod-cobalt-hoodie.jpg",
                BadgeText = "Washed",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            },
            new()
            {
                Name = "BiSweat Sand Archive Oversize Zip",
                Slug = "bisweat-sand-archive-oversize-zip",
                Sku = "BSW-OV-037",
                CategoryId = catMap["oversize"],
                ShortDescription = "Taş beji düşük omuzlu, kalın yakalı 425 GSM oversize yarım fermuar.",
                Description = "Arşiv spor giyim çizgilerini modern oversize oranlarla birleştirir. Katmanlı kombinler için ideal geniş gövde kesimi.",
                Price = 1910m,
                OriginalPrice = 2120m,
                ColorName = "Taş Beji",
                ColorHex = "#CFC3B1",
                FitType = "Oversize",
                FabricWeightGsm = 425,
                FabricComposition = "%100 Organik Pamuk",
                AvailableSizes = "XS,S,M,L,XL",
                StockQuantity = 26,
                ImageUrl = "/images/products/prod-sand-halfzip.jpg",
                BadgeText = "Arşiv",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-8)
            },
            new()
            {
                Name = "BiSweat Moss Studio Heavy Hoodie",
                Slug = "bisweat-moss-studio-heavy-hoodie",
                Sku = "BSW-OV-038",
                CategoryId = catMap["oversize"],
                ShortDescription = "Yosun haki 440 GSM ağır dokulu, çift dikişli oversize günlük sweatshirt.",
                Description = "BiSweat stüdyosunun imza rengi yosun haki, en yüksek gramajlı oversize kalıp ile buluşuyor. Uzun ömürlü form ve maksimum konfor.",
                Price = 1880m,
                OriginalPrice = null,
                ColorName = "Yosun Haki",
                ColorHex = "#414D3B",
                FitType = "Oversize",
                FabricWeightGsm = 440,
                FabricComposition = "%100 Ağır 3 İplik Pamuk",
                AvailableSizes = "S,M,L,XL,XXL",
                StockQuantity = 28,
                ImageUrl = "/images/products/prod-moss-oversize.jpg",
                BadgeText = "440 GSM",
                IsFeatured = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-6)
            }
        };

        var toAdd = extraProducts.Where(p => !existingSkus.Contains(p.Sku)).ToList();
        if (toAdd.Count > 0)
        {
            db.Products.AddRange(toAdd);
            db.SaveChanges();
        }
    }

    private static void SeedLicensedBjkProduct(AppDbContext db)
    {
        var hoodieCatId = db.Categories
            .Where(c => c.Slug == "kapusonlu-hoodie")
            .Select(c => c.Id)
            .FirstOrDefault();

        if (hoodieCatId == 0) return;

        bool changed = false;

        if (!db.Products.Any(p => p.Sku == "BSW-BJK-1903"))
        {
            db.Products.Add(new Product
            {
                Name = "BiSweat × Beşiktaş 1903 Lisanslı Hoodie",
                Slug = "bisweat-besiktas-1903-lisansli-hoodie",
                Sku = "BSW-BJK-1903",
                CategoryId = hoodieCatId,
                ShortDescription = "Resmi lisanslı Beşiktaş 1903 özel seri. 440 GSM mat siyah 3 iplik pamuk, omuzdan manşete beyaz şerit ve nakış arma.",
                Description = "Siyahın gücü, beyazın asaleti. BiSweat × Beşiktaş 1903 Lisanslı Özel Seri Hoodie; stadyum atmosferini günlük spor stiline taşıyan 440 GSM ekstra ağır %100 organik 3 iplik pamuk kumaştan üretildi. Omuzdan manşete uzanan kontrast beyaz biye detayı, çift katmanlı yapısal kapüşonu, sol göğüste yüksek yoğunluklu nakış BJK 1903 arması ve sağ göğüste BiSweat logosu ile sınırlı sayıda sunulur.",
                Price = 2490m,
                OriginalPrice = 2890m,
                ColorName = "Siyah / Beyaz",
                ColorHex = "#111315",
                FitType = "Oversize",
                FabricWeightGsm = 440,
                FabricComposition = "%100 Organik 3 İplik Ağır Pamuk (440 GSM)",
                AvailableSizes = "XS,S,M,L,XL,XXL",
                StockQuantity = 40,
                ImageUrl = "/images/products/prod-bjk-hoodie.jpg",
                BadgeText = "Lisanslı Seri",
                IsFeatured = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddMinutes(-2)
            });
            changed = true;
        }

        if (!db.Products.Any(p => p.Sku == "BSW-BJK-1903W"))
        {
            db.Products.Add(new Product
            {
                Name = "BiSweat × Beşiktaş 1903 Beyaz Lisanslı Hoodie",
                Slug = "bisweat-besiktas-1903-beyaz-lisansli-hoodie",
                Sku = "BSW-BJK-1903W",
                CategoryId = hoodieCatId,
                ShortDescription = "Resmi lisanslı Beşiktaş 1903 beyaz özel seri. 440 GSM kırık beyaz pamuk, kontrast siyah omuz şeridi ve nakış BJK arması.",
                Description = "Beyazın gücü, siyahın keskinliğiyle buluştu. BiSweat × Beşiktaş 1903 Beyaz Lisanslı Hoodie; 440 GSM ekstra ağır %100 organik 3 iplik pamuk kumaşı, omuzdan manşete uzanan mat siyah şerit detayları, sol göğüste orijinal BJK 1903 nakış arması ve sağ göğüste siyah BiSweat logosuyla özel koleksiyon parçası olarak tasarlandı.",
                Price = 2490m,
                OriginalPrice = 2890m,
                ColorName = "Beyaz / Siyah",
                ColorHex = "#F4F3EF",
                FitType = "Oversize",
                FabricWeightGsm = 440,
                FabricComposition = "%100 Organik 3 İplik Ağır Pamuk (440 GSM)",
                AvailableSizes = "XS,S,M,L,XL,XXL",
                StockQuantity = 40,
                ImageUrl = "/images/products/prod-bjk-white-hoodie.jpg",
                BadgeText = "Yeni Beyaz Seri",
                IsFeatured = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            changed = true;
        }

        if (changed)
            db.SaveChanges();
    }

    private static void SeedCustomerUsers(AppDbContext db)
    {
        if (db.CustomerUsers.Any())
        {
            db.Database.ExecuteSqlRaw("""
                UPDATE "CustomerUsers" SET "Phone" = '123456' WHERE "Phone" IN ('0532 418 22 90', '0541 809 14 35', '0555 312 67 18');
                UPDATE "Orders" SET "CustomerPhone" = '123456' WHERE "CustomerPhone" IN ('0532 418 22 90', '0541 809 14 35', '0555 312 67 18');
                """);
            return;
        }

        var sampleUsers = new List<CustomerUser>
        {
            new()
            {
                FullName = "Kerem Arslan",
                Email = "kerem.arslan@example.com",
                PasswordHash = PasswordService.HashPassword("BiSweat123!"),
                Phone = "123456",
                City = "İstanbul",
                District = "Kadıköy",
                Address = "Caferağa Mah. Moda Cad. No:48 D:6",
                CreatedAt = DateTime.UtcNow.AddDays(-18)
            },
            new()
            {
                FullName = "Selin Demirtaş",
                Email = "selin.d@example.com",
                PasswordHash = PasswordService.HashPassword("BiSweat123!"),
                Phone = "123456",
                City = "Ankara",
                District = "Çankaya",
                Address = "Tunalı Hilmi Cad. Bülten Sok. No:12 D:4",
                CreatedAt = DateTime.UtcNow.AddDays(-12)
            },
            new()
            {
                FullName = "Emre Kaya",
                Email = "emre.kaya@example.com",
                PasswordHash = PasswordService.HashPassword("BiSweat123!"),
                Phone = "123456",
                City = "İzmir",
                District = "Karşıyaka",
                Address = "Bostanlı Mah. Cemal Gürsel Cad. No:204 D:9",
                CreatedAt = DateTime.UtcNow.AddDays(-6)
            }
        };

        db.CustomerUsers.AddRange(sampleUsers);
        db.SaveChanges();
    }

    private static void SeedBankApplications(AppDbContext db)
    {
        if (db.BankApplications.Any())
            return;

        db.BankApplications.Add(new BankApplication
        {
            ApplicationNumber = "TB-BSV-2026-4102",
            ProductType = "Tosun World Platinum Kart",
            ApplicantName = "Kerem Arslan",
            RequestedAmount = 75000m,
            TermMonths = 0,
            MonthlyInstallment = 0m,
            Summary = "75.000 ₺ Limit · Adrese Teslim",
            Status = "Onaylandı",
            CreatedAt = DateTime.UtcNow.AddDays(-5)
        });
        db.SaveChanges();
    }

    private static void EnsureOrderCouponColumns(AppDbContext db)
    {
        try
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) conn.Open();
            var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info('Orders');";
                using var reader = cmd.ExecuteReader();
                while (reader.Read()) cols.Add(reader.GetString(1));
            }
            if (!cols.Contains("DiscountAmount"))
                db.Database.ExecuteSqlRaw("ALTER TABLE \"Orders\" ADD COLUMN \"DiscountAmount\" TEXT NOT NULL DEFAULT '0';");
            if (!cols.Contains("CouponCode"))
                db.Database.ExecuteSqlRaw("ALTER TABLE \"Orders\" ADD COLUMN \"CouponCode\" TEXT NULL;");
        }
        catch { }
    }

    private static void SeedCoupons(AppDbContext db)
    {
        if (db.Coupons.Any()) return;

        db.Coupons.AddRange(
            new Coupon
            {
                Code = "KARTAL1903",
                Description = "Beşiktaş Lisanslı Seri & Tüm Sweatshirtlerde %15 İndirim",
                DiscountType = "Percent",
                DiscountValue = 15m,
                MinOrderAmount = 1500m,
                MaxUses = 500,
                ExpiresAt = DateTime.UtcNow.AddMonths(6),
                IsActive = true
            },
            new Coupon
            {
                Code = "BISWEAT15",
                Description = "BiSweat Hareket Kulübü %15 İndirim Kuponu",
                DiscountType = "Percent",
                DiscountValue = 15m,
                MinOrderAmount = 1000m,
                MaxUses = 1000,
                ExpiresAt = DateTime.UtcNow.AddMonths(6),
                IsActive = true
            },
            new Coupon
            {
                Code = "HOSGELDIN",
                Description = "İlk Siparişe Özel Anında 250 TL İndirim",
                DiscountType = "Fixed",
                DiscountValue = 250m,
                MinOrderAmount = 1200m,
                MaxUses = 1000,
                ExpiresAt = DateTime.UtcNow.AddMonths(6),
                IsActive = true
            }
        );
        db.SaveChanges();
    }

    private static void SeedProductReviews(AppDbContext db)
    {
        if (db.ProductReviews.Any()) return;

        var bjkBlack = db.Products.FirstOrDefault(p => p.Sku == "BSW-BJK-1903");
        var bjkWhite = db.Products.FirstOrDefault(p => p.Sku == "BSW-BJK-1903W");
        var carbon = db.Products.FirstOrDefault(p => p.Sku == "BSW-HD-001");
        var chalk = db.Products.FirstOrDefault(p => p.Sku == "BSW-CR-002");

        var list = new List<ProductReview>();
        if (bjkBlack != null)
        {
            list.Add(new ProductReview { ProductId = bjkBlack.Id, CustomerName = "Kerem Arslan", CustomerEmail = "kerem.arslan@example.com", Rating = 5, FitFeedback = "Tam Kalıp", Comment = "440 GSM kumaşın tokluğu muhteşem, BJK 1903 nakış arması ve beyaz kol şeritleri çok kaliteli duruyor.", IsVerifiedBuyer = true, CreatedAt = DateTime.UtcNow.AddDays(-2) });
            list.Add(new ProductReview { ProductId = bjkBlack.Id, CustomerName = "Mert Yılmaz", CustomerEmail = "mert.yilmaz@example.com", Rating = 5, FitFeedback = "Bol", Comment = "Oversize duruşu tam istediğim gibi. Maç günlerinde de günlük sporda da giyiyorum.", IsVerifiedBuyer = false, CreatedAt = DateTime.UtcNow.AddDays(-1) });
        }
        if (bjkWhite != null)
        {
            list.Add(new ProductReview { ProductId = bjkWhite.Id, CustomerName = "Selin Demirtaş", CustomerEmail = "selin.d@example.com", Rating = 5, FitFeedback = "Tam Kalıp", Comment = "Beyaz rengin üstünde siyah şeritler harika duruyor, iç göstermeyen kalın bir pamuk dokusu var.", IsVerifiedBuyer = true, CreatedAt = DateTime.UtcNow.AddDays(-1) });
        }
        if (carbon != null)
        {
            list.Add(new ProductReview { ProductId = carbon.Id, CustomerName = "Kerem Arslan", CustomerEmail = "kerem.arslan@example.com", Rating = 5, FitFeedback = "Tam Kalıp", Comment = "İki kez yıkadım, ne çekme yaptı ne de formu bozuldu. Kapüşonu gerçekten dik duruyor.", IsVerifiedBuyer = true, CreatedAt = DateTime.UtcNow.AddDays(-4) });
        }
        if (chalk != null)
        {
            list.Add(new ProductReview { ProductId = chalk.Id, CustomerName = "Emre Kaya", CustomerEmail = "emre.kaya@example.com", Rating = 4, FitFeedback = "Bol", Comment = "Kumaş kalitesi harika, biraz rahat kesim olduğu için dar sevenler bir beden küçük alabilir.", IsVerifiedBuyer = true, CreatedAt = DateTime.UtcNow.AddDays(-3) });
        }

        if (list.Count > 0)
        {
            db.ProductReviews.AddRange(list);
            db.SaveChanges();
        }
    }

    private static void SeedSiteSettings(AppDbContext db)
    {
        if (db.SiteSettings.Any()) return;

        db.SiteSettings.Add(new SiteSettings
        {
            AnnouncementText = "2.500 TL üzeri siparişlerde ücretsiz hızlı kargo",
            AnnouncementSubtext = "420 GSM 3 İplik Ağır Pamuk Koleksiyonu",
            FreeShippingThreshold = 2500m,
            StandardShippingFee = 119m,
            DropBannerEnabled = true,
            DropTitle = "BiSweat × Beşiktaş 1903 Sınırlı Seri Drop",
            DropSubtitle = "440 GSM nakış armalı siyah & beyaz lisanslı seri sınırlı stokla yayında.",
            DropTargetDateUtc = DateTime.UtcNow.AddDays(3),
            UpdatedAt = DateTime.UtcNow
        });
        db.SaveChanges();
    }

    private static void SeedActivityLogs(AppDbContext db)
    {
        if (db.AdminActivityLogs.Any()) return;

        db.AdminActivityLogs.AddRange(
            new AdminActivityLog
            {
                AdminEmail = "admin@bisweat.com",
                ActionType = "Sistem",
                EntityName = "BiSweat Mağaza",
                Details = "Mağaza ayarları, kupon motoru ve 40 ürünlük sezon kataloğu başlatıldı.",
                CreatedAt = DateTime.UtcNow.AddHours(-5)
            },
            new AdminActivityLog
            {
                AdminEmail = "admin@bisweat.com",
                ActionType = "Kupon",
                EntityName = "KARTAL1903",
                Details = "Beşiktaş 1903 lisanslı serisi için %20 indirim kuponu aktif edildi.",
                CreatedAt = DateTime.UtcNow.AddHours(-3)
            },
            new AdminActivityLog
            {
                AdminEmail = "admin@bisweat.com",
                ActionType = "Ürün",
                EntityName = "BSW-BJK-1903W",
                Details = "BiSweat × Beşiktaş 1903 Lisanslı Beyaz Hoodie vitrin ürünü olarak yayınlandı.",
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            }
        );
        db.SaveChanges();
    }
}
