using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Competition
{
    public Guid CompetitionId { get; set; }

    public Guid? OrganizerId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? Status { get; set; }

    public bool? IsTeamOnly { get; set; }

    public int? MinTeamSize { get; set; }

    public int? MaxTeamSize { get; set; }

    public int? MaxTeams { get; set; }

    public DateTime? RegistrationDeadline { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<AiContent> AiContents { get; set; } = new List<AiContent>();

    public virtual ICollection<CertificateTemplate> CertificateTemplates { get; set; } = new List<CertificateTemplate>();

    public virtual ICollection<CompetitionMedium> CompetitionMedia { get; set; } = new List<CompetitionMedium>();

    public virtual ICollection<CompetitionRound> CompetitionRounds { get; set; } = new List<CompetitionRound>();

    public virtual ICollection<CompetitionStaff> CompetitionStaffs { get; set; } = new List<CompetitionStaff>();

    public virtual ICollection<DisputeThread> DisputeThreads { get; set; } = new List<DisputeThread>();

    public virtual User? Organizer { get; set; }

    public virtual ICollection<Prize> Prizes { get; set; } = new List<Prize>();

    public virtual ICollection<Team> Teams { get; set; } = new List<Team>();
}
