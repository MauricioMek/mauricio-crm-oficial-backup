using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class TeamMember : TenantAuditableEntity
{
    public Guid TeamId { get; private set; }
    public Team? Team { get; private set; }
    public Guid AccountId { get; private set; }
    public Account? Account { get; private set; }

    #pragma warning disable CS8618
    private TeamMember() { }
    #pragma warning restore CS8618

    public TeamMember(Guid teamId, Guid accountId) : base(Guid.NewGuid())
    {
        if (teamId == Guid.Empty) throw new ArgumentException("TeamId cannot be empty.", nameof(teamId));
        if (accountId == Guid.Empty) throw new ArgumentException("AccountId cannot be empty.", nameof(accountId));

        TeamId = teamId;
        AccountId = accountId;
    }
}
