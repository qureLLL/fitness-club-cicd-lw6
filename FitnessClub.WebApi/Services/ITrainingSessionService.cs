using LW4.FitnessClub.DTOs.Sessions;

namespace LW4.FitnessClub.Services
{
    public interface ITrainingSessionService
    {
        Task<List<SessionResponseDto>> GetAllAsync();
        Task<List<SessionResponseDto>> GetByUserAsync(string userId);
        Task<SessionResponseDto> GetByIdAsync(string id, string userId, bool isAdmin);
        Task<SessionResponseDto> UpdateAsync(string id, UpdateSessionDto dto);
        Task DeleteAsync(string id);
    }
}
