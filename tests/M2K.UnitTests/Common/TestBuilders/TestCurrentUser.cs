using M2K.Application.Common.Interfaces;

namespace M2K.UnitTests.Common.TestBuilders;

public class TestCurrentUser : ICurrentUser
{
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public bool IsAuthenticated => !string.IsNullOrEmpty(UserId);

    public TestCurrentUser(string? userId = null, string? userName = null)
    {
        UserId = userId;
        UserName = userName;
    }

    public static TestCurrentUser Authenticated(string userId, string userName = "Test User") =>
        new(userId, userName);

    public static TestCurrentUser Anonymous() => new(null, null);
}
