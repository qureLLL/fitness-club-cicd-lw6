using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LW4.FitnessClub.Models
{
    public class ClientMembership : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        // Власник абонемента — користувач системи
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        public string CardNumber { get; set; }
        public string ClientName { get; set; }
        public string ClientPhone { get; set; }
        public MembershipCategory Category { get; set; }
        public MembershipStatus Status { get; set; } = MembershipStatus.Active;

        [BsonDateTimeOptions(DateOnly = true)]
        public DateTime StartDate { get; set; }

        [BsonDateTimeOptions(DateOnly = true)]
        public DateTime EndDate { get; set; }

        public int TotalVisits { get; set; }

        // Доступні відвідування (вже без зарезервованих)
        public int RemainingVisits { get; set; }

        // Відвідування, тимчасово зарезервовані під заброньовані тренування
        public int ReservedVisits { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime CreatedAt { get; set; }
    }
}
