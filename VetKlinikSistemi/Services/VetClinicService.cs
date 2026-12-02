using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.DTOs;
using VetKlinikSistemi.Models;

namespace VetKlinikSistemi.Services
{
    public class VetClinicService : IVetClinicService
    {
        private readonly ApplicationDbContext _context;

        public VetClinicService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<VeterinarianApiDto>> GetVeterinariansAsync(string? specialty, int? serviceId)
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

            return await query
                .OrderBy(v => v.FullName)
                .Select(v => new VeterinarianApiDto
                {
                    Id = v.Id,
                    FullName = v.FullName,
                    Specialty = v.Specialty,
                    Services = v.Services.Select(s => new ServiceSummaryDto
                    {
                        Id = s.Id,
                        Name = s.Name,
                        DurationMinutes = s.DurationMinutes,
                        Price = s.Price
                    }).ToList(),
                    WorkingDays = v.Availabilities
                        .OrderBy(a => a.DayOfWeek)
                        .Select(a => new WorkingDayDto
                        {
                            Day = a.DayOfWeek.ToString(),
                            StartTime = a.StartTime.ToString(@"hh\:mm"),
                            EndTime = a.EndTime.ToString(@"hh\:mm")
                        }).ToList()
                })
                .ToListAsync();
        }

        public async Task<List<AvailableVetApiDto>> GetAvailableVeterinariansAsync(DateTime date, int? serviceId = null)
        {
            var targetDate = date.Date;
            var dayOfWeek = targetDate.DayOfWeek;

            var query = _context.Veterinarians
                .Include(v => v.Services)
                .Include(v => v.Availabilities)
                .Where(v => v.Availabilities.Any(a => a.DayOfWeek == dayOfWeek));

            if (serviceId.HasValue)
            {
                query = query.Where(v => v.Services.Any(s => s.Id == serviceId.Value));
            }

            var vets = await query.OrderBy(v => v.FullName).ToListAsync();

            var dayAppointments = await _context.Appointments
                .Where(a => a.AppointmentDate.Date == targetDate && a.Status != AppointmentStatus.Reddedildi)
                .ToListAsync();

            return vets.Select(v =>
            {
                var slots = v.Availabilities
                    .Where(a => a.DayOfWeek == dayOfWeek)
                    .OrderBy(a => a.StartTime)
                    .Select(a => $"{a.StartTime:hh\\:mm} - {a.EndTime:hh\\:mm}")
                    .ToList();

                int bookedCount = dayAppointments.Count(a => a.VeterinarianId == v.Id);

                return new AvailableVetApiDto
                {
                    Id = v.Id,
                    FullName = v.FullName,
                    Specialty = v.Specialty,
                    Date = targetDate.ToString("yyyy-MM-dd"),
                    DayOfWeek = dayOfWeek.ToString(),
                    WorkingHours = slots,
                    ActiveAppointmentsOnDate = bookedCount,
                    Services = v.Services.Select(s => s.Name).ToList()
                };
            }).ToList();
        }

