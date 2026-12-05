using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User> GetByEmailAsync(string email);
        Task<bool> AnyAdminAsync();
    }
}
