namespace LW4.FitnessClub.DTOs.Sessions
{
    // Бізнес-задача 1: запис на індивідуальне тренування
    public class BookSessionDto
    {
        public string TrainerId { get; set; }
        public string MembershipId { get; set; }
        public DateTime StartTime { get; set; }
        public int DurationMinutes { get; set; } = 60;
        public string Comment { get; set; }
    }
}
