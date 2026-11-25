namespace M2K.Application.Features.Teams.DTOs;

public record TeamDto(
    Guid Id,
    string Name,
    string? Description,
    Guid? LeaderId,
    string? LeaderName,
    int MemberCount,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public record CollaboratorDto(
    Guid AccountId,
    string DisplayName,
    string Email,
    string Role,
    bool IsActive,
    List<string> Teams,
    DateTimeOffset JoinedAtUtc);
