using Foundation.Core.Models;

namespace M2K.Application.Common.Interfaces;

public sealed record AdminPasswordOtpRequestResult(string Message, DateTimeOffset ExpiresAtUtc);
public sealed record ChangeAdminPasswordRequest(string Code, string NewPassword);
public sealed record ChangeAdminPasswordResult(string Message);

public interface IAdminPasswordSecurityService
{
    Task<OperationResult<AdminPasswordOtpRequestResult>> RequestOtpAsync(CancellationToken cancellationToken);
    Task<OperationResult<ChangeAdminPasswordResult>> ChangePasswordAsync(
        ChangeAdminPasswordRequest request, CancellationToken cancellationToken);
}

public interface IAdminPasswordOtpSender
{
    Task SendAsync(string email, string code, CancellationToken cancellationToken);
}
