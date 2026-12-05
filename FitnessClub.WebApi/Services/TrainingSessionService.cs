using AutoMapper;
using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.Exceptions;
using LW4.FitnessClub.Models;
using LW4.FitnessClub.Repositories;

namespace LW4.FitnessClub.Services
{
    public class TrainingSessionService : ITrainingSessionService
    {
        private readonly ITrainingSessionRepository _sessions;
        private readonly ITrainerRepository _trainers;
        private readonly IMembershipRepository _memberships;
        private readonly IMapper _mapper;

        public TrainingSessionService(ITrainingSessionRepository sessions, ITrainerRepository trainers,
            IMembershipRepository memberships, IMapper mapper)
        {
            _sessions = sessions;
            _trainers = trainers;
            _memberships = memberships;
            _mapper = mapper;
        }

        public async Task<List<SessionResponseDto>> GetAllAsync()
        {
            List<TrainingSession> all = await _sessions.GetAllAsync();
            return _mapper.Map<List<SessionResponseDto>>(all.OrderBy(s => s.StartTime).ToList());
        }

        public async Task<List<SessionResponseDto>> GetByUserAsync(string userId)
        {
            return _mapper.Map<List<SessionResponseDto>>(await _sessions.GetByUserIdAsync(userId));
        }

        public async Task<SessionResponseDto> GetByIdAsync(string id, string userId, bool isAdmin)
        {
            TrainingSession session = await GetExistingAsync(id);
            if (!isAdmin && session.UserId != userId)
                throw new ForbiddenException("Це тренування іншого клієнта");
            return _mapper.Map<SessionResponseDto>(session);
        }

        // Перенесення заброньованого заняття (адміністратор)
        public async Task<SessionResponseDto> UpdateAsync(string id, UpdateSessionDto dto)
        {
            TrainingSession session = await GetExistingAsync(id);
            if (session.Status != SessionStatus.Booked)
                throw new ConflictException($"Змінити можна лише заброньоване заняття (поточний статус: {session.Status})");

            Trainer trainer = await _trainers.GetByIdAsync(dto.TrainerId)
                              ?? throw new NotFoundException($"Тренера з Id = {dto.TrainerId} не знайдено");
            if (!trainer.IsActive)
                throw new ConflictException($"Тренер {trainer.FullName} зараз не працює в клубі");

            DateTime start = DateTime.SpecifyKind(dto.StartTime, DateTimeKind.Local);
            DateTime end = start.AddMinutes(dto.DurationMinutes);

            if (await _sessions.FindTrainerOverlapAsync(trainer.Id, start, end, id) != null)
                throw new ConflictException("У тренера вже є тренування в цей час");
            if (await _sessions.FindMembershipOverlapAsync(session.MembershipId, start, end, id) != null)
                throw new ConflictException("Клієнт уже записаний на інше заняття в цей час");

            ClientMembership membership = await _memberships.GetByIdAsync(session.MembershipId);

            _mapper.Map(dto, session);
            session.StartTime = start;
            session.Price = ClubService.CalculatePrice(trainer, membership, dto.DurationMinutes);

            await _sessions.UpdateAsync(session);
            return _mapper.Map<SessionResponseDto>(session);
        }

        // Видалення запису: якщо заняття ще заброньоване — зарезервований візит повертається
        public async Task DeleteAsync(string id)
        {
            TrainingSession session = await GetExistingAsync(id);

            if (session.Status == SessionStatus.Booked && session.VisitReserved)
            {
                ClientMembership membership = await _memberships.GetByIdAsync(session.MembershipId);
                if (membership != null)
                {
                    membership.ReservedVisits = Math.Max(0, membership.ReservedVisits - 1);
                    membership.RemainingVisits += 1;
                    await _memberships.UpdateAsync(membership);
                }
            }

            await _sessions.DeleteAsync(id);
        }

        private async Task<TrainingSession> GetExistingAsync(string id)
        {
            return await _sessions.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Тренування з Id = {id} не знайдено");
        }
    }
}
