namespace LW4.FitnessClub.Services
{
    // Правила клубу з варіанта 9
    public static class ClubPolicy
    {
        public const int LoyaltyDiscountPercent = 20;     // Gold і Platinum — знижка на послуги тренера
        public const int FreeCancellationHours = 6;       // скасування раніше ніж за 6 год — без втрат
        public const int LateCompensationPercent = 60;    // компенсація тренеру при пізньому скасуванні/неявці
        public const int MinDurationMinutes = 30;
        public const int MaxDurationMinutes = 120;

        public static bool HasLoyaltyDiscount(Models.MembershipCategory category)
        {
            return category == Models.MembershipCategory.Gold || category == Models.MembershipCategory.Platinum;
        }

        // Platinum — вільний вхід до зали без обов'язкового списання візитів
        public static bool HasFreeEntry(Models.MembershipCategory category)
        {
            return category == Models.MembershipCategory.Platinum;
        }
    }
}