        public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateTime date)
        {
            var service = await _context.ClinicServices.FindAsync(serviceId);
            if (service == null)
            {
                return new List<AvailableSlotDto>();
            }

            var targetDate = date.Date;
            var dayOfWeek = targetDate.DayOfWeek;

            var vets = await _context.Veterinarians
                .Include(v => v.Services)
                .Include(v => v.Availabilities)
                .Where(v => v.Services.Any(s => s.Id == serviceId) &&
                            v.Availabilities.Any(a => a.DayOfWeek == dayOfWeek))
                .OrderBy(v => v.FullName)
                .ToListAsync();

            var dayAppointments = await _context.Appointments
                .Where(a => a.AppointmentDate.Date == targetDate && a.Status != AppointmentStatus.Reddedildi)
                .ToListAsync();

            int serviceMins = service.DurationMinutes > 0 ? service.DurationMinutes : 30;
            var duration = TimeSpan.FromMinutes(serviceMins);
            var step = TimeSpan.FromMinutes(30);
            var now = DateTime.Now;
            var results = new List<AvailableSlotDto>();

            foreach (var vet in vets)
            {
                var vetAppointments = dayAppointments
                    .Where(a => a.VeterinarianId == vet.Id)
                    .ToList();

                var freeStarts = new List<string>();
                var shifts = vet.Availabilities
                    .Where(a => a.DayOfWeek == dayOfWeek)
                    .OrderBy(a => a.StartTime);

                foreach (var shift in shifts)
                {
                    var cursor = shift.StartTime;
                    while (cursor + duration <= shift.EndTime)
                    {
                        var slotStart = targetDate.Add(cursor);
                        var slotEnd = slotStart.Add(duration);

                        if (slotStart > now)
                        {
                            bool hasConflict = vetAppointments.Any(existing =>
                            {
                                var existingStart = existing.AppointmentDate;
                                int existingMins = existing.DurationMinutes > 0 ? existing.DurationMinutes : 30;
                                var existingEnd = existing.AppointmentDate.AddMinutes(existingMins);
                                return existingStart < slotEnd && slotStart < existingEnd;
                            });

                            if (!hasConflict)
                            {
                                freeStarts.Add(cursor.ToString(@"hh\:mm"));
                            }
                        }

                        cursor = cursor.Add(step);
                    }
                }

                results.Add(new AvailableSlotDto
                {
                    VeterinarianId = vet.Id,
                    VeterinarianName = vet.FullName,
                    Specialty = vet.Specialty,
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    DurationMinutes = serviceMins,
                    Price = service.Price,
                    Date = targetDate.ToString("yyyy-MM-dd"),
                    AvailableStartTimes = freeStarts
                });
            }

            return results;
        }

        public async Task<List<PetSummaryDto>> GetUserPetsAsync(string? ownerId)
        {
            var query = _context.Pets.AsQueryable();
            if (!string.IsNullOrWhiteSpace(ownerId))
            {
                query = query.Where(p => p.OwnerId == ownerId);
            }

            return await query
                .OrderBy(p => p.Name)
                .Select(p => new PetSummaryDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Species = p.Species,
                    Breed = p.Breed,
                    Weight = p.Weight
                })
                .ToListAsync();
        }

        public async Task<PetVaccinationScheduleDto?> GetVaccinationScheduleAsync(string petName, string? ownerId = null)
        {
            if (string.IsNullOrWhiteSpace(petName))
            {
                return null;
            }

            var normalized = petName.Trim().ToLower();
            var query = _context.Pets
                .Include(p => p.VaccinationRecords)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(ownerId))
            {
                query = query.Where(p => p.OwnerId == ownerId);
            }

            var pet = await query.FirstOrDefaultAsync(p => p.Name.ToLower() == normalized)
                      ?? await query.FirstOrDefaultAsync(p => p.Name.ToLower().Contains(normalized));

            if (pet == null)
            {
                return null;
            }

            var today = DateTime.Today;

            var past = pet.VaccinationRecords
                .OrderByDescending(v => v.DateAdministered)
                .Select(v => new VaccinationItemDto
                {
                    Id = v.Id,
                    VaccineName = v.VaccineName,
                    DateAdministered = v.DateAdministered.ToString("yyyy-MM-dd"),
                    NextDueDate = v.NextDueDate?.ToString("yyyy-MM-dd"),
                    IsUpcoming = v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today,
                    Notes = v.Notes
                })
                .ToList();

            var upcoming = pet.VaccinationRecords
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today)
                .OrderBy(v => v.NextDueDate)
                .Select(v => new VaccinationItemDto
                {
                    Id = v.Id,
                    VaccineName = v.VaccineName,
                    DateAdministered = v.DateAdministered.ToString("yyyy-MM-dd"),
                    NextDueDate = v.NextDueDate!.Value.ToString("yyyy-MM-dd"),
                    IsUpcoming = true,
                    Notes = v.Notes
                })
                .ToList();

            return new PetVaccinationScheduleDto
            {
                PetId = pet.Id,
                PetName = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                PastVaccinations = past,
                UpcomingVaccinations = upcoming
            };
        }

        public async Task<AppointmentCreationResultDto> CreateAppointmentAsync(
            int petId,
            int serviceId,
            int veterinarianId,
            DateTime appointmentDate,
            string? ownerId = null)
        {
            if (appointmentDate <= DateTime.Now)
            {
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = "Geçmiş bir tarih veya saate randevu oluşturulamaz."
                };
            }

            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId);
            if (pet == null)
            {
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = $"ID={petId} numaralı evcil hayvan bulunamadı."
                };
            }

            if (!string.IsNullOrWhiteSpace(ownerId) && pet.OwnerId != ownerId)
            {
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = "Bu evcil hayvan hesabınıza kayıtlı değil; yalnızca kendi evcil hayvanlarınız adına randevu oluşturabilirsiniz."
                };
            }

            var service = await _context.ClinicServices.FindAsync(serviceId);
            if (service == null)
            {
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = $"ID={serviceId} numaralı klinik hizmeti bulunamadı."
                };
            }

            var vet = await _context.Veterinarians
                .Include(v => v.Services)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId);

            if (vet == null)
            {
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = $"ID={veterinarianId} numaralı veteriner hekim bulunamadı."
                };
            }

            if (!vet.Services.Any(s => s.Id == serviceId))
            {
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = $"{vet.FullName}, '{service.Name}' hizmetini vermemektedir."
                };
            }

            int serviceMins = service.DurationMinutes > 0 ? service.DurationMinutes : 30;
            var requestedStart = appointmentDate.TimeOfDay;
            var requestedEnd = requestedStart.Add(TimeSpan.FromMinutes(serviceMins));
            var dayOfWeek = appointmentDate.DayOfWeek;

            bool withinShift = vet.Availabilities.Any(a =>
                a.DayOfWeek == dayOfWeek &&
                a.StartTime <= requestedStart &&
                requestedEnd <= a.EndTime);

            if (!withinShift)
            {
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = $"{vet.FullName} seçilen gün ve saat aralığında ({requestedStart:hh\\:mm} - {requestedEnd:hh\\:mm}) çalışmamaktadır."
                };
            }

            var newStart = appointmentDate;
            var newEnd = appointmentDate.AddMinutes(serviceMins);

            var sameDayVetAppointments = await _context.Appointments
                .Where(a => a.VeterinarianId == veterinarianId &&
                            a.AppointmentDate.Date == appointmentDate.Date &&
                            a.Status != AppointmentStatus.Reddedildi)
                .ToListAsync();

            var vetConflict = sameDayVetAppointments.FirstOrDefault(existing =>
            {
                var existingStart = existing.AppointmentDate;
                int existingMins = existing.DurationMinutes > 0 ? existing.DurationMinutes : 30;
                var existingEnd = existing.AppointmentDate.AddMinutes(existingMins);
                return existingStart < newEnd && newStart < existingEnd;
            });

            if (vetConflict != null)
            {
                int conflictMins = vetConflict.DurationMinutes > 0 ? vetConflict.DurationMinutes : 30;
                var conflictEnd = vetConflict.AppointmentDate.AddMinutes(conflictMins);
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = $"Randevu çakışması: {vet.FullName} için {vetConflict.AppointmentDate:HH:mm} - {conflictEnd:HH:mm} saatleri arasında mevcut bir randevu bulunuyor."
                };
            }

            var sameDayPetAppointments = await _context.Appointments
                .Where(a => a.PetId == petId &&
                            a.AppointmentDate.Date == appointmentDate.Date &&
                            a.Status != AppointmentStatus.Reddedildi)
                .ToListAsync();

            var petConflict = sameDayPetAppointments.FirstOrDefault(existing =>
            {
                var existingStart = existing.AppointmentDate;
                int existingMins = existing.DurationMinutes > 0 ? existing.DurationMinutes : 30;
                var existingEnd = existing.AppointmentDate.AddMinutes(existingMins);
                return existingStart < newEnd && newStart < existingEnd;
            });

            if (petConflict != null)
            {
                int conflictMins = petConflict.DurationMinutes > 0 ? petConflict.DurationMinutes : 30;
                var conflictEnd = petConflict.AppointmentDate.AddMinutes(conflictMins);
                return new AppointmentCreationResultDto
                {
                    Success = false,
                    Message = $"{pet.Name} için {petConflict.AppointmentDate:HH:mm} - {conflictEnd:HH:mm} saatleri arasında zaten başka bir randevu bulunuyor."
                };
            }

            var appointment = new Appointment
            {
                PetId = pet.Id,
                VeterinarianId = vet.Id,
                ClinicServiceId = service.Id,
                AppointmentDate = appointmentDate,
                DurationMinutes = serviceMins,
                Price = service.Price,
                Status = AppointmentStatus.Bekliyor,
                CreatedAt = DateTime.Now
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return new AppointmentCreationResultDto
            {
                Success = true,
                Message = "Randevu talebi 'Bekliyor' durumunda başarıyla oluşturuldu.",
                AppointmentId = appointment.Id,
                AppointmentDate = appointment.AppointmentDate.ToString("yyyy-MM-dd HH:mm"),
                VeterinarianName = vet.FullName,
                ServiceName = service.Name,
                PetName = pet.Name,
                Status = appointment.Status.ToString()
            };
        }

        public async Task<List<AppointmentApiDto>> GetAppointmentsAsync(AppointmentStatus? status, int? vetId, DateTime? date)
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

            return await query
                .OrderByDescending(a => a.AppointmentDate)
                .Select(a => new AppointmentApiDto
                {
                    Id = a.Id,
                    AppointmentDate = a.AppointmentDate.ToString("yyyy-MM-dd HH:mm"),
                    Status = a.Status.ToString(),
                    PetName = a.Pet != null ? a.Pet.Name : "-",
                    PetSpecies = a.Pet != null ? a.Pet.Species : "-",
                    Veterinarian = a.Veterinarian != null ? a.Veterinarian.FullName : "-",
                    Service = a.ClinicService != null ? a.ClinicService.Name : "-",
                    DurationMinutes = a.DurationMinutes,
                    Price = a.Price,
                    ExaminationNote = a.ExaminationNote
                })
                .ToListAsync();
        }

        public async Task<ClinicStatsApiDto> GetClinicStatsAsync()
        {
            var appointments = await _context.Appointments
                .Include(a => a.ClinicService)
                .ToListAsync();

            var pets = await _context.Pets.ToListAsync();

            var byStatus = appointments
                .GroupBy(a => a.Status.ToString())
                .Select(g => new StatusCountDto { Status = g.Key, Count = g.Count() })
                .ToList();

            var byService = appointments
                .Where(a => a.Status != AppointmentStatus.Reddedildi && a.ClinicService != null)
                .GroupBy(a => a.ClinicService!.Name)
                .Select(g => new ServiceRevenueDto
                {
                    Service = g.Key,
                    Count = g.Count(),
                    Revenue = g.Sum(x => x.Price)
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            var bySpecies = pets
                .GroupBy(p => p.Species)
                .Select(g => new SpeciesCountDto { Species = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();

            return new ClinicStatsApiDto
            {
                TotalAppointments = appointments.Count,
                CompletedRevenue = appointments.Where(a => a.Status == AppointmentStatus.Tamamlandi).Sum(a => a.Price),
                TotalPets = pets.Count,
                AppointmentsByStatus = byStatus,
                AppointmentsByService = byService,
                PetsBySpecies = bySpecies
            };
        }
    }
}
