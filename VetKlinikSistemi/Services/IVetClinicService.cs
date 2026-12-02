using VetKlinikSistemi.DTOs;
using VetKlinikSistemi.Models;

namespace VetKlinikSistemi.Services
{
    public interface IVetClinicService
    {
        Task<List<VeterinarianApiDto>> GetVeterinariansAsync(string? specialty, int? serviceId);
        Task<List<AvailableVetApiDto>> GetAvailableVeterinariansAsync(DateTime date, int? serviceId = null);
        Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateTime date);
        Task<List<PetSummaryDto>> GetUserPetsAsync(string? ownerId);
        Task<PetVaccinationScheduleDto?> GetVaccinationScheduleAsync(string petName, string? ownerId = null);
        Task<AppointmentCreationResultDto> CreateAppointmentAsync(int petId, int serviceId, int veterinarianId, DateTime appointmentDate, string? ownerId = null);
        Task<List<AppointmentApiDto>> GetAppointmentsAsync(AppointmentStatus? status, int? vetId, DateTime? date);
        Task<ClinicStatsApiDto> GetClinicStatsAsync();
    }
}
