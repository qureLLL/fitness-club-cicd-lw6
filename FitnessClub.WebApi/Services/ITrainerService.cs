using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.DTOs.Trainers;

namespace LW4.FitnessClub.Services
{
    public interface ITrainerService
    {
        Task<List<TrainerResponseDto>> GetAllAsync(bool activeOnly);
        Task<TrainerResponseDto> GetByIdAsync(string id);
        Task<List<SessionResponseDto>> GetScheduleAsync(string trainerId);
        Task<TrainerResponseDto> CreateAsync(CreateTrainerDto dto);
        Task<TrainerResponseDto> UpdateAsync(string id, UpdateTrainerDto dto);
        Task DeleteAsync(string id);
    }
}
