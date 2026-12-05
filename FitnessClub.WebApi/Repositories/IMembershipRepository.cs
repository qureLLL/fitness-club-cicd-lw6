using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.Repositories
{
    public interface IMembershipRepository : IRepository<ClientMembership>
    {
        Task<List<ClientMembership>> GetByUserIdAsync(string userId);
        Task<bool> CardNumberExistsAsync(string cardNumber, string exceptId = null);
    }
}
