using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OwnWaters.Identity;

/// <summary>
/// What the library needs from the app's own <see cref="DbContext"/>: the tables it maps
/// (<see cref="OwnWatersIdentityModel.ApplyOwnWatersIdentity"/>) and the context's own members. The app's context
/// implements it as it is; HomePort's <c>HomePortDb</c> already has every member. The library's code queries these sets
/// with EF Core LINQ, as HomePort's code does today. The context also adds <see cref="AccessGeneration.Interceptor"/>.
/// </summary>
public interface IIdentityDb
{
    DbSet<User> Users { get; }

    DbSet<Group> Groups { get; }

    DbSet<Session> Sessions { get; }

    DbSet<ExternalLogin> ExternalLogins { get; }

    DbSet<AccountToken> AccountTokens { get; }

    DbSet<Invite> Invites { get; }

    DbSet<KnownDevice> KnownDevices { get; }

    DbSet<UserIdentifier> UserIdentifiers { get; }

    /// <summary>
    /// The context's state for ending access at once: <c>public AccessChangeHooks AccessHooks { get; } = new();</c>. The
    /// app's own <c>AccessChanged()</c> and <c>OnCommit(...)</c> call through to it.
    /// </summary>
    AccessChangeHooks AccessHooks { get; }

    /// <inheritdoc cref="DbContext.Database"/>
    DatabaseFacade Database { get; }

    /// <inheritdoc cref="DbContext.ChangeTracker"/>
    ChangeTracker ChangeTracker { get; }

    /// <inheritdoc cref="DbContext.SaveChangesAsync(CancellationToken)"/>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
