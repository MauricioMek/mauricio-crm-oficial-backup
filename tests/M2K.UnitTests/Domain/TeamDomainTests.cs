using M2K.Domain.Entities;

namespace M2K.UnitTests.Domain;

public class TeamDomainTests
{
    [Fact]
    public void CreateTeam_WithValidInputs_Succeeds()
    {
        var leaderId = Guid.NewGuid();
        var team = new Team("Inbound Sales", "Handles incoming leads", leaderId);

        Assert.Equal("Inbound Sales", team.Name);
        Assert.Equal("Handles incoming leads", team.Description);
        Assert.Equal(leaderId, team.LeaderId);
        Assert.True(team.IsActive);
    }

    [Fact]
    public void UpdateTeam_UpdatesValuesCorrectly()
    {
        var team = new Team("Support", "Customer support");
        var newLeader = Guid.NewGuid();

        team.Update("Customer Success", "Expanded CS team", newLeader);

        Assert.Equal("Customer Success", team.Name);
        Assert.Equal("Expanded CS team", team.Description);
        Assert.Equal(newLeader, team.LeaderId);
    }

    [Fact]
    public void TeamMember_WithEmptyGuids_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() => new TeamMember(Guid.Empty, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => new TeamMember(Guid.NewGuid(), Guid.Empty));
    }
}
