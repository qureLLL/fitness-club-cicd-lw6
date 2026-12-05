namespace LW4.FitnessClub.DTOs.Sessions
{
    // Перенесення заброньованої сесії адміністратором
    public class UpdateSessionDto
    {
        public string TrainerId { get; set; }
        public DateTime StartTime { get; set; }
        public int DurationMinutes { get; set; }
        public string Comment { get; set; }
    }
}
