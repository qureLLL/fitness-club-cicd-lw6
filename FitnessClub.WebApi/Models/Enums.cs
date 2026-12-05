namespace LW4.FitnessClub.Models
{
    public enum TrainerSpecialization
    {
        Fitness,
        Yoga,
        Boxing,
        CrossFit,
        Pilates,
        Swimming
    }

    // Категорія клубної картки (програма лояльності)
    public enum MembershipCategory
    {
        Standard,
        Silver,
        Gold,
        Platinum
    }

    public enum MembershipStatus
    {
        Active,
        Frozen,
        Closed
    }

    public enum SessionStatus
    {
        Booked,      // заброньовано, слот тренера зайнятий
        Completed,   // тренування проведено
        Cancelled,   // своєчасне скасування (більш ніж за 6 год)
        Forfeited    // пізнє скасування або неявка — заняття згоріло
    }

    public enum UserRole
    {
        User,
        Admin
    }
}
