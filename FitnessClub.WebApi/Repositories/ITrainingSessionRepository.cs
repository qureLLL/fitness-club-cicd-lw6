using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.Repositories
{
    public interface ITrainingSessionRepository : IRepository<TrainingSession>
    {
        Task<List<TrainingSession>> GetByTrainerIdAsync(string trainerId);
        Task<List<TrainingSession>> GetByMembershipIdAsync(string membershipId);
        Task<List<TrainingSession>> GetByUserIdAsync(string userId);
        Task<bool> ExistsByTrainerAsync(string trainerId);
        Task<bool> ExistsByMembershipAsync(string membershipId);

        // Заброньована або проведена сесія тренера, що перетинається з інтервалом [start; end)
        Task<TrainingSession> FindTrainerOverlapAsync(string trainerId, DateTime start, DateTime end, string exceptId = null);

        // Те саме для клієнта за абонементом — клієнт не може бути на двох заняттях одночасно
        Task<TrainingSession> FindMembershipOverlapAsync(string membershipId, DateTime start, DateTime end, string exceptId = null);
    }
}
