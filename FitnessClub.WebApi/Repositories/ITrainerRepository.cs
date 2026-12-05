using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.Repositories
{
    public interface ITrainerRepository : IRepository<Trainer>
    {
        Task<bool> EmailExistsAsync(string email, string exceptId = null);
        Task<List<Trainer>> GetActiveAsync();
    }
}
