# BiSweat — Spor Sweatshirt Tasarım & E-Ticaret Platformu

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/Edsasef/BiSweat)

**BiSweat**, ASP.NET Core MVC (.NET 10) ve yerel SQLite veritabanı ile geliştirilmiş uçtan uca bir spor sweatshirt e-ticaret platformudur.

## Öne Çıkan Özellikler

- **Koleksiyon & Çoklu Filtreleme (`/Koleksiyon`):** 40+ ürün, kategori/renk/kalıp/beden/fiyat aralığı filtreleri, sıralama ve açılır arama çekmecesi.
- **BiSweat × Beşiktaş 1903 Açılış Ekranı:** Sesli 3D lansman videosu ve çift yönlü perde animasyonlu giriş.
- **BiSweat Tasarım Stüdyosu (`/Tasarim`):** HTML5 Canvas üzerinde canlı sweatshirt tasarımı (Hoodie, Crewneck, Half-Zip, 8 renk, kol şeridi, göğüs/sırt yazısı, numara, özel logo yükleme), PNG indirme ve doğrudan sepete ekleme.
- **Akıllı Beden Önerici, Favoriler & Yorumlar:** Boy/kilo/kalıp tercihine göre beden önerisi, AJAX favorilerim (`/Favoriler`), stok gelince haber ver, yıldızlı yorumlar ve otomatik *Doğrulanmış Alıcı* rozeti.
- **İndirim Kuponu Motoru:** Hazır kuponlar (`KARTAL1903`, `BISWEAT15`, `HOSGELDIN`) ile sepette ve ödeme portalında anlık indirim.
- **BiSweat Güvenli Ödeme Portalı & Tosun Bank Mobil (`/GuvenliOdeme`, `/TosunBank`):** Bağımsız sanal POS ekranı, canlı QR/polling destekli 3D Secure mobil onay ve Tosun Bank mobil bankacılık arayüzü.
- **Gömülü Admin Paneli (`/Admin`):**
  - Chart.js satış/kategori/en çok satan/sipariş durumu grafikleri ve yazdırılabilir **Yönetici Raporu (PDF)**
  - UTF-8 CSV (Excel) sipariş ve stok dışa aktarma
  - Hızlı satır içi fiyat/stok güncelleme, toplu sezon indirimi ve kritik stok takviyesi
  - Mini CRM üye profili, kupon ve yorum moderasyonu, Tosun Bank başvuru yönetimi
  - Canlı **Mağaza & Drop Geri Sayım Ayarları** (`/Admin/Settings`)
  - Otomatik **İşlem & Güvenlik Günlüğü** (`/Admin/ActivityLogs`)
  - QR doğrulamalı **E-Arşiv Fatura (PDF)** ve **BiSweat Express Kargo Etiketi** yazdırma

## Kurulum ve Çalıştırma

### Gereksinimler
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Başlatma
```bash
dotnet build -c Release
dotnet run -c Release --urls http://0.0.0.0:5088
```
Windows üzerinde doğrudan çift tıklayarak başlatmak için `baslat.bat` dosyasını kullanabilirsiniz. İlk açılışta `Data/bisweat.db` veritabanı otomatik oluşturulur ve örnek verilerle doldurulur.

## Demo Hesapları

| Rol | E-posta | Şifre |
| --- | --- | --- |
| **Admin** | `admin@bisweat.com` | `BiSweat2026!` |
| **Müşteri 1** | `kerem.arslan@example.com` | `BiSweat123!` |
| **Müşteri 2** | `selin.d@example.com` | `BiSweat123!` |
| **Müşteri 3** | `emre.kaya@example.com` | `BiSweat123!` |

## Teknoloji Yığını

- **Backend:** ASP.NET Core 10 MVC, Entity Framework Core 10, SQLite
- **Frontend:** Razor Views, Modern Vanilla CSS/JS, HTML5 Canvas, Chart.js
