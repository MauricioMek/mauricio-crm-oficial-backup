namespace M2K.Domain.Events;

public record OpportunityCreated(Guid OpportunityId);
public record OpportunityStageChanged(Guid OpportunityId, Guid OldStageId, Guid NewStageId);
public record OpportunityWon(Guid OpportunityId);
public record OpportunityLost(Guid OpportunityId, string Reason);
public record OpportunityReopened(Guid OpportunityId);
