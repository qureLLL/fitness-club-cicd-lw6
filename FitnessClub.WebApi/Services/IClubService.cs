using LW4.FitnessClub.DTOs.Sessions;

namespace LW4.FitnessClub.Services
{
    // Бізнес-задачі варіанта 9 «Фітнес-клуб»
    public interface IClubService
    {
        // 1. Запис клієнта на індивідуальне тренування
        Task<SessionResponseDto> BookSessionAsync(BookSessionDto dto, string userId, bool isAdmin);

        // 2. Розрахунок вартості заняття за категорією абонемента
        Task<SessionPriceDto> QuotePriceAsync(string trainerId, string membershipId, int durationMinutes, string userId, bool isAdmin);
        Task<SessionPriceDto> RecalculatePriceAsync(string sessionId, string userId, bool isAdmin);

        // 3. Завершення заняття або обробка неявки / скасування
        Task<SessionOutcomeDto> CompleteSessionAsync(string sessionId);
        Task<SessionOutcomeDto> CancelSessionAsync(string sessionId, string userId, bool isAdmin);
        Task<SessionOutcomeDto> MarkNoShowAsync(string sessionId);

        // 4. Аналітика клубу на базі LINQ (ЛР5 Завдання 2)
        Task<ClubAnalyticsDto> GetClubAnalyticsAsync();
        Task<List<Models.Trainer>> GetActiveTrainersByMinRateAsync(decimal minHourlyRate);
    }
}
