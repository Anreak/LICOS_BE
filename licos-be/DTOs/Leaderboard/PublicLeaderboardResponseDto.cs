namespace licos_be.DTOs.Leaderboard
{
    public class PublicLeaderboardResponseDto
    {
        public string CompetitionName { get; set; }
        public int TotalParticipants { get; set; }
        public string ParticipationModeCode { get; set; } = "";
        public List<OfficialLeaderboardDto> Leaderboard { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public bool HasMore { get; set; }
    }
}
