using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LW4.FitnessClub.Models
{
    public class Trainer : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public TrainerSpecialization Specialization { get; set; }

        // Кваліфікаційна погодинна ставка, грн
        public decimal HourlyRate { get; set; }

        // Активний співробітник клубу
        public bool IsActive { get; set; } = true;

        // Нараховані тренеру винагороди та компенсації
        public decimal Earnings { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime HiredAt { get; set; }
    }
}
