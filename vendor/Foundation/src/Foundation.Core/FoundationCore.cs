using System.Security.Cryptography;

namespace Foundation.Core.Abstractions
{
    public interface IClock
    {
        DateTime UtcNow { get; }
    }
}

namespace Foundation.Core.Models
{
    public record OperationError(string Code, string Message)
    {
        public static OperationError NotFound(string message = "Resource was not found.") => new("not_found", message);
        public static OperationError Validation(string message = "Validation failed.") => new("validation_error", message);
        public static OperationError Conflict(string message = "A conflict occurred.") => new("conflict", message);
        public static OperationError Unauthorized(string message = "Unauthorized.") => new("unauthorized", message);
        public static OperationError Forbidden(string message = "Forbidden.") => new("forbidden", message);
        public static OperationError External(string message = "External service failure.") => new("external_error", message);
    }

    public class OperationResult
    {
        public bool IsSuccess { get; }
        public bool IsFailure => !IsSuccess;
        public OperationError? Error { get; }

        protected OperationResult(bool isSuccess, OperationError? error)
        {
            IsSuccess = isSuccess;
            Error = error;
        }

        public static OperationResult Success() => new(true, null);
        public static OperationResult Failure(OperationError error) => new(false, error);
        public static OperationResult<T> Success<T>(T value) => OperationResult<T>.Success(value);
        public static OperationResult<T> Failure<T>(OperationError error) => OperationResult<T>.Failure(error);
    }

    public class OperationResult<T> : OperationResult
    {
        public T? Value { get; }

        protected OperationResult(bool isSuccess, T? value, OperationError? error)
            : base(isSuccess, error)
        {
            Value = value;
        }

        public static OperationResult<T> Success(T value) => new(true, value, null);
        public static new OperationResult<T> Failure(OperationError error) => new(false, default, error);
    }
}

namespace Foundation.Core.Utilities
{
    using Foundation.Core.Abstractions;

    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    public static class Guard
    {
        public static string AgainstNullOrWhiteSpace(string? value, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"Parameter '{paramName}' cannot be null or whitespace.", paramName);
            }
            return value;
        }

        public static decimal AgainstNegative(decimal value, string paramName)
        {
            if (value < 0m)
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"Parameter '{paramName}' cannot be negative.");
            }
            return value;
        }

        public static int AgainstNegative(int value, string paramName)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"Parameter '{paramName}' cannot be negative.");
            }
            return value;
        }

        public static long AgainstNegative(long value, string paramName)
        {
            if (value < 0L)
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"Parameter '{paramName}' cannot be negative.");
            }
            return value;
        }
    }

    public static class SecureCodeGenerator
    {
        private const string DigitsChars = "0123456789";
        private const string AlphaNumericChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

        public static string GenerateDigits(int length)
        {
            if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
            return RandomNumberGenerator.GetString(DigitsChars, length);
        }

        public static string GenerateAlphaNumeric(int length)
        {
            if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
            return RandomNumberGenerator.GetString(AlphaNumericChars, length);
        }

        public static string ComputeSha256(string input)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(input ?? string.Empty);
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}

