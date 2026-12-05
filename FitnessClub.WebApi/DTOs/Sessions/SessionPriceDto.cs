using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.DTOs.Sessions
{
    // Бізнес-задача 2: розрахунок вартості заняття
    public class SessionPriceDto
    {
        public decimal HourlyRate { get; set; }
        public int DurationMinutes { get; set; }
        public decimal BasePrice { get; set; }
        public MembershipCategory Category { get; set; }
        public int DiscountPercent { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalPrice { get; set; }
        public bool FreeEntry { get; set; }
        public DateTime CalculatedAt { get; set; }
    }
}
