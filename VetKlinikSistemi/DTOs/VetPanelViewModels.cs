using System.ComponentModel.DataAnnotations;

namespace VetKlinikSistemi.DTOs
{
    public class VetExaminationViewModel
    {
        public int AppointmentId { get; set; }
        public int PetId { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string PetSpeciesBreed { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }

        [Required(ErrorMessage = "Güncel kilo bilgisi zorunludur.")]
        [Range(0.1, 500, ErrorMessage = "Kilo 0.1 ile 500 kg arasında olmalıdır.")]
        public decimal CurrentWeight { get; set; }

        [Required(ErrorMessage = "Muayene notu zorunludur.")]
        [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
        public string ExaminationNote { get; set; } = string.Empty;

        public bool AddVaccine { get; set; }

        [StringLength(100)]
        public string? VaccineName { get; set; }

        [DataType(DataType.Date)]
        public DateTime? NextDueDate { get; set; }

        [StringLength(300)]
        public string? VaccineNotes { get; set; }
    }
}
