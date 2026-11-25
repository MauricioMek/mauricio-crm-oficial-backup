using Foundation.Core.Abstractions;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace M2K.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Automatically stamps audit fields (created/updated by/when) on every
/// <see cref="IAuditableEntity"/> being saved using Foundation's IClock. Centralizes auditing so
/// individual commands/handlers never have to remember to set it.
/// </summary>
public sealed class AuditableEntityInterceptor(
    ICurrentUser currentUser,
    IClock clock) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAudit(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyAudit(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    private void ApplyAudit(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = clock.UtcNow;
        var user = currentUser.UserId;

        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.CreatedBy = user;
            }
            else if (entry.State is EntityState.Modified || entry.HasChangedOwnedEntities())
            {
                entry.Entity.UpdatedAtUtc = now;
                entry.Entity.UpdatedBy = user;
            }
        }
    }
}

internal static class ChangeTrackerExtensions
{
    /// <summary>
    /// Treats an entity as modified when one of its owned entities changed,
    /// so audit stamps stay correct for value-object style properties.
    /// </summary>
    public static bool HasChangedOwnedEntities(this Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry) =>
        entry.References.Any(r =>
            r.TargetEntry is { } target &&
            target.Metadata.IsOwned() &&
            target.State is EntityState.Added or EntityState.Modified);
}
