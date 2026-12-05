using LW4.FitnessClub.Models;
using MongoDB.Driver;

namespace LW4.FitnessClub.Repositories
{
    public class TrainingSessionRepository : MongoRepository<TrainingSession>, ITrainingSessionRepository
    {
        public TrainingSessionRepository(IMongoDatabase database)
            : base(database, CollectionNames.Sessions)
        {
        }

        public async Task<List<TrainingSession>> GetByTrainerIdAsync(string trainerId)
        {
            if (!IsObjectId(trainerId))
                return new List<TrainingSession>();

            return await Collection.Find(s => s.TrainerId == trainerId).SortBy(s => s.StartTime).ToListAsync();
        }

        public async Task<List<TrainingSession>> GetByMembershipIdAsync(string membershipId)
        {
            if (!IsObjectId(membershipId))
                return new List<TrainingSession>();

            return await Collection.Find(s => s.MembershipId == membershipId).SortBy(s => s.StartTime).ToListAsync();
        }

        public async Task<List<TrainingSession>> GetByUserIdAsync(string userId)
        {
            if (!IsObjectId(userId))
                return new List<TrainingSession>();

            return await Collection.Find(s => s.UserId == userId).SortByDescending(s => s.StartTime).ToListAsync();
        }

        public async Task<bool> ExistsByTrainerAsync(string trainerId)
        {
            if (!IsObjectId(trainerId))
                return false;

            return await Collection.CountDocumentsAsync(s => s.TrainerId == trainerId) > 0;
        }

        public async Task<bool> ExistsByMembershipAsync(string membershipId)
        {
            if (!IsObjectId(membershipId))
                return false;

            return await Collection.CountDocumentsAsync(s => s.MembershipId == membershipId) > 0;
        }

        public Task<TrainingSession> FindTrainerOverlapAsync(string trainerId, DateTime start, DateTime end, string exceptId = null)
        {
            return FindOverlapAsync(Builders<TrainingSession>.Filter.Eq(s => s.TrainerId, trainerId), start, end, exceptId);
        }

        public Task<TrainingSession> FindMembershipOverlapAsync(string membershipId, DateTime start, DateTime end, string exceptId = null)
        {
            return FindOverlapAsync(Builders<TrainingSession>.Filter.Eq(s => s.MembershipId, membershipId), start, end, exceptId);
        }

        private async Task<TrainingSession> FindOverlapAsync(FilterDefinition<TrainingSession> owner,
            DateTime start, DateTime end, string exceptId)
        {
            FilterDefinitionBuilder<TrainingSession> f = Builders<TrainingSession>.Filter;

            // Сесії, що могли б перетнутися: почались не раніше ніж за 2 год до кінця нового інтервалу
            FilterDefinition<TrainingSession> filter = owner &
                f.In(s => s.Status, new[] { SessionStatus.Booked, SessionStatus.Completed }) &
                f.Lt(s => s.StartTime, end) &
                f.Gt(s => s.StartTime, start.AddMinutes(-Services.ClubPolicy.MaxDurationMinutes));

            if (IsObjectId(exceptId))
                filter &= f.Ne(s => s.Id, exceptId);

            List<TrainingSession> candidates = await Collection.Find(filter).ToListAsync();

            // Інтервали [a; b) і [c; d) перетинаються, якщо a < d і c < b
            return candidates.FirstOrDefault(s => s.StartTime < end && start < s.EndTime);
        }
    }
}
