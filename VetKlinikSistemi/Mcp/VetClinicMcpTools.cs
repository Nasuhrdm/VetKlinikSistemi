using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol.Server;
using VetKlinikSistemi.Models;
using VetKlinikSistemi.Services;

namespace VetKlinikSistemi.Mcp
{
    [McpServerToolType]
    public class VetClinicMcpTools
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly IVetClinicService _clinicService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UserManager<ApplicationUser> _userManager;

        public VetClinicMcpTools(
            IVetClinicService clinicService,
            IHttpContextAccessor httpContextAccessor,
            UserManager<ApplicationUser> userManager)
        {
            _clinicService = clinicService;
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
        }

        private (string UserId, bool IsStaff) GetCurrentUserContext()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                throw new UnauthorizedAccessException("MCP araçlarını kullanmak için kimlik doğrulaması gereklidir.");
            }

            var userId = _userManager.GetUserId(user);
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException("Kullanıcı kimliği doğrulanamadı.");
            }

            bool isStaff = user.IsInRole("Admin") || user.IsInRole("Veteriner");
            return (userId, isStaff);
        }

        [McpServerTool(Name = "evcil_hayvanlarim", Title = "Kayıtlı Evcil Hayvanlarım", ReadOnly = true)]
        [Description("Oturum açmış kullanıcının sistemde kayıtlı evcil hayvanlarını ve ID bilgilerini listeler.")]
        public async Task<string> GetMyPetsAsync()
        {
            var (userId, isStaff) = GetCurrentUserContext();
            var pets = await _clinicService.GetUserPetsAsync(isStaff ? null : userId);

            return JsonSerializer.Serialize(new
            {
                kullaniciId = userId,
                toplamHayvan = pets.Count,
                evcilHayvanlar = pets
            }, JsonOptions);
        }

        [McpServerTool(Name = "uygun_saatler", Title = "Uygun Randevu Saatleri", ReadOnly = true)]
        [Description("Belirtilen hizmet ID ve tarih için uygun veteriner hekimleri ve boş randevu başlangıç saatlerini döndürür.")]
        public async Task<string> GetAvailableHoursAsync(
            [Description("Klinik hizmet ID numarası (örneğin 1: Genel Muayene, 2: Karma Aşı)")] int hizmetId,
            [Description("Sorgulanacak tarih (YYYY-AA-GG formatında, örneğin 2026-12-03)")] string tarih)
        {
            GetCurrentUserContext();

            if (!DateTime.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Geçersiz tarih formatı. Lütfen YYYY-AA-GG (örneğin 2026-12-03) formatını kullanın."
                }, JsonOptions);
            }

            var slots = await _clinicService.GetAvailableSlotsAsync(hizmetId, parsedDate);

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                hizmetId,
                tarih = parsedDate.ToString("yyyy-MM-dd"),
                uygunVeterinerSayisi = slots.Count,
                uygunSaatler = slots
            }, JsonOptions);
        }

        [McpServerTool(Name = "asi_takvimi", Title = "Evcil Hayvan Aşı Takvimi", ReadOnly = true)]
        [Description("Belirtilen evcil hayvanın geçmiş ve yaklaşan aşı takvimini döndürür. Üyeler yalnızca kendi evcil hayvanlarının kayıtlarını görebilir.")]
        public async Task<string> GetVaccinationScheduleAsync(
            [Description("Aşı takvimi sorgulanacak evcil hayvanın adı (örneğin Pamuk)")] string hayvanAdi)
        {
            var (userId, isStaff) = GetCurrentUserContext();
            var schedule = await _clinicService.GetVaccinationScheduleAsync(hayvanAdi, isStaff ? null : userId);

            if (schedule == null)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = $"'{hayvanAdi}' adlı evcil hayvan hesabınızda bulunamadı veya bu kayda erişim yetkiniz yok."
                }, JsonOptions);
            }

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                asiTakvimi = schedule
            }, JsonOptions);
        }

        [McpServerTool(Name = "randevu_olustur", Title = "Randevu Oluştur", Destructive = false)]
        [Description("Kullanıcı adına yeni bir randevu talebi ('Bekliyor' durumunda) oluşturur. Çakışma veya çalışma saati uyumsuzluğu varsa sebebini döndürür.")]
        public async Task<string> CreateAppointmentAsync(
            [Description("Evcil hayvanın ID numarası")] int evcilHayvanId,
            [Description("Talep edilen hizmetin ID numarası")] int hizmetId,
            [Description("Randevu alınacak veteriner hekimin ID numarası")] int veterinerId,
            [Description("Randevu tarih ve saati (YYYY-AA-GG HH:mm formatında, örneğin 2026-12-03 10:00)")] string randevuTarihSaat)
        {
            var (userId, isStaff) = GetCurrentUserContext();

            string[] formats = { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm:ss" };
            if (!DateTime.TryParseExact(randevuTarihSaat.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDateTime))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Geçersiz tarih-saat formatı. Lütfen 'YYYY-AA-GG HH:mm' (örneğin 2026-12-03 10:00) formatını kullanın."
                }, JsonOptions);
            }

            var result = await _clinicService.CreateAppointmentAsync(
                evcilHayvanId,
                hizmetId,
                veterinerId,
                parsedDateTime,
                isStaff ? null : userId);

            return JsonSerializer.Serialize(result, JsonOptions);
        }
    }
}
