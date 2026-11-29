using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.DTOs;
using VetKlinikSistemi.Models;

namespace VetKlinikSistemi.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VetPanelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VetPanelController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<Veterinarian?> GetCurrentVeterinarianAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _context.Veterinarians
                .Include(v => v.Clinic)
                .Include(v => v.Services)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.UserId == userId);
        }

        [HttpGet]
        public async Task<IActionResult> Index(string filter = "all")
        {
            var vet = await GetCurrentVeterinarianAsync();
            if (vet == null)
                return NotFound("Bu kullanıcı hesabına bağlı bir veteriner hekim kaydı bulunamadı.");

            var allAppointments = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.ClinicService)
                .Where(a => a.VeterinarianId == vet.Id)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            var ownerIds = allAppointments
                .Where(a => a.Pet != null)
                .Select(a => a.Pet!.OwnerId)
                .Distinct()
                .ToList();

            var owners = await _context.Users
                .Where(u => ownerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName);

            ViewBag.Veterinarian = vet;
            ViewBag.Owners = owners;
            ViewBag.CurrentFilter = filter;
            ViewBag.TodayCount = allAppointments.Count(a => a.AppointmentDate.Date == DateTime.Today && a.Status != AppointmentStatus.Reddedildi);
            ViewBag.PendingCount = allAppointments.Count(a => a.Status == AppointmentStatus.Bekliyor);
            ViewBag.ApprovedCount = allAppointments.Count(a => a.Status == AppointmentStatus.Onaylandi);
            ViewBag.CompletedCount = allAppointments.Count(a => a.Status == AppointmentStatus.Tamamlandi);

            IEnumerable<Appointment> filtered = filter switch
            {
                "today" => allAppointments.Where(a => a.AppointmentDate.Date == DateTime.Today).OrderBy(a => a.AppointmentDate),
                "pending" => allAppointments.Where(a => a.Status == AppointmentStatus.Bekliyor).OrderBy(a => a.AppointmentDate),
                "approved" => allAppointments.Where(a => a.Status == AppointmentStatus.Onaylandi).OrderBy(a => a.AppointmentDate),
                "completed" => allAppointments.Where(a => a.Status == AppointmentStatus.Tamamlandi),
                _ => allAppointments
            };

            return View(filtered.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var vet = await GetCurrentVeterinarianAsync();
            if (vet == null)
                return NotFound();

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.VeterinarianId == vet.Id);

            if (appointment == null)
                return NotFound();

            if (appointment.Status != AppointmentStatus.Bekliyor)
            {
                TempData["Error"] = "Yalnızca beklemede olan randevular onaylanabilir.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Onaylandi;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Randevu onaylandı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var vet = await GetCurrentVeterinarianAsync();
            if (vet == null)
                return NotFound();

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.VeterinarianId == vet.Id);

            if (appointment == null)
                return NotFound();

            if (appointment.Status == AppointmentStatus.Tamamlandi)
            {
                TempData["Error"] = "Tamamlanmış bir randevu reddedilemez.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Reddedildi;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Randevu reddedildi / iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Examine(int id)
        {
            var vet = await GetCurrentVeterinarianAsync();
            if (vet == null)
                return NotFound();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                    .ThenInclude(p => p!.VaccinationRecords)
                .Include(a => a.ClinicService)
                .FirstOrDefaultAsync(a => a.Id == id && a.VeterinarianId == vet.Id);

            if (appointment == null || appointment.Pet == null)
                return NotFound();

            if (appointment.Status == AppointmentStatus.Reddedildi)
            {
                TempData["Error"] = "Reddedilmiş bir randevu için muayene kaydı girilemez.";
                return RedirectToAction(nameof(Index));
            }

            var owner = await _context.Users.FindAsync(appointment.Pet.OwnerId);

            var model = new VetExaminationViewModel
            {
                AppointmentId = appointment.Id,
                PetId = appointment.Pet.Id,
                PetName = appointment.Pet.Name,
                PetSpeciesBreed = $"{appointment.Pet.Species} - {appointment.Pet.Breed}",
                OwnerName = owner?.FullName ?? "-",
                ServiceName = appointment.ClinicService?.Name ?? "-",
                AppointmentDate = appointment.AppointmentDate,
                CurrentWeight = appointment.Pet.Weight,
                ExaminationNote = appointment.ExaminationNote ?? string.Empty
            };

            ViewBag.Pet = appointment.Pet;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Examine(VetExaminationViewModel model)
        {
            var vet = await GetCurrentVeterinarianAsync();
            if (vet == null)
                return NotFound();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                    .ThenInclude(p => p!.VaccinationRecords)
                .Include(a => a.ClinicService)
                .FirstOrDefaultAsync(a => a.Id == model.AppointmentId && a.VeterinarianId == vet.Id);

            if (appointment == null || appointment.Pet == null)
                return NotFound();

            if (model.AddVaccine && string.IsNullOrWhiteSpace(model.VaccineName))
            {
                ModelState.AddModelError("VaccineName", "Aşı kaydı eklemek için aşı adını giriniz.");
            }

            if (model.AddVaccine && model.NextDueDate.HasValue && model.NextDueDate.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError("NextDueDate", "Sonraki aşı tarihi bugünden önce olamaz.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Pet = appointment.Pet;
                return View(model);
            }

            appointment.ExaminationNote = model.ExaminationNote;
            appointment.Status = AppointmentStatus.Tamamlandi;
            appointment.Pet.Weight = model.CurrentWeight;

            if (model.AddVaccine && !string.IsNullOrWhiteSpace(model.VaccineName))
            {
                _context.VaccinationRecords.Add(new VaccinationRecord
                {
                    PetId = appointment.Pet.Id,
                    VaccineName = model.VaccineName.Trim(),
                    DateAdministered = DateTime.Today,
                    NextDueDate = model.NextDueDate,
                    Notes = string.IsNullOrWhiteSpace(model.VaccineNotes)
                        ? $"Muayene sırasında uygulandı ({vet.FullName})"
                        : model.VaccineNotes.Trim()
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"{appointment.Pet.Name} için muayene tamamlandı ve kayıtlar güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> PatientDetails(int id)
        {
            var vet = await GetCurrentVeterinarianAsync();
            if (vet == null)
                return NotFound();

            bool hasRelation = await _context.Appointments
                .AnyAsync(a => a.VeterinarianId == vet.Id && a.PetId == id);

            if (!hasRelation)
                return Forbid();

            var pet = await _context.Pets
                .Include(p => p.VaccinationRecords)
                .Include(p => p.Appointments)
                    .ThenInclude(a => a.ClinicService)
                .Include(p => p.Appointments)
                    .ThenInclude(a => a.Veterinarian)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
                return NotFound();

            var owner = await _context.Users.FindAsync(pet.OwnerId);
            ViewBag.OwnerName = owner?.FullName ?? "-";
            ViewBag.OwnerEmail = owner?.Email ?? "-";

            return View(pet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVaccination(VaccinationCreateViewModel model)
        {
            var vet = await GetCurrentVeterinarianAsync();
            if (vet == null)
                return NotFound();

            bool hasRelation = await _context.Appointments
                .AnyAsync(a => a.VeterinarianId == vet.Id && a.PetId == model.PetId);

            if (!hasRelation)
                return Forbid();

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Lütfen aşı adı ve uygulama tarihini eksiksiz giriniz.";
                return RedirectToAction(nameof(PatientDetails), new { id = model.PetId });
            }

            _context.VaccinationRecords.Add(new VaccinationRecord
            {
                PetId = model.PetId,
                VaccineName = model.VaccineName,
                DateAdministered = model.DateAdministered,
                NextDueDate = model.NextDueDate,
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? $"Hekim: {vet.FullName}" : model.Notes
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Aşı kaydı hasta karnesine eklendi.";
            return RedirectToAction(nameof(PatientDetails), new { id = model.PetId });
        }

        [HttpGet]
        public async Task<IActionResult> Schedule()
        {
            var vet = await GetCurrentVeterinarianAsync();
            if (vet == null)
                return NotFound();

            return View(vet);
        }
    }
}
