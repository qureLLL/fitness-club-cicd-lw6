using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.DTOs.Memberships
{
    // Спільні поля Create/Update — правила валідації описуються один раз
    public interface IMembershipDto
    {
        string UserId { get; }
        string CardNumber { get; }
        string ClientName { get; }
        string ClientPhone { get; }
        MembershipCategory Category { get; }
        DateTime StartDate { get; }
        DateTime EndDate { get; }
        int TotalVisits { get; }
    }
}
