namespace licos_be.DTOs.Leaderboard
{
    public class PublicLeaderboardResponseDto
    {
        public string CompetitionName { get; set; }
        public int TotalParticipants { get; set; }
        public List<OfficialLeaderboardDto> Leaderboard { get; set; }
    }
}
