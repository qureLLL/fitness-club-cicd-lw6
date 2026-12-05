using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.DTOs.Trainers
{
    public class TrainerResponseDto
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public TrainerSpecialization Specialization { get; set; }
        public decimal HourlyRate { get; set; }
        public bool IsActive { get; set; }
        public decimal Earnings { get; set; }
        public DateTime HiredAt { get; set; }
    }
}
