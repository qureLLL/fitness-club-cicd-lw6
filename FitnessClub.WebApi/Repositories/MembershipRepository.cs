using LW4.FitnessClub.Models;
using MongoDB.Driver;

namespace LW4.FitnessClub.Repositories
{
    public class MembershipRepository : MongoRepository<ClientMembership>, IMembershipRepository
    {
        public MembershipRepository(IMongoDatabase database)
            : base(database, CollectionNames.Memberships)
        {
        }

        public async Task<List<ClientMembership>> GetByUserIdAsync(string userId)
        {
            if (!IsObjectId(userId))
                return new List<ClientMembership>();

            return await Collection.Find(m => m.UserId == userId)
                .SortByDescending(m => m.EndDate)
                .ToListAsync();
        }

        public async Task<bool> CardNumberExistsAsync(string cardNumber, string exceptId = null)
        {
            FilterDefinition<ClientMembership> filter = Builders<ClientMembership>.Filter.Eq(m => m.CardNumber, cardNumber);
            if (IsObjectId(exceptId))
                filter &= Builders<ClientMembership>.Filter.Ne(m => m.Id, exceptId);

            return await Collection.CountDocumentsAsync(filter) > 0;
        }
    }
}
