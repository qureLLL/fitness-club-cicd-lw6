using LW4.FitnessClub.DTOs.Memberships;
using LW4.FitnessClub.DTOs.Sessions;

namespace LW4.FitnessClub.Services
{
    public interface IMembershipService
    {
        Task<List<MembershipResponseDto>> GetAllAsync();
        Task<List<MembershipResponseDto>> GetByUserAsync(string userId);
        Task<MembershipResponseDto> GetByIdAsync(string id, string userId, bool isAdmin);
        Task<List<SessionResponseDto>> GetSessionsAsync(string id, string userId, bool isAdmin);
        Task<MembershipResponseDto> CreateAsync(CreateMembershipDto dto);
        Task<MembershipResponseDto> UpdateAsync(string id, UpdateMembershipDto dto);
        Task DeleteAsync(string id);
    }
}
