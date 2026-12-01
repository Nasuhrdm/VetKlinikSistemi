using VetKlinikSistemi.Models;

namespace VetKlinikSistemi.DTOs
{
    public class HomeViewModel
    {
        public Clinic? Clinic { get; set; }
        public List<ClinicService> Services { get; set; } = new();
        public List<Veterinarian> Veterinarians { get; set; } = new();

        // Üye rolü özet bilgileri
        public int MemberPetCount { get; set; }
        public int MemberUpcomingAppointmentCount { get; set; }
        public Appointment? NextMemberAppointment { get; set; }

        // Veteriner rolü özet bilgileri
        public int VetPendingCount { get; set; }
        public int VetTodayCount { get; set; }

        // Admin rolü özet bilgileri
        public int AdminTotalAppointments { get; set; }
        public int AdminPendingAppointments { get; set; }
        public int AdminTotalPets { get; set; }
    }
}
