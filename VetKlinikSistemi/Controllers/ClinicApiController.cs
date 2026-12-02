using Microsoft.AspNetCore.Mvc;
using VetKlinikSistemi.Models;
using VetKlinikSistemi.Services;

namespace VetKlinikSistemi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClinicApiController : ControllerBase
    {
        private readonly IVetClinicService _clinicService;

        public ClinicApiController(IVetClinicService clinicService)
        {
            _clinicService = clinicService;
        }

        // GET: /api/ClinicApi/veterinarians?specialty=Cerrahi&serviceId=1
        [HttpGet("veterinarians")]
        public async Task<IActionResult> GetVeterinarians([FromQuery] string? specialty, [FromQuery] int? serviceId)
        {
            var result = await _clinicService.GetVeterinariansAsync(specialty, serviceId);
            return Ok(new
            {
                count = result.Count,
                data = result
            });
        }

        // GET: /api/ClinicApi/available-vets?date=2026-12-03
        [HttpGet("available-vets")]
        public async Task<IActionResult> GetAvailableVeterinarians([FromQuery] DateTime? date, [FromQuery] int? serviceId)
        {
            var targetDate = (date ?? DateTime.Today).Date;
            var result = await _clinicService.GetAvailableVeterinariansAsync(targetDate, serviceId);

            return Ok(new
            {
                date = targetDate.ToString("yyyy-MM-dd"),
                availableVetCount = result.Count,
                data = result
            });
        }

        // GET: /api/ClinicApi/available-slots?serviceId=1&date=2026-12-03
        [HttpGet("available-slots")]
        public async Task<IActionResult> GetAvailableSlots([FromQuery] int serviceId, [FromQuery] DateTime? date)
        {
            if (serviceId <= 0)
            {
                return BadRequest(new { message = "Geçerli bir serviceId parametresi giriniz." });
            }

            var targetDate = (date ?? DateTime.Today).Date;
            var slots = await _clinicService.GetAvailableSlotsAsync(serviceId, targetDate);

            return Ok(new
            {
                serviceId,
                date = targetDate.ToString("yyyy-MM-dd"),
                availableVetCount = slots.Count,
                data = slots
            });
        }

        // GET: /api/ClinicApi/pets/{petName}/vaccinations
        [HttpGet("pets/{petName}/vaccinations")]
        public async Task<IActionResult> GetPetVaccinations(string petName)
        {
            var schedule = await _clinicService.GetVaccinationScheduleAsync(petName);
            if (schedule == null)
            {
                return NotFound(new { message = $"'{petName}' adlı evcil hayvan bulunamadı." });
            }

            return Ok(schedule);
        }

        // GET: /api/ClinicApi/appointments?status=Onaylandi&vetId=1
        [HttpGet("appointments")]
        public async Task<IActionResult> GetAppointments(
            [FromQuery] AppointmentStatus? status,
            [FromQuery] int? vetId,
            [FromQuery] DateTime? date)
        {
            var appointments = await _clinicService.GetAppointmentsAsync(status, vetId, date);
            return Ok(new
            {
                count = appointments.Count,
                data = appointments
            });
        }

        // GET: /api/ClinicApi/stats
        [HttpGet("stats")]
        public async Task<IActionResult> GetClinicStatistics()
        {
            var stats = await _clinicService.GetClinicStatsAsync();
            return Ok(stats);
        }
    }
}
