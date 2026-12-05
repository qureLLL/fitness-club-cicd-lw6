using AutoMapper;
using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.Exceptions;
using LW4.FitnessClub.Models;
using LW4.FitnessClub.Repositories;

namespace LW4.FitnessClub.Services
{
    public class ClubService : IClubService
    {
        private readonly ITrainerRepository _trainers;
        private readonly IMembershipRepository _memberships;
        private readonly ITrainingSessionRepository _sessions;
        private readonly IMapper _mapper;

        public ClubService(ITrainerRepository trainers, IMembershipRepository memberships,
            ITrainingSessionRepository sessions, IMapper mapper)
        {
            _trainers = trainers;
            _memberships = memberships;
            _sessions = sessions;
            _mapper = mapper;
        }

        // ================= Бізнес-задача 1: запис на тренування =================
        public async Task<SessionResponseDto> BookSessionAsync(BookSessionDto dto, string userId, bool isAdmin)
        {
            DateTime start = ToLocal(dto.StartTime);
            DateTime end = start.AddMinutes(dto.DurationMinutes);

            // Правило 1: абонемент активний, не прострочений і має доступне відвідування
            ClientMembership membership = await GetMembershipAsync(dto.MembershipId);
            if (!isAdmin && membership.UserId != userId)
                throw new ForbiddenException("Записатися можна лише за власним абонементом");

            EnsureMembershipUsable(membership, start);

            bool freeEntry = ClubPolicy.HasFreeEntry(membership.Category);
            if (!freeEntry && membership.RemainingVisits < 1)
                throw new ConflictException("На абонементі не залишилося доступних відвідувань (RemainingVisits = 0)");

            // Правило 2: тренер активний, і в нього вільний цей час
            Trainer trainer = await GetTrainerAsync(dto.TrainerId);
            if (!trainer.IsActive)
                throw new ConflictException($"Тренер {trainer.FullName} зараз не працює в клубі");

            TrainingSession busy = await _sessions.FindTrainerOverlapAsync(trainer.Id, start, end);
            if (busy != null)
                throw new ConflictException(
                    $"У тренера вже є тренування {busy.StartTime:dd.MM.yyyy HH:mm}–{busy.EndTime:HH:mm}, оберіть інший час");

            TrainingSession clientBusy = await _sessions.FindMembershipOverlapAsync(membership.Id, start, end);
            if (clientBusy != null)
                throw new ConflictException(
                    $"Клієнт уже записаний на {clientBusy.StartTime:dd.MM.yyyy HH:mm} — заняття перетинаються");

            // Правила 3–4: сесія в статусі Booked, вартість фіксується (бізнес-задача 2)
            TrainingSession session = _mapper.Map<TrainingSession>(dto);
            session.StartTime = start;
            session.UserId = membership.UserId;
            session.Status = SessionStatus.Booked;
            session.VisitReserved = !freeEntry;
            session.Price = CalculatePrice(trainer, membership, dto.DurationMinutes);
            session.TrainerPayout = 0;
            session.CreatedAt = DateTime.Now;
            await _sessions.CreateAsync(session);

            // Одне відвідування тимчасово резервується (для Platinum — ні)
            if (session.VisitReserved)
            {
                membership.RemainingVisits -= 1;
                membership.ReservedVisits += 1;
                await _memberships.UpdateAsync(membership);
            }

            return _mapper.Map<SessionResponseDto>(session);
        }

        // ================= Бізнес-задача 2: розрахунок вартості =================
        public async Task<SessionPriceDto> QuotePriceAsync(string trainerId, string membershipId, int durationMinutes,
            string userId, bool isAdmin)
        {
            if (durationMinutes < ClubPolicy.MinDurationMinutes || durationMinutes > ClubPolicy.MaxDurationMinutes)
                throw new BadRequestException(
                    $"Тривалість заняття від {ClubPolicy.MinDurationMinutes} до {ClubPolicy.MaxDurationMinutes} хв");

            Trainer trainer = await GetTrainerAsync(trainerId);
            ClientMembership membership = await GetMembershipAsync(membershipId);
            if (!isAdmin && membership.UserId != userId)
                throw new ForbiddenException("Це абонемент іншого клієнта");

            return _mapper.Map<SessionPriceDto>(CalculatePrice(trainer, membership, durationMinutes));
        }

