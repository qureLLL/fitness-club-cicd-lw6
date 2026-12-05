using LW4.FitnessClub.Models;
using MongoDB.Driver;

namespace LW4.FitnessClub.Repositories
{
    public class TrainerRepository : MongoRepository<Trainer>, ITrainerRepository
    {
        public TrainerRepository(IMongoDatabase database)
            : base(database, CollectionNames.Trainers)
        {
        }

        public async Task<bool> EmailExistsAsync(string email, string exceptId = null)
        {
            FilterDefinition<Trainer> filter = Builders<Trainer>.Filter.Eq(t => t.Email, email);
            if (IsObjectId(exceptId))
                filter &= Builders<Trainer>.Filter.Ne(t => t.Id, exceptId);

            return await Collection.CountDocumentsAsync(filter) > 0;
        }

        public async Task<List<Trainer>> GetActiveAsync()
        {
            return await Collection.Find(t => t.IsActive).SortBy(t => t.FullName).ToListAsync();
        }
    }
}
