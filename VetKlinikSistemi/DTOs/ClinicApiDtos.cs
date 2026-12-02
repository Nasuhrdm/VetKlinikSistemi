namespace VetKlinikSistemi.DTOs
{
    public class ServiceSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
    }

    public class WorkingDayDto
    {
        public string Day { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
    }

    public class VeterinarianApiDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public List<ServiceSummaryDto> Services { get; set; } = new();
        public List<WorkingDayDto> WorkingDays { get; set; } = new();
    }

    public class AvailableVetApiDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string DayOfWeek { get; set; } = string.Empty;
        public List<string> WorkingHours { get; set; } = new();
        public int ActiveAppointmentsOnDate { get; set; }
        public List<string> Services { get; set; } = new();
    }

    public class AvailableSlotDto
    {
        public int VeterinarianId { get; set; }
        public string VeterinarianName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public string Date { get; set; } = string.Empty;
        public List<string> AvailableStartTimes { get; set; } = new();
    }

    public class VaccinationItemDto
    {
        public int Id { get; set; }
        public string VaccineName { get; set; } = string.Empty;
        public string DateAdministered { get; set; } = string.Empty;
        public string? NextDueDate { get; set; }
        public bool IsUpcoming { get; set; }
        public string? Notes { get; set; }
    }

    public class PetVaccinationScheduleDto
    {
        public int PetId { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string Species { get; set; } = string.Empty;
        public string Breed { get; set; } = string.Empty;
        public List<VaccinationItemDto> PastVaccinations { get; set; } = new();
        public List<VaccinationItemDto> UpcomingVaccinations { get; set; } = new();
    }

    public class PetSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Species { get; set; } = string.Empty;
        public string Breed { get; set; } = string.Empty;
        public decimal Weight { get; set; }
    }

    public class AppointmentApiDto
    {
        public int Id { get; set; }
        public string AppointmentDate { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string PetName { get; set; } = string.Empty;
        public string PetSpecies { get; set; } = string.Empty;
        public string Veterinarian { get; set; } = string.Empty;
        public string Service { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public string? ExaminationNote { get; set; }
    }

    public class AppointmentCreationResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? AppointmentId { get; set; }
        public string? AppointmentDate { get; set; }
        public string? VeterinarianName { get; set; }
        public string? ServiceName { get; set; }
        public string? PetName { get; set; }
        public string? Status { get; set; }
    }

    public class StatusCountDto
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class ServiceRevenueDto
    {
        public string Service { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Revenue { get; set; }
    }

    public class SpeciesCountDto
    {
        public string Species { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class ClinicStatsApiDto
    {
        public int TotalAppointments { get; set; }
        public decimal CompletedRevenue { get; set; }
        public int TotalPets { get; set; }
        public List<StatusCountDto> AppointmentsByStatus { get; set; } = new();
        public List<ServiceRevenueDto> AppointmentsByService { get; set; } = new();
        public List<SpeciesCountDto> PetsBySpecies { get; set; } = new();
    }
}
