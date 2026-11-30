using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.Models;

namespace VetKlinikSistemi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClinicApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ClinicApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /api/ClinicApi/veterinarians?specialty=Cerrahi&serviceId=1
        [HttpGet("veterinarians")]
        public async Task<IActionResult> GetVeterinarians([FromQuery] string? specialty, [FromQuery] int? serviceId)
        {
            var query = _context.Veterinarians
                .Include(v => v.Services)
                .Include(v => v.Availabilities)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(specialty))
            {
                query = query.Where(v => v.Specialty.Contains(specialty));
            }

            if (serviceId.HasValue)
            {
                query = query.Where(v => v.Services.Any(s => s.Id == serviceId.Value));
            }

            var result = await query
                .OrderBy(v => v.FullName)
                .Select(v => new
                {
                    v.Id,
                    v.FullName,
                    v.Specialty,
                    Services = v.Services.Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.DurationMinutes,
                        s.Price
                    }),
                    WorkingDays = v.Availabilities
                        .OrderBy(a => a.DayOfWeek)
                        .Select(a => new
                        {
                            Day = a.DayOfWeek.ToString(),
                            StartTime = a.StartTime.ToString(@"hh\:mm"),
                            EndTime = a.EndTime.ToString(@"hh\:mm")
                        })
                })
                .ToListAsync();

            return Ok(new
            {
                count = result.Count,
                data = result
            });
        }

        // GET: /api/ClinicApi/available-vets?date=2026-12-01
        [HttpGet("available-vets")]
        public async Task<IActionResult> GetAvailableVeterinarians([FromQuery] DateTime? date)
        {
            var targetDate = (date ?? DateTime.Today).Date;
            var dayOfWeek = targetDate.DayOfWeek;

            var vets = await _context.Veterinarians
                .Include(v => v.Services)
                .Include(v => v.Availabilities)
                .Where(v => v.Availabilities.Any(a => a.DayOfWeek == dayOfWeek))
                .ToListAsync();

            var dayAppointments = await _context.Appointments
                .Where(a => a.AppointmentDate.Date == targetDate && a.Status != AppointmentStatus.Reddedildi)
                .ToListAsync();

            var result = vets.Select(v =>
            {
                var slots = v.Availabilities
                    .Where(a => a.DayOfWeek == dayOfWeek)
                    .OrderBy(a => a.StartTime)
                    .Select(a => $"{a.StartTime:hh\\:mm} - {a.EndTime:hh\\:mm}")
                    .ToList();

                int bookedCount = dayAppointments.Count(a => a.VeterinarianId == v.Id);

                return new
                {
                    v.Id,
                    v.FullName,
                    v.Specialty,
                    Date = targetDate.ToString("yyyy-MM-dd"),
                    DayOfWeek = dayOfWeek.ToString(),
                    WorkingHours = slots,
                    ActiveAppointmentsOnDate = bookedCount,
                    Services = v.Services.Select(s => s.Name)
                };
            }).ToList();

            return Ok(new
            {
                date = targetDate.ToString("yyyy-MM-dd"),
                availableVetCount = result.Count,
                data = result
            });
        }

        // GET: /api/ClinicApi/appointments?status=Onaylandi&vetId=1
        [HttpGet("appointments")]
        public async Task<IActionResult> GetAppointments(
            [FromQuery] AppointmentStatus? status,
            [FromQuery] int? vetId,
            [FromQuery] DateTime? date)
        {
            var query = _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.ClinicService)
                .AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(a => a.Status == status.Value);
            }

            if (vetId.HasValue)
            {
                query = query.Where(a => a.VeterinarianId == vetId.Value);
            }

            if (date.HasValue)
            {
                query = query.Where(a => a.AppointmentDate.Date == date.Value.Date);
            }

            var appointments = await query
                .OrderByDescending(a => a.AppointmentDate)
                .Select(a => new
                {
                    a.Id,
                    AppointmentDate = a.AppointmentDate.ToString("yyyy-MM-dd HH:mm"),
                    Status = a.Status.ToString(),
                    PetName = a.Pet != null ? a.Pet.Name : "-",
                    PetSpecies = a.Pet != null ? a.Pet.Species : "-",
                    Veterinarian = a.Veterinarian != null ? a.Veterinarian.FullName : "-",
                    Service = a.ClinicService != null ? a.ClinicService.Name : "-",
                    a.DurationMinutes,
                    a.Price,
                    a.ExaminationNote
                })
                .ToListAsync();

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
            var appointments = await _context.Appointments
                .Include(a => a.ClinicService)
                .ToListAsync();

            var pets = await _context.Pets.ToListAsync();

            var byStatus = appointments
                .GroupBy(a => a.Status.ToString())
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            var byService = appointments
                .Where(a => a.Status != AppointmentStatus.Reddedildi && a.ClinicService != null)
                .GroupBy(a => a.ClinicService!.Name)
                .Select(g => new
                {
                    Service = g.Key,
                    Count = g.Count(),
                    Revenue = g.Sum(x => x.Price)
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            var bySpecies = pets
                .GroupBy(p => p.Species)
                .Select(g => new { Species = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();

            return Ok(new
            {
                totalAppointments = appointments.Count,
                completedRevenue = appointments.Where(a => a.Status == AppointmentStatus.Tamamlandi).Sum(a => a.Price),
                totalPets = pets.Count,
                appointmentsByStatus = byStatus,
                appointmentsByService = byService,
                petsBySpecies = bySpecies
            });
        }
    }
}
