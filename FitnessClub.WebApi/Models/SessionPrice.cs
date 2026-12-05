using MongoDB.Bson.Serialization.Attributes;

namespace LW4.FitnessClub.Models
{
    // Вкладений документ: зафіксована вартість заняття (бізнес-задача 2)
    public class SessionPrice
    {
        public decimal HourlyRate { get; set; }
        public int DurationMinutes { get; set; }
        public decimal BasePrice { get; set; }
        public MembershipCategory Category { get; set; }
        public int DiscountPercent { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalPrice { get; set; }
        public bool FreeEntry { get; set; }
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime CalculatedAt { get; set; }
    }
}
