using LW4.FitnessClub.Models;
using LW4.FitnessClub.Repositories;
using LW4.FitnessClub.Services;
using LW4.FitnessClub.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace LW4.FitnessClub.Data
{
    // Тестові дані фітнес-клубу при першому запуску
    public static class DataSeeder
    {
        public static async Task SeedAsync(IServiceProvider rootServices)
        {
            using IServiceScope scope = rootServices.CreateScope();
            IServiceProvider sp = scope.ServiceProvider;

            await CreateIndexesAsync(sp.GetRequiredService<IMongoDatabase>());

            SeedSettings seed = sp.GetRequiredService<IOptions<SeedSettings>>().Value;
            IUserRepository users = sp.GetRequiredService<IUserRepository>();
            IPasswordHasher<User> hasher = sp.GetRequiredService<IPasswordHasher<User>>();

            if (!await users.AnyAdminAsync())
                await CreateUserAsync(users, hasher, seed.AdminEmail, seed.AdminPassword, seed.AdminFullName, UserRole.Admin);

            User oleh = await users.GetByEmailAsync(seed.UserEmail)
                        ?? await CreateUserAsync(users, hasher, seed.UserEmail, seed.UserPassword, seed.UserFullName, UserRole.User);
            User iryna = await users.GetByEmailAsync("iryna@fitclub.ua")
                         ?? await CreateUserAsync(users, hasher, "iryna@fitclub.ua", "Client12345!", "Ірина Мороз", UserRole.User);

            ITrainerRepository trainers = sp.GetRequiredService<ITrainerRepository>();
            if ((await trainers.GetAllAsync()).Count > 0)
                return;

            var maksym = new Trainer { FullName = "Максим Ткачук", Phone = "+380671112233", Email = "m.tkachuk@fitclub.ua", Specialization = TrainerSpecialization.Fitness, HourlyRate = 600, IsActive = true, HiredAt = new DateTime(2024, 9, 1, 9, 0, 0) };
            var sofia = new Trainer { FullName = "Софія Литвин", Phone = "+380502224455", Email = "s.lytvyn@fitclub.ua", Specialization = TrainerSpecialization.Yoga, HourlyRate = 500, IsActive = true, HiredAt = new DateTime(2025, 2, 10, 9, 0, 0) };
            var denys = new Trainer { FullName = "Денис Гордієнко", Phone = "+380931234567", Email = "d.hordiienko@fitclub.ua", Specialization = TrainerSpecialization.Boxing, HourlyRate = 800, IsActive = true, HiredAt = new DateTime(2023, 5, 15, 9, 0, 0) };
            var olha = new Trainer { FullName = "Ольга Бойко", Phone = "+380665556677", Email = "o.boiko@fitclub.ua", Specialization = TrainerSpecialization.Pilates, HourlyRate = 550, IsActive = false, HiredAt = new DateTime(2022, 1, 20, 9, 0, 0) };
            foreach (Trainer t in new[] { maksym, sofia, denys, olha })
                await trainers.CreateAsync(t);

            DateTime today = DateTime.Today;
            DateTime now = DateTime.Now;
            IMembershipRepository memberships = sp.GetRequiredService<IMembershipRepository>();

            var gold = NewMembership(oleh, "FC-100001", "Олег Савчук", "+380971234567", MembershipCategory.Gold, today.AddDays(-30), today.AddDays(60), 12);
            var platinum = NewMembership(oleh, "FC-100002", "Олег Савчук", "+380971234567", MembershipCategory.Platinum, today.AddDays(-10), today.AddDays(355), 100);
            var expired = NewMembership(oleh, "FC-100003", "Олег Савчук", "+380971234567", MembershipCategory.Standard, today.AddDays(-120), today.AddDays(-30), 8);
            var empty = NewMembership(oleh, "FC-100004", "Олег Савчук", "+380971234567", MembershipCategory.Standard, today.AddDays(-20), today.AddDays(10), 4);
            empty.RemainingVisits = 0;
            var silver = NewMembership(iryna, "FC-100005", "Ірина Мороз", "+380639876543", MembershipCategory.Silver, today.AddDays(-5), today.AddDays(85), 16);
            foreach (ClientMembership m in new[] { gold, platinum, expired, empty, silver })
                await memberships.CreateAsync(m);

            // Сесії відносно поточного часу — щоб кожен сценарій бізнес-задачі 3 можна було перевірити будь-коли
            ITrainingSessionRepository sessions = sp.GetRequiredService<ITrainingSessionRepository>();
            DateTime hourNow = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Local);

            var done = NewSession(maksym, gold, oleh, today.AddDays(-7).AddHours(18), 60, now.AddDays(-8));
            done.Status = SessionStatus.Completed;
            done.TrainerPayout = done.Price.BasePrice;
            done.CompletedAt = done.StartTime.AddMinutes(60);
            maksym.Earnings += done.TrainerPayout;

            var inTime = NewSession(maksym, gold, oleh, today.AddDays(2).AddHours(10), 60, now, "Силове тренування — спина і плечі");
            var late = NewSession(sofia, gold, oleh, hourNow.AddHours(4), 60, now.AddDays(-1), "Йога для початківців");
            var toComplete = NewSession(denys, gold, oleh, hourNow.AddHours(-2), 60, now.AddDays(-2), "Боксерська техніка");
            var toNoShow = NewSession(sofia, gold, oleh, hourNow.AddHours(-6), 60, now.AddDays(-3), "Розтяжка та мобільність");

            foreach (TrainingSession s in new[] { done, inTime, late, toComplete, toNoShow })
                await sessions.CreateAsync(s);

            // Баланс Gold: 12 візитів, 1 списано, 4 зарезервовано
            gold.ReservedVisits = 4;
            gold.RemainingVisits = 12 - 1 - 4;
            await memberships.UpdateAsync(gold);
            await trainers.UpdateAsync(maksym);
        }

        private static ClientMembership NewMembership(User owner, string card, string name, string phone,
            MembershipCategory category, DateTime start, DateTime end, int visits)
        {
            return new ClientMembership
            {
                UserId = owner.Id,
                CardNumber = card,
                ClientName = name,
                ClientPhone = phone,
                Category = category,
                Status = MembershipStatus.Active,
                StartDate = start.Date,
                EndDate = end.Date,
                TotalVisits = visits,
                RemainingVisits = visits,
                ReservedVisits = 0,
                CreatedAt = DateTime.Now
            };
        }

        private static TrainingSession NewSession(Trainer trainer, ClientMembership membership, User owner,
            DateTime start, int minutes, DateTime createdAt, string comment = null)
        {
            return new TrainingSession
            {
                TrainerId = trainer.Id,
                MembershipId = membership.Id,
                UserId = owner.Id,
                StartTime = DateTime.SpecifyKind(start, DateTimeKind.Local),
                DurationMinutes = minutes,
                Status = SessionStatus.Booked,
                VisitReserved = !ClubPolicy.HasFreeEntry(membership.Category),
                Price = ClubService.CalculatePrice(trainer, membership, minutes),
                Comment = comment,
                CreatedAt = createdAt
            };
        }

        private static async Task<User> CreateUserAsync(IUserRepository users, IPasswordHasher<User> hasher,
            string email, string password, string fullName, UserRole role)
        {
            var user = new User { Email = email.ToLowerInvariant(), FullName = fullName, Role = role, CreatedAt = DateTime.UtcNow };
            user.PasswordHash = hasher.HashPassword(user, password);
            await users.CreateAsync(user);
            return user;
        }

        private static async Task CreateIndexesAsync(IMongoDatabase db)
        {
            await db.GetCollection<User>(CollectionNames.Users).Indexes.CreateOneAsync(
                new CreateIndexModel<User>(Builders<User>.IndexKeys.Ascending(u => u.Email),
                    new CreateIndexOptions { Unique = true }));

            await db.GetCollection<Trainer>(CollectionNames.Trainers).Indexes.CreateOneAsync(
                new CreateIndexModel<Trainer>(Builders<Trainer>.IndexKeys.Ascending(t => t.Email),
                    new CreateIndexOptions { Unique = true }));

            await db.GetCollection<ClientMembership>(CollectionNames.Memberships).Indexes.CreateOneAsync(
                new CreateIndexModel<ClientMembership>(Builders<ClientMembership>.IndexKeys.Ascending(m => m.CardNumber),
                    new CreateIndexOptions { Unique = true }));

            // Пошук зайнятих слотів тренера
            await db.GetCollection<TrainingSession>(CollectionNames.Sessions).Indexes.CreateOneAsync(
                new CreateIndexModel<TrainingSession>(Builders<TrainingSession>.IndexKeys
                    .Ascending(s => s.TrainerId).Ascending(s => s.StartTime)));
        }
    }
}
