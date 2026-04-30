using licos_be.Interfaces.Repositories;
using licos_be.Constants;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace licos_be.Repositories;

public class TeamRepository : ITeamRepository
{
    private readonly LicosDbContext _context;

    public TeamRepository(LicosDbContext context)
    {
        _context = context;
    }

    public async Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return await _context.Database.BeginTransactionAsync();
    }

    public async Task<Team?> GetTeamByIdAsync(Guid teamId)
    {
        return await _context.Teams
            .FirstOrDefaultAsync(t => t.TeamId == teamId && t.Status != TeamStatusCode.Deleted);
    }

    public async Task<Team?> GetTeamWithMembersAndCompetitionAsync(Guid teamId)
    {
        return await _context.Teams
            .Include(t => t.Competition)
            .Include(t => t.TeamMembers)
            .ThenInclude(tm => tm.User)
            .Include(t => t.TeamInvites)
            .ThenInclude(ti => ti.Receiver)
            .FirstOrDefaultAsync(t => t.TeamId == teamId && t.Status != TeamStatusCode.Deleted);
    }

    public async Task<IEnumerable<Team>> GetActiveTeamsByCompetitionIdAsync(Guid competitionId)
    {
        return await _context.Teams
            .Where(t => t.CompetitionId == competitionId && t.Status != TeamStatusCode.Deleted)
            .Include(t => t.TeamMembers)
            .ToListAsync();
    }

    public async Task AddTeamAsync(Team team)
    {
        await _context.Teams.AddAsync(team);
    }

    public async Task UpdateTeamAsync(Team team)
    {
        _context.Teams.Update(team);
        await Task.CompletedTask;
    }

    public async Task RemoveTeamAsync(Team team)
    {
        _context.Teams.Remove(team);
        await Task.CompletedTask;
    }

    public async Task<TeamMember?> GetTeamMemberAsync(Guid teamId, Guid userId)
    {
        return await _context.TeamMembers
            .FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.UserId == userId);
    }

    public async Task<IEnumerable<TeamMember>> GetTeamMembersByCompetitionAsync(Guid userId, Guid competitionId)
    {
        return await _context.TeamMembers
            .Include(tm => tm.Team)
            .Where(tm => tm.UserId == userId && tm.Team.CompetitionId == competitionId && tm.Team.Status != TeamStatusCode.Deleted)
            .ToListAsync();
    }

    public async Task AddTeamMemberAsync(TeamMember member)
    {
        await _context.TeamMembers.AddAsync(member);
    }

    public async Task UpdateTeamMemberAsync(TeamMember member)
    {
        _context.TeamMembers.Update(member);
        await Task.CompletedTask;
    }

    public async Task RemoveTeamMemberAsync(TeamMember member)
    {
        _context.TeamMembers.Remove(member);
        await Task.CompletedTask;
    }

    public async Task<int> GetActiveTeamCountByCompetitionIdAsync(Guid competitionId)
    {
        return await _context.Teams
            .CountAsync(t => t.CompetitionId == competitionId && t.Status == TeamStatusCode.Participating);
    }

    public async Task<Competition?> GetCompetitionByIdAsync(Guid competitionId)
    {
        return await _context.Competitions.FindAsync(competitionId);
    }

    public async Task<TeamInvite?> GetTeamInviteAsync(Guid teamId, Guid userId)
    {
        return await _context.TeamInvites
            .OrderByDescending(ti => ti.InvitedAt)
            .FirstOrDefaultAsync(ti => ti.TeamId == teamId && ti.ReceiverId == userId);
    }

    public async Task<IEnumerable<TeamInvite>> GetTeamInvitesByCompetitionAsync(Guid userId, Guid competitionId)
    {
        return await _context.TeamInvites
            .Include(ti => ti.Team)
            .Where(ti => ti.ReceiverId == userId && ti.Team.CompetitionId == competitionId && ti.Team.Status != TeamStatusCode.Deleted)
            .ToListAsync();
    }

    public async Task AddTeamInviteAsync(TeamInvite invite)
    {
        await _context.TeamInvites.AddAsync(invite);
    }

    public async Task UpdateTeamInviteAsync(TeamInvite invite)
    {
        _context.TeamInvites.Update(invite);
        await Task.CompletedTask;
    }

    public async Task<IEnumerable<TeamInvite>> GetPendingInvitesForUserAsync(Guid userId)
    {
        return await _context.TeamInvites
            .Include(ti => ti.Team)
            .ThenInclude(t => t.Competition)
            .Where(ti => ti.ReceiverId == userId && ti.State == 0)
            .ToListAsync();
    }

    public async Task<bool> IsTeamNameUniqueAsync(Guid competitionId, string teamName)
    {
        return !await _context.Teams.AnyAsync(t => 
            t.CompetitionId == competitionId && 
            t.TeamName == teamName);
    }

    public async Task<IEnumerable<TeamMember>> GetTeamMembersInCompetitionAsync(Guid competitionId)
    {
        return await _context.TeamMembers
            .Include(tm => tm.Team)
            .Where(tm => tm.Team.CompetitionId == competitionId)
            .ToListAsync();
    }

    public async Task<IEnumerable<TeamMember>> GetTeamMembersByTeamIdAsync(Guid teamId)
    {
        return await _context.TeamMembers
            .Include(tm => tm.User)
            .Where(tm => tm.TeamId == teamId)
            .ToListAsync();
    }

    public void MarkTeamRowVersionAsModified(Team team)
    {
        team.UpdatedAt = DateTime.UtcNow;
        _context.Entry(team).Property("RowVersion").IsModified = true;
    }

    public void MarkCompetitionRowVersionAsModified(Competition competition)
    {
        competition.UpdatedAt = DateTime.UtcNow;
        _context.Entry(competition).Property("RowVersion").IsModified = true;
    }

    public void ClearTracking()
    {
        _context.ChangeTracker.Clear();
    }

    public async Task<Team?> GetOldestWaitlistedTeamAsync(Guid competitionId)
    {
        return await _context.Teams
            .Include(t => t.TeamMembers)
            .Where(t => t.CompetitionId == competitionId && t.Status == TeamStatusCode.Waitlisted)
            .OrderBy(t => t.QualifiedAt)
            .FirstOrDefaultAsync();
    }


    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}