        public async Task<SessionPriceDto> RecalculatePriceAsync(string sessionId, string userId, bool isAdmin)
        {
            TrainingSession session = await GetSessionAsync(sessionId);
            if (!isAdmin && session.UserId != userId)
                throw new ForbiddenException("Це тренування іншого клієнта");

            if (session.Status != SessionStatus.Booked)
                throw new ConflictException($"Вартість фіксується лише для заброньованих занять (поточний статус: {session.Status})");

            Trainer trainer = await GetTrainerAsync(session.TrainerId);
            ClientMembership membership = await GetMembershipAsync(session.MembershipId);

            session.Price = CalculatePrice(trainer, membership, session.DurationMinutes);
            await _sessions.UpdateAsync(session);

            return _mapper.Map<SessionPriceDto>(session.Price);
        }

        // Ціна = погодинна ставка тренера × тривалість; Gold/Platinum — знижка 20 %
        public static SessionPrice CalculatePrice(Trainer trainer, ClientMembership membership, int durationMinutes)
        {
            decimal basePrice = Math.Round(trainer.HourlyRate * durationMinutes / 60m, 2);
            int discountPercent = ClubPolicy.HasLoyaltyDiscount(membership.Category) ? ClubPolicy.LoyaltyDiscountPercent : 0;
            decimal discount = Math.Round(basePrice * discountPercent / 100m, 2);

            return new SessionPrice
            {
                HourlyRate = trainer.HourlyRate,
                DurationMinutes = durationMinutes,
                BasePrice = basePrice,
                Category = membership.Category,
                DiscountPercent = discountPercent,
                DiscountAmount = discount,
                FinalPrice = basePrice - discount,
                FreeEntry = ClubPolicy.HasFreeEntry(membership.Category),
                CalculatedAt = DateTime.Now
            };
        }

        // ================= Бізнес-задача 3: завершення, скасування, неявка =================
        public async Task<SessionOutcomeDto> CompleteSessionAsync(string sessionId)
        {
            TrainingSession session = await GetBookedSessionAsync(sessionId);
            if (session.StartTime > DateTime.Now)
                throw new ConflictException($"Заняття ще не почалося (початок {session.StartTime:dd.MM.yyyy HH:mm})");

            ClientMembership membership = await GetMembershipAsync(session.MembershipId);
            Trainer trainer = await GetTrainerAsync(session.TrainerId);

            // Зарезервоване відвідування остаточно списується
            if (session.VisitReserved)
            {
                membership.ReservedVisits = Math.Max(0, membership.ReservedVisits - 1);
                await _memberships.UpdateAsync(membership);
            }

            // Тренеру нараховується винагорода — повна ставка за заняття
            session.TrainerPayout = session.Price.BasePrice;
            trainer.Earnings += session.TrainerPayout;
            await _trainers.UpdateAsync(trainer);

            session.Status = SessionStatus.Completed;
            session.CompletedAt = DateTime.Now;
            await _sessions.UpdateAsync(session);

            return Outcome(session, membership, trainer, visitReturned: false, visitWrittenOff: session.VisitReserved,
                "Тренування проведено, відвідування списано, тренеру нараховано винагороду");
        }

        public async Task<SessionOutcomeDto> CancelSessionAsync(string sessionId, string userId, bool isAdmin)
        {
            TrainingSession session = await GetBookedSessionAsync(sessionId);
            if (!isAdmin && session.UserId != userId)
                throw new ForbiddenException("Скасувати можна лише власне тренування");

            double hoursLeft = (session.StartTime - DateTime.Now).TotalHours;
            if (hoursLeft <= 0)
                throw new ConflictException("Заняття вже почалося — його можна лише завершити або зафіксувати неявку");

            if (hoursLeft > ClubPolicy.FreeCancellationHours)
                return await CancelInTimeAsync(session, hoursLeft);

            return await ForfeitAsync(session, hoursLeft,
                $"Пізнє скасування (менш ніж за {ClubPolicy.FreeCancellationHours} год): заняття згоріло, тренеру виплачено компенсацію {ClubPolicy.LateCompensationPercent} %");
        }

