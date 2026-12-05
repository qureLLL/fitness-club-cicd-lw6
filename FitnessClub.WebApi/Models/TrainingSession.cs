using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LW4.FitnessClub.Models
{
    public class TrainingSession : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        // 1 тренер — * сесій
        [BsonRepresentation(BsonType.ObjectId)]
        public string TrainerId { get; set; }

        // 1 абонемент — * сесій
        [BsonRepresentation(BsonType.ObjectId)]
        public string MembershipId { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime StartTime { get; set; }
        public int DurationMinutes { get; set; }
        public SessionStatus Status { get; set; } = SessionStatus.Booked;

        // true — під сесію зарезервовано відвідування з абонемента (для Platinum — false)
        public bool VisitReserved { get; set; }

        public SessionPrice Price { get; set; }
        public decimal TrainerPayout { get; set; }
        public string Comment { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime CreatedAt { get; set; }
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? CompletedAt { get; set; }
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? CancelledAt { get; set; }

        [BsonIgnore]
        public DateTime EndTime => StartTime.AddMinutes(DurationMinutes);
    }
}
