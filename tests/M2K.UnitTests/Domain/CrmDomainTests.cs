using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Domain.Events;
using M2K.Domain.Exceptions;
using Xunit;

namespace M2K.UnitTests.Domain;

public class CrmDomainTests
{
    [Fact]
    public void Lead_Creation_ValidatesInput_And_RaisesEvent()
    {
        var lead = new Lead("John Doe", "john@test.com", "123", "Acme");
        Assert.Equal("John Doe", lead.Name);
        Assert.Equal(LeadStatus.New, lead.Status);
        
        var events = lead.DrainDomainEvents();
        Assert.Single(events);
        Assert.IsType<LeadCreated>(events.First());
    }

    [Fact]
    public void Lead_Creation_EmptyName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Lead("", "email@test.com", "123", "Acme"));
        Assert.Throws<ArgumentException>(() => new Lead("   ", "email@test.com", "123", "Acme"));
    }

    [Fact]
    public void Lead_Creation_WithoutCompany_PreservesOptionalSource()
    {
        var lead = new Lead("Maria", null, "5511999999999", source: " whatsapp ");

        Assert.Null(lead.CompanyName);
        Assert.Equal("whatsapp", lead.Source);
    }

    [Fact]
    public void Lead_Qualify_ChangesStatus_And_RaisesEvent()
    {
        var lead = new Lead("John", null, null, null);
        lead.DrainDomainEvents(); // clear initial event
        
        lead.Qualify();
        Assert.Equal(LeadStatus.Qualified, lead.Status);
        
        var events = lead.DrainDomainEvents();
        Assert.Single(events);
        Assert.IsType<LeadQualified>(events.First());
    }

    [Fact]
    public void Lead_Qualify_AlreadyQualified_DoesNothing()
    {
        var lead = new Lead("John", null, null, null);
        lead.Qualify();
        lead.DrainDomainEvents();
        
        lead.Qualify();
        Assert.Equal(LeadStatus.Qualified, lead.Status);
        Assert.Empty(lead.DrainDomainEvents());
    }

    [Fact]
    public void Lead_Qualify_ConvertedOrLost_ThrowsException()
    {
        var lead = new Lead("John", null, null, null);
        lead.Convert();
        
        var ex = Assert.Throws<DomainException>(() => lead.Qualify());
        Assert.Contains("already converted", ex.Message);

        var lead2 = new Lead("Jane", null, null, null);
        lead2.MarkAsLost("Not interested");
        var ex2 = Assert.Throws<DomainException>(() => lead2.Qualify());
        Assert.Contains("lost lead", ex2.Message);
    }

    [Fact]
    public void Lead_Convert_RaisesLeadConvertedEvent()
    {
        var lead = new Lead("Alice", "alice@example.com", "999", "Wonderland LLC");
        lead.DrainDomainEvents();

        lead.Convert();
        Assert.Equal(LeadStatus.Converted, lead.Status);

        var events = lead.DrainDomainEvents();
        Assert.Single(events);
        var convertedEvent = Assert.IsType<LeadConverted>(events.First());
        Assert.Equal(lead.Id, convertedEvent.LeadId);
        Assert.Equal("Alice", convertedEvent.Name);

        // Attempting to convert again throws DomainException
        Assert.Throws<DomainException>(() => lead.Convert());
    }

    [Fact]
    public void Lead_MarkAsLost_AppendsReasonToNotes()
    {
        var lead = new Lead("Bob", null, null, null);
        lead.MarkAsLost("Competitor chosen");

        Assert.Equal(LeadStatus.Lost, lead.Status);
        Assert.Contains("Competitor chosen", lead.Notes);
    }

    [Fact]
    public void Lead_UpdateContactInfo_UpdatesFields()
    {
        var lead = new Lead("Old Name", "old@test.com", "111", "Old Corp");
        lead.UpdateContactInfo("new@test.com", "222", "New Corp");

        Assert.Equal("new@test.com", lead.Email);
        Assert.Equal("222", lead.Phone);
        Assert.Equal("New Corp", lead.CompanyName);
    }

    [Fact]
    public void Contact_Creation_And_Assignment_Works()
    {
        var orgId = Guid.NewGuid();
        var contact = new Contact("Carlos Silva", "carlos@empresa.com", "1188888888", orgId);

        Assert.Equal("Carlos Silva", contact.Name);
        Assert.Equal("carlos@empresa.com", contact.Email);
        Assert.Equal(orgId, contact.OrganizationId);

        var newOrgId = Guid.NewGuid();
        contact.AssignToOrganization(newOrgId);
        Assert.Equal(newOrgId, contact.OrganizationId);

        contact.UpdateInfo("carlos.silva@empresa.com", "1177777777");
        Assert.Equal("carlos.silva@empresa.com", contact.Email);
    }

    [Fact]
    public void Contact_Creation_EmptyName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Contact("", "carlos@empresa.com", null));
    }

    [Fact]
    public void Organization_Creation_And_Update_Works()
    {
        var org = new Organization("Global Logistics Inc", "Supply Chain", "https://globallogistics.com");

        Assert.Equal("Global Logistics Inc", org.Name);
        Assert.Equal("Supply Chain", org.Industry);
        Assert.Equal("https://globallogistics.com", org.Website);

        org.UpdateInfo("Global Logistics Corp", "Logistics & Freight", "https://glc.com");
        Assert.Equal("Global Logistics Corp", org.Name);
        Assert.Equal("Logistics & Freight", org.Industry);
    }

    [Fact]
    public void Activity_Creation_And_Links_Work()
    {
        var leadId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var activity = new Activity(
            ActivityType.Call,
            "Introductory Call",
            "Discussed initial requirements and scope.",
            now,
            leadId: leadId);

        Assert.Equal(ActivityType.Call, activity.Type);
        Assert.Equal("Introductory Call", activity.Title);
        Assert.Equal(leadId, activity.LeadId);
        Assert.Equal(now, activity.OccurredAt);
    }

    [Fact]
    public void Pipeline_AddStage_DuplicateOrder_ThrowsException()
    {
        var pipeline = new Pipeline("Sales");
        pipeline.AddStage("New", 1);
        
        Assert.Throws<DomainException>(() => pipeline.AddStage("Contacted", 1));
    }

    [Fact]
    public void Pipeline_ReorderStage_Works()
    {
        var pipeline = new Pipeline("Sales");
        pipeline.AddStage("New", 0);
        pipeline.AddStage("Contacted", 1);
        pipeline.AddStage("Proposal", 2);
        
        var stageId = pipeline.Stages.First(s => s.Name == "Proposal").Id;
        pipeline.ReorderStage(stageId, 0);
        
        Assert.Equal(0, pipeline.Stages.First(s => s.Id == stageId).OrderIndex);
        Assert.Equal([0, 1, 2], pipeline.Stages.Select(s => s.OrderIndex).OrderBy(x => x).ToArray());
    }

    [Fact]
    public void Pipeline_Deactivate_SetsActiveFalse()
    {
        var pipeline = new Pipeline("Old Sales");
        Assert.True(pipeline.IsActive);

        pipeline.Deactivate();
        Assert.False(pipeline.IsActive);
    }

    [Fact]
    public void Opportunity_MarkAsWon_Works_And_RaisesEvent()
    {
        var opp = new Opportunity("Big Deal", 1000m, Guid.NewGuid(), Guid.NewGuid());
        opp.DrainDomainEvents();
        
        opp.MarkAsWon();
        Assert.Equal(OpportunityStatus.Won, opp.Status);
        
        var events = opp.DrainDomainEvents();
        Assert.Single(events);
        Assert.IsType<OpportunityWon>(events.First());
    }

    [Fact]
    public void Opportunity_NegativeAmount_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Opportunity("Deal", -50m, Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public void Opportunity_ChangeStage_WonOpportunity_ReopensAndUpdatesStage()
    {
        var oldStageId = Guid.NewGuid();
        var newStageId = Guid.NewGuid();
        var opp = new Opportunity("Big Deal", 1000m, Guid.NewGuid(), oldStageId);
        opp.MarkAsWon();
        opp.DrainDomainEvents();

        opp.ChangeStage(newStageId);

        Assert.Equal(OpportunityStatus.Open, opp.Status);
        Assert.Equal(newStageId, opp.PipelineStageId);

        var events = opp.DrainDomainEvents().ToList();
        Assert.Equal(2, events.Count);
        Assert.IsType<OpportunityReopened>(events[0]);
        var stageEvent = Assert.IsType<OpportunityStageChanged>(events[1]);
        Assert.Equal(oldStageId, stageEvent.OldStageId);
        Assert.Equal(newStageId, stageEvent.NewStageId);
    }

    [Fact]
    public void Opportunity_ChangeStage_LostOpportunity_ReopensAndUpdatesStage()
    {
        var oldStageId = Guid.NewGuid();
        var newStageId = Guid.NewGuid();
        var opp = new Opportunity("Big Deal", 1000m, Guid.NewGuid(), oldStageId);
        opp.MarkAsLost("Price too high");
        opp.DrainDomainEvents();

        opp.ChangeStage(newStageId);

        Assert.Equal(OpportunityStatus.Open, opp.Status);
        Assert.Equal(newStageId, opp.PipelineStageId);

        var events = opp.DrainDomainEvents().ToList();
        Assert.Equal(2, events.Count);
        Assert.IsType<OpportunityReopened>(events[0]);
        Assert.IsType<OpportunityStageChanged>(events[1]);
    }

    [Fact]
    public void Opportunity_Reopen_ClosedOpportunity_RaisesEvent()
    {
        var opp = new Opportunity("Big Deal", 1000m, Guid.NewGuid(), Guid.NewGuid());
        opp.MarkAsWon();
        opp.DrainDomainEvents();

        opp.Reopen();

        Assert.Equal(OpportunityStatus.Open, opp.Status);
        Assert.IsType<OpportunityReopened>(Assert.Single(opp.DrainDomainEvents()));
    }

    [Fact]
    public void Opportunity_Reopen_WhenAlreadyOpen_DoesNotDuplicateEvents()
    {
        var opp = new Opportunity("Big Deal", 1000m, Guid.NewGuid(), Guid.NewGuid());
        opp.DrainDomainEvents();

        opp.Reopen();

        Assert.Equal(OpportunityStatus.Open, opp.Status);
        Assert.Empty(opp.DrainDomainEvents());
    }

    [Fact]
    public void Opportunity_MarkAsLost_RequiresReason()
    {
        var opp = new Opportunity("Big Deal", 1000m, Guid.NewGuid(), Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => opp.MarkAsLost(""));
    }

    [Fact]
    public void Opportunity_Supports_DifferentCurrencies_Via_FoundationMoney()
    {
        var oppBrl = new Opportunity("Contrato Brasil", new Foundation.Domain.Primitives.Money(5000m, "BRL"), Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(5000m, oppBrl.Amount);
        Assert.Equal("BRL", oppBrl.Currency);

        var oppPyg = new Opportunity("Contrato Paraguay", 25000000m, Guid.NewGuid(), Guid.NewGuid(), currency: "PYG");
        Assert.Equal(25000000m, oppPyg.Amount);
        Assert.Equal("PYG", oppPyg.Currency);

        // Invalid currency (must be ISO alpha-3)
        Assert.Throws<ArgumentException>(() => new Opportunity("Invalid", 100m, Guid.NewGuid(), Guid.NewGuid(), currency: "INVALID"));

        // Update value with another currency
        oppBrl.UpdateValue(new Foundation.Domain.Primitives.Money(1200m, "USD"));
        Assert.Equal(1200m, oppBrl.Amount);
        Assert.Equal("USD", oppBrl.Currency);
    }
}
