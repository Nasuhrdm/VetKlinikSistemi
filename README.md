# 🐾 Erdem Veterinerlik — Veteriner Klinik Yönetim Sistemi (`VetKlinikSistemi`)

**Sakarya Üniversitesi — Bilişim Sistemleri Mühendisliği**  
**Öğrenci:** Nasuh Erdem (`B241200039`)  

**Erdem Veterinerlik (VetKlinikSistemi)**; veteriner kliniklerinin muayene, aşılama, randevu planlama, hekim çalışma takvimi, hasta geçmişi ve klinik gelir/performans raporlama süreçlerini tek çatı altında yöneten **ASP.NET Core MVC** tabanlı web uygulamasıdır.

---

## 🚀 Kullanılan Teknolojiler ve Mimari

* **Backend:** ASP.NET Core MVC (.NET), C#
* **Veritabanı & ORM:** Microsoft SQL Server, Entity Framework Core (Code-First & Migrations)
* **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Rol Bazlı Erişim Kontrolü: `Admin`, `Veteriner`, `Uye`)
* **API & Veri Sorgulama:** RESTful API (`[ApiController]`), LINQ (`GroupBy`, `Include`, `Where`, `Sum`, `Count`)
* **Frontend:** Razor Views (`.cshtml`), Bootstrap 5, JavaScript (`fetch` API)

---

## 👥 Kullanıcı Rolleri ve Özellikler

### 1. Yönetici (`Admin`)
* **Klinik Yönetimi:** Klinik adı, adres, telefon ve genel açılış/kapanış saatlerini güncelleme.
* **Hizmet Yönetimi (CRUD):** Muayene, aşı, görüntüleme ve operasyon hizmetlerinin süre ve ücret bilgilerini tanımlama/düzenleme.
* **Veteriner Hekim Yönetimi:** Sisteme yeni hekim hesabı tanımlama, uzmanlık alanı ve verebileceği hizmetleri eşleştirme, haftalık müsaitlik gün/saat aralıklarını belirleme.
* **İstatistik & Raporlama Paneli:** Gerçekleşen/beklenen gelir analizleri, hizmet bazlı talep dağılımları, hekim performans özeti ve hasta tür istatistikleri.
* **Canlı REST API Test Konsolu:** API uç noktalarını arayüz üzerinden tek tıkla sorgulama ve JSON çıktısını inceleme.

### 2. Veteriner Hekim (`Veteriner`)
* **Randevu Yönetimi:** Kendisine gelen randevu taleplerini onaylama veya reddetme.
* **Muayene & Klinik Kayıt:** Onaylanan randevuları tamamlarken muayene notu girme, evcil hayvanın güncel kilosunu otomatik güncelleme ve yeni aşı kaydı oluşturma.
* **Hasta Tıbbi Geçmişi:** Hastanın geçmiş tüm muayene notlarını, aşı takvimini ve güncel bilgilerini tek ekrandan görüntüleme.
* **Çalışma Takvimi:** Haftalık çalışma gün ve saat dilimlerini görüntüleme.

### 3. Üye / Evcil Hayvan Sahibi (`Uye`)
* **Evcil Hayvan Profili (CRUD):** Sahip olunan evcil hayvanların tür, ırk, doğum tarihi, kilo bilgilerini ve tıbbi/aşı geçmişini takip etme.
* **Çevrimiçi Randevu Alma:** Seçilen hizmete uygun hekimleri ve hekimin çalışma saatlerine göre dolu/müsait slotları gerçek zamanlı görerek çakışmasız randevu oluşturma.
* **Randevu Takibi:** Geçmiş ve yaklaşan randevuları listeleme, bekleyen/onaylı randevuları iptal edebilme.

---

## 🔌 REST API Uç Noktaları (`ClinicApiController`)

| HTTP Metodu | Uç Nokta (Endpoint) | Açıklama |
| :--- | :--- | :--- |
| `GET` | `/api/ClinicApi/veterinarians` | Tüm veteriner hekimleri, uzmanlıklarını, verdikleri hizmetleri ve çalışma günlerini döndürür (`?specialty=` ve `?serviceId=` filtrelerini destekler). |
| `GET` | `/api/ClinicApi/available-vets?date=2026-12-02` | Belirtilen tarihte çalışma takvimi uygun olan hekimleri ve o günkü aktif randevu yoğunluklarını listeler. |
| `GET` | `/api/ClinicApi/appointments` | Sistemdeki randevuları durum (`?status=`), hekim (`?vetId=`) ve tarih (`?date=`) parametreleriyle filtreler. |
| `GET` | `/api/ClinicApi/stats` | Toplam randevu, gerçekleşen gelir, durum dağılımı, hizmet popülerliği ve hasta tür istatistiklerini JSON olarak döndürür. |

---

## 🔐 Varsayılan Test Hesapları

Uygulama ilk kez çalıştırıldığında `DbInitializer` otomatik olarak rolleri, örnek hizmetleri ve varsayılan hesapları oluşturur:

| Rol | E-posta | Şifre |
| :--- | :--- | :--- |
| **Admin** | `b241200039@sakarya.edu.tr` | `sau` |
| **Veteriner** | `veteriner@sakarya.edu.tr` | `sau` |
| **Üye** | Kayıt Ol (`/Account/Register`) ekranından yeni üye oluşturulabilir | Kullanıcı belirler |

---

## ⚙️ Kurulum ve Çalıştırma

1. Depoyu yerel bilgisayarınıza klonlayın:
   ```bash
   git clone https://github.com/Nasuhrdm/VetKlinikSistemi.git
   ```
2. `VetKlinikSistemi/appsettings.json` dosyasındaki `DefaultConnection` bağlantı dizesini kendi SQL Server örneğinize göre kontrol edin.
3. Package Manager Console veya terminal üzerinden veritabanı migration'larını uygulayın:
   ```bash
   dotnet ef database update --project VetKlinikSistemi
   ```
4. Projeyi çalıştırın:
   ```bash
   dotnet run --project VetKlinikSistemi
   ```
