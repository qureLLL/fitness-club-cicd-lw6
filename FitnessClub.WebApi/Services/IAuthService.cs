using LW4.FitnessClub.DTOs.Auth;

namespace LW4.FitnessClub.Services
{
    public interface IAuthService
    {
        Task<UserResponseDto> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
        Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto);
        Task<UserResponseDto> GetCurrentUserAsync(string userId);
    }
}
