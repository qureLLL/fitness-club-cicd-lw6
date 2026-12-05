namespace LW4.FitnessClub.DTOs.Sessions
{
    // Агрегована аналітика клубу (LINQ-розширення сервісу для ЛР5)
    public class ClubAnalyticsDto
    {
        public int TotalTrainers { get; set; }
        public int ActiveTrainersCount { get; set; }
        public decimal AverageTrainerHourlyRate { get; set; }
        public string TopEarnerTrainerName { get; set; }
        public decimal TopEarnerAmount { get; set; }

        public int TotalMemberships { get; set; }
        public int ActiveMembershipsCount { get; set; }
        public int TotalRemainingVisits { get; set; }

        public int TotalSessions { get; set; }
        public int CompletedSessionsCount { get; set; }
        public int ForfeitedSessionsCount { get; set; }
        public decimal AverageSessionFinalPrice { get; set; }
        public decimal TotalClubRevenue { get; set; }
    }
}
