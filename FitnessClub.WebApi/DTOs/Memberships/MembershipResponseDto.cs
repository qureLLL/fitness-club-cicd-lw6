using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.DTOs.Memberships
{
    public class MembershipResponseDto
    {
        public string Id { get; set; }
        public string UserId { get; set; }
        public string CardNumber { get; set; }
        public string ClientName { get; set; }
        public string ClientPhone { get; set; }
        public MembershipCategory Category { get; set; }
        public MembershipStatus Status { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalVisits { get; set; }
        public int RemainingVisits { get; set; }
        public int ReservedVisits { get; set; }
        public bool IsExpired { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
