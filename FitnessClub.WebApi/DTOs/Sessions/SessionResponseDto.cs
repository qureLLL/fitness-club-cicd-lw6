using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.DTOs.Sessions
{
    public class SessionResponseDto
    {
        public string Id { get; set; }
        public string TrainerId { get; set; }
        public string MembershipId { get; set; }
        public string UserId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public int DurationMinutes { get; set; }
        public SessionStatus Status { get; set; }
        public bool VisitReserved { get; set; }
        public SessionPriceDto Price { get; set; }
        public decimal TrainerPayout { get; set; }
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
    }
}
