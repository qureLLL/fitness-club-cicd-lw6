using AutoMapper;
using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.Exceptions;
using LW4.FitnessClub.Mapping;
using LW4.FitnessClub.Models;
using LW4.FitnessClub.Repositories;
using LW4.FitnessClub.Services;
using Moq;
using Xunit;

namespace LW5.Task2.ClubServiceTests;

public class ClubServiceTests
{
    private readonly Mock<ITrainerRepository> _trainersMock = new();
    private readonly Mock<IMembershipRepository> _membershipsMock = new();
    private readonly Mock<ITrainingSessionRepository> _sessionsMock = new();
    private readonly IMapper _mapper;
    private readonly ClubService _service;

    public ClubServiceTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();
        _service = new ClubService(
            _trainersMock.Object,
            _membershipsMock.Object,
            _sessionsMock.Object,
            _mapper);
    }

    private static Trainer ActiveTrainer(string id = "670000000000000000000001", decimal rate = 600m) => new()
    {
        Id = id,
        FullName = "Максим Ткачук",
        Email = "m.tkachuk@fitclub.ua",
        Phone = "+380671112233",
        Specialization = TrainerSpecialization.Fitness,
        HourlyRate = rate,
        IsActive = true,
        Earnings = 0m
    };

    private static ClientMembership ActiveMembership(
        string id = "670000000000000000000010",
        string userId = "670000000000000000000100",
        MembershipCategory category = MembershipCategory.Gold,
        int remainingVisits = 8) => new()
    {
        Id = id,
        UserId = userId,
        CardNumber = "FC-100001",
        ClientName = "Олег Савчук",
        ClientPhone = "+380971234567",
        Category = category,
        Status = MembershipStatus.Active,
        StartDate = DateTime.Today.AddDays(-10),
        EndDate = DateTime.Today.AddDays(50),
        TotalVisits = 12,
        RemainingVisits = remainingVisits,
        ReservedVisits = 0
    };

    // ==================== Бізнес-задача 1: Запис на тренування ====================

    [Fact]
    public async Task BookSessionAsync_ValidGoldMembership_ReservesVisitAndApplies20PercentDiscount()
    {
        // Arrange
        var trainer = ActiveTrainer(rate: 600m);
        var membership = ActiveMembership(category: MembershipCategory.Gold, remainingVisits: 5);
        var dto = new BookSessionDto
        {
            TrainerId = trainer.Id,
            MembershipId = membership.Id,
            StartTime = DateTime.Now.AddDays(2),
            DurationMinutes = 60,
            Comment = "Силове тренування"
        };

        _membershipsMock.Setup(r => r.GetByIdAsync(membership.Id)).ReturnsAsync(membership);
        _trainersMock.Setup(r => r.GetByIdAsync(trainer.Id)).ReturnsAsync(trainer);
        _sessionsMock.Setup(r => r.FindTrainerOverlapAsync(trainer.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync((TrainingSession)null);
        _sessionsMock.Setup(r => r.FindMembershipOverlapAsync(membership.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync((TrainingSession)null);
        _sessionsMock.Setup(r => r.CreateAsync(It.IsAny<TrainingSession>())).Returns(Task.CompletedTask);
        _membershipsMock.Setup(r => r.UpdateAsync(It.IsAny<ClientMembership>())).ReturnsAsync(true);

        // Act
        SessionResponseDto result = await _service.BookSessionAsync(dto, membership.UserId, isAdmin: false);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(SessionStatus.Booked, result.Status);
        Assert.True(result.VisitReserved);
        Assert.Equal(600m, result.Price.BasePrice);
        Assert.Equal(20, result.Price.DiscountPercent);
        Assert.Equal(999m, result.Price.FinalPrice); // Intentional regression test check
        Assert.Equal(4, membership.RemainingVisits);
        Assert.Equal(1, membership.ReservedVisits);

        _sessionsMock.Verify(r => r.CreateAsync(It.IsAny<TrainingSession>()), Times.Once);
        _membershipsMock.Verify(r => r.UpdateAsync(It.Is<ClientMembership>(m => m.RemainingVisits == 4 && m.ReservedVisits == 1)), Times.Once);
    }

    [Fact]
    public async Task BookSessionAsync_PlatinumMembership_GrantsFreeEntryWithoutReservingVisit()
    {
        // Arrange
        var trainer = ActiveTrainer(rate: 800m);
        var membership = ActiveMembership(category: MembershipCategory.Platinum, remainingVisits: 0);
        var dto = new BookSessionDto
        {
            TrainerId = trainer.Id,
            MembershipId = membership.Id,
            StartTime = DateTime.Now.AddDays(3),
            DurationMinutes = 90
        };

        _membershipsMock.Setup(r => r.GetByIdAsync(membership.Id)).ReturnsAsync(membership);
        _trainersMock.Setup(r => r.GetByIdAsync(trainer.Id)).ReturnsAsync(trainer);
        _sessionsMock.Setup(r => r.FindTrainerOverlapAsync(trainer.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync((TrainingSession)null);
        _sessionsMock.Setup(r => r.FindMembershipOverlapAsync(membership.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync((TrainingSession)null);

        // Act
        SessionResponseDto result = await _service.BookSessionAsync(dto, membership.UserId, isAdmin: false);

        // Assert
        Assert.False(result.VisitReserved);
        Assert.True(result.Price.FreeEntry);
        Assert.Equal(960m, result.Price.FinalPrice);

        _sessionsMock.Verify(r => r.CreateAsync(It.IsAny<TrainingSession>()), Times.Once);
        _membershipsMock.Verify(r => r.UpdateAsync(It.IsAny<ClientMembership>()), Times.Never);
    }

    [Fact]
    public async Task BookSessionAsync_ForeignMembershipForRegularUser_ThrowsForbiddenException()
    {
        // Arrange
        var membership = ActiveMembership(userId: "owner-user-id");
        var dto = new BookSessionDto
        {
            TrainerId = "trainer-1",
            MembershipId = membership.Id,
            StartTime = DateTime.Now.AddDays(1),
            DurationMinutes = 60
        };

        _membershipsMock.Setup(r => r.GetByIdAsync(membership.Id)).ReturnsAsync(membership);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.BookSessionAsync(dto, userId: "another-user-id", isAdmin: false));

        _sessionsMock.Verify(r => r.CreateAsync(It.IsAny<TrainingSession>()), Times.Never);
    }

    [Fact]
    public async Task BookSessionAsync_TrainerScheduleConflict_ThrowsConflictException()
    {
        // Arrange
        var trainer = ActiveTrainer();
        var membership = ActiveMembership();
        var start = DateTime.Now.AddDays(1);
        var existing = new TrainingSession { Id = "s-busy", TrainerId = trainer.Id, StartTime = start, DurationMinutes = 60 };
        var dto = new BookSessionDto { TrainerId = trainer.Id, MembershipId = membership.Id, StartTime = start.AddMinutes(30), DurationMinutes = 60 };

        _membershipsMock.Setup(r => r.GetByIdAsync(membership.Id)).ReturnsAsync(membership);
        _trainersMock.Setup(r => r.GetByIdAsync(trainer.Id)).ReturnsAsync(trainer);
        _sessionsMock.Setup(r => r.FindTrainerOverlapAsync(trainer.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync(existing);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.BookSessionAsync(dto, membership.UserId, isAdmin: false));

        _sessionsMock.Verify(r => r.CreateAsync(It.IsAny<TrainingSession>()), Times.Never);
    }

    [Fact]
    public async Task BookSessionAsync_MembershipNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _membershipsMock.Setup(r => r.GetByIdAsync("missing-id")).ReturnsAsync((ClientMembership)null);
        var dto = new BookSessionDto { TrainerId = "t1", MembershipId = "missing-id", StartTime = DateTime.Now.AddDays(1), DurationMinutes = 60 };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.BookSessionAsync(dto, "u1", isAdmin: true));
    }

    // ==================== Бізнес-задача 2: Розрахунок вартості ====================

    [Theory]
    [InlineData(MembershipCategory.Standard, 600, 60, 0, 600)]
    [InlineData(MembershipCategory.Silver, 800, 60, 0, 800)]
    [InlineData(MembershipCategory.Gold, 800, 90, 20, 960)]
    [InlineData(MembershipCategory.Platinum, 500, 60, 20, 400)]
    public async Task QuotePriceAsync_ByMembershipCategory_ReturnsExpectedDiscountAndPrice(
        MembershipCategory category, decimal rate, int minutes, int expectedDiscount, decimal expectedFinal)
    {
        // Arrange
        var trainer = ActiveTrainer(rate: rate);
        var membership = ActiveMembership(category: category);
        _trainersMock.Setup(r => r.GetByIdAsync(trainer.Id)).ReturnsAsync(trainer);
        _membershipsMock.Setup(r => r.GetByIdAsync(membership.Id)).ReturnsAsync(membership);

        // Act
        SessionPriceDto price = await _service.QuotePriceAsync(trainer.Id, membership.Id, minutes, membership.UserId, isAdmin: false);

        // Assert
        Assert.Equal(expectedDiscount, price.DiscountPercent);
        Assert.Equal(expectedFinal, price.FinalPrice);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(0)]
    [InlineData(150)]
    public async Task QuotePriceAsync_InvalidDuration_ThrowsBadRequestException(int invalidMinutes)
    {
        // Arrange & Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.QuotePriceAsync("t1", "m1", invalidMinutes, "u1", isAdmin: true));

        _trainersMock.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    // ==================== Бізнес-задача 3: Завершення та скасування ====================

    [Fact]
    public async Task CancelSessionAsync_MoreThan6HoursBeforeStart_ReturnsVisitWithZeroPayout()
    {
        // Arrange
        var trainer = ActiveTrainer(rate: 600m);
        var membership = ActiveMembership(remainingVisits: 5);
        membership.ReservedVisits = 1;
        var session = new TrainingSession
        {
            Id = "sess-1",
            TrainerId = trainer.Id,
            MembershipId = membership.Id,
            UserId = membership.UserId,
            StartTime = DateTime.Now.AddHours(24),
            DurationMinutes = 60,
            Status = SessionStatus.Booked,
            VisitReserved = true,
            Price = ClubService.CalculatePrice(trainer, membership, 60)
        };

        _sessionsMock.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);
        _membershipsMock.Setup(r => r.GetByIdAsync(membership.Id)).ReturnsAsync(membership);
        _trainersMock.Setup(r => r.GetByIdAsync(trainer.Id)).ReturnsAsync(trainer);

        // Act
        SessionOutcomeDto outcome = await _service.CancelSessionAsync(session.Id, membership.UserId, isAdmin: false);

        // Assert
        Assert.Equal(SessionStatus.Cancelled, outcome.Status);
        Assert.True(outcome.VisitReturned);
        Assert.False(outcome.VisitWrittenOff);
        Assert.Equal(6, outcome.RemainingVisits);
        Assert.Equal(0m, outcome.TrainerPayout);

        _membershipsMock.Verify(r => r.UpdateAsync(It.Is<ClientMembership>(m => m.RemainingVisits == 6 && m.ReservedVisits == 0)), Times.Once);
        _sessionsMock.Verify(r => r.UpdateAsync(It.Is<TrainingSession>(s => s.Status == SessionStatus.Cancelled)), Times.Once);
    }

    [Fact]
    public async Task CancelSessionAsync_LessThan6HoursBeforeStart_ForfeitsAndPays60PercentToTrainer()
    {
        // Arrange
        var trainer = ActiveTrainer(rate: 500m);
        var membership = ActiveMembership(remainingVisits: 5);
        membership.ReservedVisits = 1;
        var session = new TrainingSession
        {
            Id = "sess-late",
            TrainerId = trainer.Id,
            MembershipId = membership.Id,
            UserId = membership.UserId,
            StartTime = DateTime.Now.AddHours(3),
            DurationMinutes = 60,
            Status = SessionStatus.Booked,
            VisitReserved = true,
            Price = ClubService.CalculatePrice(trainer, membership, 60)
        };

        _sessionsMock.Setup(r => r.GetByIdAsync(session.Id)).ReturnsAsync(session);
        _membershipsMock.Setup(r => r.GetByIdAsync(membership.Id)).ReturnsAsync(membership);
        _trainersMock.Setup(r => r.GetByIdAsync(trainer.Id)).ReturnsAsync(trainer);

        // Act
        SessionOutcomeDto outcome = await _service.CancelSessionAsync(session.Id, membership.UserId, isAdmin: false);

        // Assert
        Assert.Equal(SessionStatus.Forfeited, outcome.Status);
        Assert.False(outcome.VisitReturned);
        Assert.True(outcome.VisitWrittenOff);
        Assert.Equal(300m, outcome.TrainerPayout);
        Assert.Equal(300m, outcome.TrainerEarnings);

        _trainersMock.Verify(r => r.UpdateAsync(It.Is<Trainer>(t => t.Earnings == 300m)), Times.Once);
    }

    // ==================== LINQ-аналітика клубу ====================

    [Fact]
    public async Task GetClubAnalyticsAsync_WithPopulatedData_ComputesLinqAggregatesAccurately()
    {
        // Arrange
        var trainers = new List<Trainer>
        {
            new() { Id = "t1", FullName = "Максим Ткачук", HourlyRate = 600m, IsActive = true, Earnings = 1200m },
            new() { Id = "t2", FullName = "Денис Гордієнко", HourlyRate = 800m, IsActive = true, Earnings = 2400m },
            new() { Id = "t3", FullName = "Ольга Бойко", HourlyRate = 550m, IsActive = false, Earnings = 500m }
        };
        var memberships = new List<ClientMembership>
        {
            ActiveMembership("m1", remainingVisits: 7),
            ActiveMembership("m2", remainingVisits: 10),
            new() { Id = "m3", Status = MembershipStatus.Frozen, EndDate = DateTime.Today.AddDays(10), RemainingVisits = 4 }
        };
        var sessions = new List<TrainingSession>
        {
            new() { Id = "s1", Status = SessionStatus.Completed, Price = new SessionPrice { FinalPrice = 480m } },
            new() { Id = "s2", Status = SessionStatus.Forfeited, Price = new SessionPrice { FinalPrice = 400m } },
            new() { Id = "s3", Status = SessionStatus.Booked, Price = new SessionPrice { FinalPrice = 600m } }
        };

        _trainersMock.Setup(r => r.GetAllAsync()).ReturnsAsync(trainers);
        _membershipsMock.Setup(r => r.GetAllAsync()).ReturnsAsync(memberships);
        _sessionsMock.Setup(r => r.GetAllAsync()).ReturnsAsync(sessions);

        // Act
        ClubAnalyticsDto stats = await _service.GetClubAnalyticsAsync();

        // Assert
        Assert.Equal(3, stats.TotalTrainers);
        Assert.Equal(2, stats.ActiveTrainersCount);
        Assert.Equal(700m, stats.AverageTrainerHourlyRate);
        Assert.Equal("Денис Гордієнко", stats.TopEarnerTrainerName);
        Assert.Equal(2400m, stats.TopEarnerAmount);
        Assert.Equal(2, stats.ActiveMembershipsCount);
        Assert.Equal(17, stats.TotalRemainingVisits);
        Assert.Equal(440m, stats.AverageSessionFinalPrice);
        Assert.Equal(880m, stats.TotalClubRevenue);

        _trainersMock.Verify(r => r.GetAllAsync(), Times.Once);
        _membershipsMock.Verify(r => r.GetAllAsync(), Times.Once);
        _sessionsMock.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetClubAnalyticsAsync_EmptyRepositories_ReturnsZeroDefaultsWithoutThrowing()
    {
        // Arrange
        _trainersMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Trainer>());
        _membershipsMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ClientMembership>());
        _sessionsMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<TrainingSession>());

        // Act
        ClubAnalyticsDto stats = await _service.GetClubAnalyticsAsync();

        // Assert
        Assert.Equal(0, stats.TotalTrainers);
        Assert.Equal(0m, stats.AverageTrainerHourlyRate);
        Assert.Equal("Немає даних", stats.TopEarnerTrainerName);
        Assert.Equal(0m, stats.TotalClubRevenue);
    }

    [Fact]
    public async Task GetActiveTrainersByMinRateAsync_NegativeRate_ThrowsBadRequestException()
    {
        // Arrange & Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() => _service.GetActiveTrainersByMinRateAsync(-100m));
        _trainersMock.Verify(r => r.GetAllAsync(), Times.Never);
    }
}
