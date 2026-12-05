using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.DTOs.Sessions
{
    // Бізнес-задача 3: результат завершення, скасування або неявки
    public class SessionOutcomeDto
    {
        public string SessionId { get; set; }
        public SessionStatus Status { get; set; }
        public double HoursBeforeStart { get; set; }
        public bool VisitReturned { get; set; }
        public bool VisitWrittenOff { get; set; }
        public int RemainingVisits { get; set; }
        public decimal TrainerPayout { get; set; }
        public decimal TrainerEarnings { get; set; }
        public string Message { get; set; }
    }
}
