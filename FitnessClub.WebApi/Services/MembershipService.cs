using AutoMapper;
using LW4.FitnessClub.DTOs.Memberships;
using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.Exceptions;
using LW4.FitnessClub.Models;
using LW4.FitnessClub.Repositories;

namespace LW4.FitnessClub.Services
{
    public class MembershipService : IMembershipService
    {
        private readonly IMembershipRepository _memberships;
        private readonly ITrainingSessionRepository _sessions;
        private readonly IUserRepository _users;
        private readonly IMapper _mapper;

        public MembershipService(IMembershipRepository memberships, ITrainingSessionRepository sessions,
            IUserRepository users, IMapper mapper)
        {
            _memberships = memberships;
            _sessions = sessions;
            _users = users;
            _mapper = mapper;
        }

        public async Task<List<MembershipResponseDto>> GetAllAsync()
        {
            return _mapper.Map<List<MembershipResponseDto>>(await _memberships.GetAllAsync());
        }

        public async Task<List<MembershipResponseDto>> GetByUserAsync(string userId)
        {
            return _mapper.Map<List<MembershipResponseDto>>(await _memberships.GetByUserIdAsync(userId));
        }

        public async Task<MembershipResponseDto> GetByIdAsync(string id, string userId, bool isAdmin)
        {
            return _mapper.Map<MembershipResponseDto>(await GetAccessibleAsync(id, userId, isAdmin));
        }

        public async Task<List<SessionResponseDto>> GetSessionsAsync(string id, string userId, bool isAdmin)
        {
            await GetAccessibleAsync(id, userId, isAdmin);
            return _mapper.Map<List<SessionResponseDto>>(await _sessions.GetByMembershipIdAsync(id));
        }

        public async Task<MembershipResponseDto> CreateAsync(CreateMembershipDto dto)
        {
            await EnsureUserExistsAsync(dto.UserId);

            if (await _memberships.CardNumberExistsAsync(dto.CardNumber))
                throw new ConflictException($"Картка {dto.CardNumber} вже видана іншому клієнту");

            ClientMembership membership = _mapper.Map<ClientMembership>(dto);
            membership.StartDate = dto.StartDate.Date;
            membership.EndDate = dto.EndDate.Date;
            membership.Status = MembershipStatus.Active;
            membership.ReservedVisits = 0;
            membership.CreatedAt = DateTime.Now;

            await _memberships.CreateAsync(membership);
            return _mapper.Map<MembershipResponseDto>(membership);
        }

        public async Task<MembershipResponseDto> UpdateAsync(string id, UpdateMembershipDto dto)
        {
            ClientMembership membership = await GetExistingAsync(id);
            await EnsureUserExistsAsync(dto.UserId);

            if (await _memberships.CardNumberExistsAsync(dto.CardNumber, id))
                throw new ConflictException($"Картка {dto.CardNumber} вже видана іншому клієнту");

            if (dto.RemainingVisits + membership.ReservedVisits > dto.TotalVisits)
                throw new BadRequestException(
                    $"Залишок ({dto.RemainingVisits}) разом із зарезервованими ({membership.ReservedVisits}) перевищує загальну кількість відвідувань");

            _mapper.Map(dto, membership);   // ReservedVisits і CreatedAt не змінюються
            membership.StartDate = dto.StartDate.Date;
            membership.EndDate = dto.EndDate.Date;

            await _memberships.UpdateAsync(membership);
            return _mapper.Map<MembershipResponseDto>(membership);
        }

        public async Task DeleteAsync(string id)
        {
            await GetExistingAsync(id);

            if (await _sessions.ExistsByMembershipAsync(id))
                throw new ConflictException("За абонементом є тренування — закрийте його (Status = Closed) замість видалення");

            await _memberships.DeleteAsync(id);
        }

        private async Task EnsureUserExistsAsync(string userId)
        {
            if (await _users.GetByIdAsync(userId) == null)
                throw new NotFoundException($"Користувача з Id = {userId} не знайдено");
        }

        private async Task<ClientMembership> GetExistingAsync(string id)
        {
            return await _memberships.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Абонемент з Id = {id} не знайдено");
        }

        private async Task<ClientMembership> GetAccessibleAsync(string id, string userId, bool isAdmin)
        {
            ClientMembership membership = await GetExistingAsync(id);
            if (!isAdmin && membership.UserId != userId)
                throw new ForbiddenException("Це абонемент іншого клієнта");
            return membership;
        }
    }
}
