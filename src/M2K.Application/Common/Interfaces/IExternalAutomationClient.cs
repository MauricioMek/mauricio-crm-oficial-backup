namespace M2K.Application.Common.Interfaces;

/// <summary>
/// Contract for triggering external automation/orchestration (e.g. n8n).
/// The application remains the source of truth: business rules, validation,
/// authorization and persistence stay in the backend. This is only an
/// outbound extension point to notify/orchestrate external workflows.
/// The concrete client lives in Infrastructure and is intentionally decoupled.
/// </summary>
public interface IExternalAutomationClient
{
    /// <summary>
    /// Publishes an event to the external automation layer.
    /// </summary>
    /// <param name="eventName">Logical name of the event (e.g. "lead.created").</param>
    /// <param name="payload">Serializable payload describing the event.</param>
    Task PublishEventAsync(string eventName, object payload, CancellationToken cancellationToken = default);
}
