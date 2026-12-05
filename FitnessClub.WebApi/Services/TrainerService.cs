using AutoMapper;
using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.DTOs.Trainers;
using LW4.FitnessClub.Exceptions;
using LW4.FitnessClub.Models;
using LW4.FitnessClub.Repositories;

namespace LW4.FitnessClub.Services
{
    public class TrainerService : ITrainerService
    {
        private readonly ITrainerRepository _trainers;
        private readonly ITrainingSessionRepository _sessions;
        private readonly IMapper _mapper;

        public TrainerService(ITrainerRepository trainers, ITrainingSessionRepository sessions, IMapper mapper)
        {
            _trainers = trainers;
            _sessions = sessions;
            _mapper = mapper;
        }

        public async Task<List<TrainerResponseDto>> GetAllAsync(bool activeOnly)
        {
            List<Trainer> list = activeOnly ? await _trainers.GetActiveAsync() : await _trainers.GetAllAsync();
            return _mapper.Map<List<TrainerResponseDto>>(list);
        }

        public async Task<TrainerResponseDto> GetByIdAsync(string id)
        {
            return _mapper.Map<TrainerResponseDto>(await GetExistingAsync(id));
        }

        public async Task<List<SessionResponseDto>> GetScheduleAsync(string trainerId)
        {
            await GetExistingAsync(trainerId);
            return _mapper.Map<List<SessionResponseDto>>(await _sessions.GetByTrainerIdAsync(trainerId));
        }

        public async Task<TrainerResponseDto> CreateAsync(CreateTrainerDto dto)
        {
            string email = dto.Email.Trim().ToLowerInvariant();
            if (await _trainers.EmailExistsAsync(email))
                throw new ConflictException($"Тренер з email {email} вже працює в клубі");

            Trainer trainer = _mapper.Map<Trainer>(dto);
            trainer.Email = email;
            trainer.IsActive = true;
            trainer.Earnings = 0;
            trainer.HiredAt = DateTime.Now;

            await _trainers.CreateAsync(trainer);
            return _mapper.Map<TrainerResponseDto>(trainer);
        }

        public async Task<TrainerResponseDto> UpdateAsync(string id, UpdateTrainerDto dto)
        {
            Trainer trainer = await GetExistingAsync(id);

            string email = dto.Email.Trim().ToLowerInvariant();
            if (await _trainers.EmailExistsAsync(email, id))
                throw new ConflictException($"Тренер з email {email} вже працює в клубі");

            _mapper.Map(dto, trainer);   // Id, Earnings і HiredAt не змінюються
            trainer.Email = email;

            await _trainers.UpdateAsync(trainer);
            return _mapper.Map<TrainerResponseDto>(trainer);
        }

        public async Task DeleteAsync(string id)
        {
            await GetExistingAsync(id);

            if (await _sessions.ExistsByTrainerAsync(id))
                throw new ConflictException("У тренера є тренування в історії — замість видалення зробіть його неактивним (IsActive = false)");

            await _trainers.DeleteAsync(id);
        }

        private async Task<Trainer> GetExistingAsync(string id)
        {
            return await _trainers.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Тренера з Id = {id} не знайдено");
        }
    }
}
