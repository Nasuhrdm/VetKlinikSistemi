namespace VetKlinikSistemi.DTOs
{
    public class AdminReportViewModel
    {
        public decimal CompletedRevenue { get; set; }
        public decimal ExpectedRevenue { get; set; }
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int TotalPets { get; set; }
        public int TotalMembers { get; set; }
        public int TotalVaccinations { get; set; }

        public List<ServiceStatItem> ServiceStats { get; set; } = new();
        public List<VetStatItem> VetStats { get; set; } = new();
        public List<SpeciesStatItem> SpeciesStats { get; set; } = new();
    }

    public class ServiceStatItem
    {
        public string ServiceName { get; set; } = string.Empty;
        public int AppointmentCount { get; set; }
        public decimal TotalRevenue { get; set; }
        public int Percentage { get; set; }
    }

    public class VetStatItem
    {
        public string VetName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public int TotalAppointments { get; set; }
        public int CompletedCount { get; set; }
        public decimal GeneratedRevenue { get; set; }
    }

    public class SpeciesStatItem
    {
        public string Species { get; set; } = string.Empty;
        public int Count { get; set; }
        public int Percentage { get; set; }
    }
}
