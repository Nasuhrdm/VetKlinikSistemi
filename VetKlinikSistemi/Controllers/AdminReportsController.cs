using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.DTOs;
using VetKlinikSistemi.Models;

namespace VetKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminReportsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var appointments = await _context.Appointments
                .Include(a => a.ClinicService)
                .Include(a => a.Veterinarian)
                .ToListAsync();

            var pets = await _context.Pets.ToListAsync();
            var vets = await _context.Veterinarians.ToListAsync();
            var members = await _userManager.GetUsersInRoleAsync("Uye");
            var totalVaccinations = await _context.VaccinationRecords.CountAsync();

            var activeAppointments = appointments
                .Where(a => a.Status != AppointmentStatus.Reddedildi)
                .ToList();

            int activeCount = activeAppointments.Count;

            var serviceStats = activeAppointments
                .Where(a => a.ClinicService != null)
                .GroupBy(a => a.ClinicService!.Name)
                .Select(g => new ServiceStatItem
                {
                    ServiceName = g.Key,
                    AppointmentCount = g.Count(),
                    TotalRevenue = g.Where(x => x.Status == AppointmentStatus.Tamamlandi).Sum(x => x.Price),
                    Percentage = activeCount > 0 ? (int)Math.Round(g.Count() * 100.0 / activeCount) : 0
                })
                .OrderByDescending(x => x.AppointmentCount)
                .ToList();

            var vetStats = vets
                .Select(v =>
                {
                    var vetApps = appointments.Where(a => a.VeterinarianId == v.Id).ToList();
                    return new VetStatItem
                    {
                        VetName = v.FullName,
                        Specialty = v.Specialty,
                        TotalAppointments = vetApps.Count(a => a.Status != AppointmentStatus.Reddedildi),
                        CompletedCount = vetApps.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                        GeneratedRevenue = vetApps.Where(a => a.Status == AppointmentStatus.Tamamlandi).Sum(a => a.Price)
                    };
                })
                .OrderByDescending(x => x.CompletedCount)
                .ThenByDescending(x => x.TotalAppointments)
                .ToList();

            int totalPets = pets.Count;
            var speciesStats = pets
                .GroupBy(p => p.Species)
                .Select(g => new SpeciesStatItem
                {
                    Species = g.Key,
                    Count = g.Count(),
                    Percentage = totalPets > 0 ? (int)Math.Round(g.Count() * 100.0 / totalPets) : 0
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            var model = new AdminReportViewModel
            {
                CompletedRevenue = appointments.Where(a => a.Status == AppointmentStatus.Tamamlandi).Sum(a => a.Price),
                ExpectedRevenue = appointments.Where(a => a.Status == AppointmentStatus.Bekliyor || a.Status == AppointmentStatus.Onaylandi).Sum(a => a.Price),
                TotalAppointments = appointments.Count,
                CompletedAppointments = appointments.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                PendingAppointments = appointments.Count(a => a.Status == AppointmentStatus.Bekliyor),
                CancelledAppointments = appointments.Count(a => a.Status == AppointmentStatus.Reddedildi),
                TotalPets = totalPets,
                TotalMembers = members.Count,
                TotalVaccinations = totalVaccinations,
                ServiceStats = serviceStats,
                VetStats = vetStats,
                SpeciesStats = speciesStats
            };

            return View(model);
        }
    }
}