        public async Task<SessionOutcomeDto> MarkNoShowAsync(string sessionId)
        {
            TrainingSession session = await GetBookedSessionAsync(sessionId);
            if (session.StartTime > DateTime.Now)
                throw new ConflictException("Неявку можна зафіксувати лише після початку заняття");

            return await ForfeitAsync(session, (session.StartTime - DateTime.Now).TotalHours,
                $"Неявка без попередження: заняття згоріло, тренеру виплачено компенсацію {ClubPolicy.LateCompensationPercent} %");
        }

        // Своєчасне скасування: слот тренера звільняється, візит повертається на картку
        private async Task<SessionOutcomeDto> CancelInTimeAsync(TrainingSession session, double hoursLeft)
        {
            ClientMembership membership = await GetMembershipAsync(session.MembershipId);
            Trainer trainer = await GetTrainerAsync(session.TrainerId);

            if (session.VisitReserved)
            {
                membership.ReservedVisits = Math.Max(0, membership.ReservedVisits - 1);
                membership.RemainingVisits += 1;
                await _memberships.UpdateAsync(membership);
            }

            session.Status = SessionStatus.Cancelled;
            session.CancelledAt = DateTime.Now;
            session.TrainerPayout = 0;
            await _sessions.UpdateAsync(session);

            SessionOutcomeDto result = Outcome(session, membership, trainer, visitReturned: session.VisitReserved, visitWrittenOff: false,
                $"Запис скасовано вчасно (більш ніж за {ClubPolicy.FreeCancellationHours} год): графік тренера звільнено" +
                (session.VisitReserved ? ", відвідування повернуто на картку" : ""));
            result.HoursBeforeStart = Math.Round(hoursLeft, 1);
            return result;
        }

        // Пізнє скасування або неявка: візит згорає, тренеру — 60 % ставки
        private async Task<SessionOutcomeDto> ForfeitAsync(TrainingSession session, double hoursLeft, string message)
        {
            ClientMembership membership = await GetMembershipAsync(session.MembershipId);
            Trainer trainer = await GetTrainerAsync(session.TrainerId);

            if (session.VisitReserved)
            {
                membership.ReservedVisits = Math.Max(0, membership.ReservedVisits - 1);
                await _memberships.UpdateAsync(membership);
            }

            session.TrainerPayout = Math.Round(session.Price.BasePrice * ClubPolicy.LateCompensationPercent / 100m, 2);
            trainer.Earnings += session.TrainerPayout;
            await _trainers.UpdateAsync(trainer);

            session.Status = SessionStatus.Forfeited;
            session.CancelledAt = DateTime.Now;
            await _sessions.UpdateAsync(session);

            SessionOutcomeDto result = Outcome(session, membership, trainer, visitReturned: false, visitWrittenOff: session.VisitReserved, message);
            result.HoursBeforeStart = Math.Round(hoursLeft, 1);
            return result;
        }

