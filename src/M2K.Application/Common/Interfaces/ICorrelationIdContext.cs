namespace M2K.Application.Common.Interfaces;

/// <summary>
/// Provides access to the current request correlation ID.
/// </summary>
public interface ICorrelationIdContext
{
    string CorrelationId { get; }
}
