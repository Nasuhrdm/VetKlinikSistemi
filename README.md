# Erdem Veterinerlik — Veteriner Klinik Yönetim Sistemi, REST API ve MCP Sunucusu

* **Öğrenci Numarası / Adı Soyadı:** b241200039 — Nasuh Erdem
* **Ders Grubu:** 1. Öğretim A Grubu
* **GitHub Deposu:** https://github.com/Nasuhrdm/VetKlinikSistemi

---


**Erdem Veterinerlik (VetKlinikSistemi)**, ASP.NET Core (.NET 10) ve Entity Framework Core tabanlı, çok rollü bir veteriner klinik yönetim uygulamasıdır. Sistem; web arayüzü (MVC), dış istemciler için REST API ve yapay zeka asistanlarının doğrudan klinik verileriyle etkileşime geçmesini sağlayan Model Context Protocol (MCP) sunucusunu tek bir ortak servis katmanı (`IVetClinicService`) üzerinde birleştirir.

---

## Temel Özellikler

* **Rol Tabanlı Yetkilendirme (ASP.NET Core Identity):**
  * **Admin:** Klinik bilgileri, hizmet tanımları, veteriner hekim kadrosu, çalışma saatleri ve genel randevu/istatistik yönetimi.
  * **Veteriner:** Kendisine atanan randevuları görüntüleme, onaylama/reddetme ve muayene notu ekleme.
  * **Üye (`Uye`):** Evcil hayvan profili ve fotoğraf yönetimi, aşı takvimi takibi, uygun saatlere göre çakışma kontrollü randevu oluşturma ve iptal etme.
* **Ortak İş Mantığı Katmanı (`VetClinicService`):** Web arayüzü, REST API ve MCP araçları aynı doğrulama ve çakışma kontrolü kurallarını (mesai saati kontrolü, veteriner ve evcil hayvan bazlı zaman çakışması engeli) kullanır.
* **REST API (`ClinicApiController`):** Veteriner listesi, tarihe göre müsait hekimler, hizmet bazlı boş randevu slotları, aşı geçmişi ve klinik gelir/randevu istatistikleri için JSON uç noktaları.
* **MCP Sunucusu (`/mcp` — Streamable HTTP):** AI ajanlarının kullanıcı adına uygun saatleri sorgulamasını, aşı takvimini kontrol etmesini ve randevu oluşturmasını sağlayan yetkilendirilmiş MCP araçları.

---

## Teknoloji Yığını

* **Backend:** .NET 10, ASP.NET Core MVC & Web API
* **ORM & Veritabanı:** Entity Framework Core, Microsoft SQL Server
* **Kimlik Doğrulama:** ASP.NET Core Identity (Cookie) + Özel MCP Basic Authentication Handler (`McpBasic`)
* **MCP Entegrasyonu:** `ModelContextProtocol.AspNetCore` (Streamable HTTP Transport)
* **Frontend:** Razor Views, Bootstrap 5

---

## Veritabanı ER Diyagramı

![Veritabanı ER Diyagramı](docs/images/er-diagram.png)

---

## Kurulum ve Çalıştırma

1. Depoyu klonlayın:
```bash
git clone https://github.com/Nasuhrdm/VetKlinikSistemi.git
cd VetKlinikSistemi
```
2. Veritabanı bağlantı dizesini kontrol edin: `VetKlinikSistemi/appsettings.json` dosyasındaki `DefaultConnection` alanını yerel SQL Server örneğinize göre düzenleyin.
3. Veritabanı tablolarını oluşturun ve uygulamayı başlatın:
```bash
dotnet ef database update --project ./VetKlinikSistemi
dotnet run --project ./VetKlinikSistemi --urls http://localhost:5055
```
4. Uygulama ilk açılışta `DbInitializer` aracılığıyla varsayılan rolleri (`Admin`, `Veteriner`, `Uye`), örnek klinik verilerini ve yönetici hesabını (`b241200039@sakarya.edu.tr` / `sau`) otomatik oluşturur.

---

## REST API Uç Noktaları (`/api/ClinicApi`)

| Metot | Uç Nokta | Açıklama |
| :--- | :--- | :--- |
| `GET` | `/api/ClinicApi/veterinarians?specialty=&serviceId=` | Uzmanlık alanı ve hizmete göre veteriner hekimleri ve çalışma günlerini listeler. |
| `GET` | `/api/ClinicApi/available-vets?date=YYYY-MM-DD&serviceId=` | Belirtilen tarihte çalışan hekimleri ve aktif randevu sayılarını döndürür. |
| `GET` | `/api/ClinicApi/available-slots?serviceId=1&date=YYYY-MM-DD` | Seçilen hizmet ve tarih için hekim bazlı boş randevu başlangıç saatlerini hesaplar. |
| `GET` | `/api/ClinicApi/pets/{petName}/vaccinations` | Evcil hayvanın geçmiş ve yaklaşan aşı takvimini döndürür. |
| `GET` | `/api/ClinicApi/appointments?status=&vetId=&date=` | Durum, veteriner veya tarihe göre filtrelenmiş randevuları listeler. |
| `GET` | `/api/ClinicApi/stats` | Toplam randevu, tamamlanan ciro, hizmet ve tür dağılımı istatistiklerini döndürür. |

### Örnek REST API İsteği ve Yanıtı

```http
GET http://localhost:5055/api/ClinicApi/stats
```

```json
{
  "totalAppointments": 12,
  "completedRevenue": 4500.00
}
```

---

## MCP Sunucusu Kullanımı (`/mcp`)

MCP uç noktası `McpPolicy` ile korunmaktadır; oturum çerezi (`Identity Cookie`) veya `Authorization: Basic <base64(email:sifre)>` başlığı ile erişilir.

### Tanımlı MCP Araçları

* **`evcil_hayvanlarim`:** Oturum açmış kullanıcının kayıtlı evcil hayvanlarını ve ID bilgilerini listeler.
* **`uygun_saatler(hizmetId, tarih)`:** Belirtilen hizmet ID ve `YYYY-AA-GG` tarihindeki uygun veterinerleri ve boş başlangıç saatlerini döndürür.
* **`asi_takvimi(hayvanAdi)`:** Kullanıcının kendi evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını getirir.
* **`randevu_olustur(evcilHayvanId, hizmetId, veterinerId, randevuTarihSaat)`:** Çalışma saatleri ve çakışma kurallarını doğrulayarak `Bekliyor` durumunda yeni randevu oluşturur.

### MCP Inspector ile Bağlantı

```bash
npx @modelcontextprotocol/inspector
```

* **Transport Type:** Streamable HTTP
* **URL:** `http://localhost:5055/mcp`
* **Header:** `Authorization: Basic <base64(email:sifre)>`

---

## Ekran Görüntüleri

### Web Arayüzü (Admin / Veteriner / Üye)
![Admin Paneli](docs/images/admin-panel.png)
![Veteriner Paneli](docs/images/veteriner-panel.png)
![Üye Paneli](docs/images/uye-panel.png)

### MCP Inspector Araç Testleri
![MCP Inspector Araçları](docs/images/mcp-inspector.png)
