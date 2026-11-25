namespace M2K.Application.Common.Interfaces;

/// <summary>
/// Provides information about the currently authenticated user.
/// Implemented in the API/Infrastructure layer from the HTTP context.
/// </summary>
public interface ICurrentUser
{
    string? UserId { get; }
    string? UserName { get; }
    bool IsAuthenticated { get; }
}
