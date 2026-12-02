using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.DTOs;
using VetKlinikSistemi.Models;

namespace VetKlinikSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            ILogger<HomeController> logger,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel
            {
                Clinic = await _context.Clinics.FirstOrDefaultAsync(),
                Services = await _context.ClinicServices
                    .OrderBy(s => s.Name)
                    .ToListAsync(),
                Veterinarians = await _context.Veterinarians
                    .Include(v => v.Services)
                    .Include(v => v.Availabilities)
                    .OrderBy(v => v.FullName)
                    .ToListAsync()
            };

            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = _userManager.GetUserId(User);

                if (User.IsInRole("Uye") && !string.IsNullOrEmpty(userId))
                {
                    model.MemberPetCount = await _context.Pets
                        .CountAsync(p => p.OwnerId == userId);

                    var upcomingQuery = _context.Appointments
                        .Include(a => a.Pet)
                        .Include(a => a.ClinicService)
                        .Include(a => a.Veterinarian)
                        .Where(a => a.Pet != null
                                    && a.Pet.OwnerId == userId
                                    && a.AppointmentDate >= DateTime.Now
                                    && a.Status != AppointmentStatus.Reddedildi);

                    model.MemberUpcomingAppointmentCount = await upcomingQuery.CountAsync();
                    model.NextMemberAppointment = await upcomingQuery
                        .OrderBy(a => a.AppointmentDate)
                        .FirstOrDefaultAsync();
                }
                else if (User.IsInRole("Veteriner") && !string.IsNullOrEmpty(userId))
                {
                    var vet = await _context.Veterinarians
                        .FirstOrDefaultAsync(v => v.UserId == userId);

                    if (vet != null)
                    {
                        model.VetPendingCount = await _context.Appointments
                            .CountAsync(a => a.VeterinarianId == vet.Id && a.Status == AppointmentStatus.Bekliyor);

                        model.VetTodayCount = await _context.Appointments
                            .CountAsync(a => a.VeterinarianId == vet.Id
                                             && a.AppointmentDate.Date == DateTime.Today
                                             && a.Status != AppointmentStatus.Reddedildi);
                    }
                }
                else if (User.IsInRole("Admin"))
                {
                    model.AdminTotalAppointments = await _context.Appointments.CountAsync();
                    model.AdminPendingAppointments = await _context.Appointments
                        .CountAsync(a => a.Status == AppointmentStatus.Bekliyor);
                    model.AdminTotalPets = await _context.Pets.CountAsync();
                }
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = 403;
            return View();
        }

        [HttpGet]
        public IActionResult HttpError(int code)
        {
            Response.StatusCode = code;
            ViewBag.StatusCode = code;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