        // ================= Аналітика клубу на базі LINQ (ЛР5) =================
        public async Task<ClubAnalyticsDto> GetClubAnalyticsAsync()
        {
            List<Trainer> trainers = await _trainers.GetAllAsync();
            List<ClientMembership> memberships = await _memberships.GetAllAsync();
            List<TrainingSession> sessions = await _sessions.GetAllAsync();

            List<Trainer> activeTrainers = trainers.Where(t => t.IsActive).ToList();
            Trainer topEarner = trainers.OrderByDescending(t => t.Earnings).FirstOrDefault();

            List<TrainingSession> paidSessions = sessions
                .Where(s => (s.Status == SessionStatus.Completed || s.Status == SessionStatus.Forfeited) && s.Price != null)
                .ToList();

            return new ClubAnalyticsDto
            {
                TotalTrainers = trainers.Count,
                ActiveTrainersCount = activeTrainers.Count,
                AverageTrainerHourlyRate = activeTrainers.Count > 0
                    ? Math.Round(activeTrainers.Average(t => t.HourlyRate), 2)
                    : 0m,
                TopEarnerTrainerName = topEarner?.FullName ?? "Немає даних",
                TopEarnerAmount = topEarner?.Earnings ?? 0m,

                TotalMemberships = memberships.Count,
                ActiveMembershipsCount = memberships.Count(m => m.Status == MembershipStatus.Active && m.EndDate.Date >= DateTime.Today),
                TotalRemainingVisits = memberships.Where(m => m.Status == MembershipStatus.Active).Sum(m => m.RemainingVisits),

                TotalSessions = sessions.Count,
                CompletedSessionsCount = sessions.Count(s => s.Status == SessionStatus.Completed),
                ForfeitedSessionsCount = sessions.Count(s => s.Status == SessionStatus.Forfeited),
                AverageSessionFinalPrice = paidSessions.Count > 0
                    ? Math.Round(paidSessions.Average(s => s.Price.FinalPrice), 2)
                    : 0m,
                TotalClubRevenue = Math.Round(paidSessions.Sum(s => s.Price.FinalPrice), 2)
            };
        }

        public async Task<List<Trainer>> GetActiveTrainersByMinRateAsync(decimal minHourlyRate)
        {
            if (minHourlyRate < 0)
                throw new BadRequestException("Мінімальна погодинна ставка не може бути від'ємною");

            List<Trainer> trainers = await _trainers.GetAllAsync();
            return trainers
                .Where(t => t.IsActive && t.HourlyRate >= minHourlyRate)
                .OrderByDescending(t => t.HourlyRate)
                .ThenBy(t => t.FullName)
                .ToList();
        }

        // ================= допоміжні методи =================
        private static void EnsureMembershipUsable(ClientMembership membership, DateTime start)
        {
            if (membership.Status != MembershipStatus.Active)
                throw new ConflictException($"Абонемент {membership.CardNumber} не активний (статус {membership.Status})");

            if (membership.EndDate.Date < DateTime.Today)
                throw new ConflictException($"Термін дії абонемента {membership.CardNumber} минув {membership.EndDate:dd.MM.yyyy}");

            if (start.Date < membership.StartDate.Date || start.Date > membership.EndDate.Date)
                throw new ConflictException(
                    $"Дата заняття поза терміном дії абонемента ({membership.StartDate:dd.MM.yyyy} – {membership.EndDate:dd.MM.yyyy})");
        }

        private SessionOutcomeDto Outcome(TrainingSession session, ClientMembership membership, Trainer trainer,
            bool visitReturned, bool visitWrittenOff, string message)
        {
            return new SessionOutcomeDto
            {
                SessionId = session.Id,
                Status = session.Status,
                HoursBeforeStart = Math.Round((session.StartTime - DateTime.Now).TotalHours, 1),
                VisitReturned = visitReturned,
                VisitWrittenOff = visitWrittenOff,
                RemainingVisits = membership.RemainingVisits,
                TrainerPayout = session.TrainerPayout,
                TrainerEarnings = trainer.Earnings,
                Message = message
            };
        }

        private static DateTime ToLocal(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
                return value.ToLocalTime();
            return DateTime.SpecifyKind(value, DateTimeKind.Local);
        }

        private async Task<TrainingSession> GetSessionAsync(string id)
        {
            return await _sessions.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Тренування з Id = {id} не знайдено");
        }

        private async Task<TrainingSession> GetBookedSessionAsync(string id)
        {
            TrainingSession session = await GetSessionAsync(id);
            if (session.Status != SessionStatus.Booked)
                throw new ConflictException($"Операція можлива лише для заброньованого заняття (поточний статус: {session.Status})");
            return session;
        }

        private async Task<Trainer> GetTrainerAsync(string id)
        {
            return await _trainers.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Тренера з Id = {id} не знайдено");
        }

        private async Task<ClientMembership> GetMembershipAsync(string id)
        {
            return await _memberships.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Абонемент з Id = {id} не знайдено");
        }
    }
}
