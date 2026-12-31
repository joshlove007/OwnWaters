using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;

namespace OwnWaters.Identity;

/// <summary>
/// What runs at startup, before anything looks for an account by name: first <see cref="CheckAsync"/> (and
/// <see cref="IdentityServices.CheckSeams"/>), then <see cref="FillIdentifiersAsync"/>, then
/// <see cref="ClearReservedEmailsAsync"/>, on a fresh context. The startup service that
/// <see cref="IdentityServices.AddOwnWatersIdentity"/> registers always runs the checks when the host starts, and stops it
/// if they fail. The fill and the clean-up need the app's migrations first: the service runs them with
/// <see cref="OwnWatersIdentityOptions.FillIdentifiersAtStart"/>, or the app calls them after its migrations.
/// </summary>
public static partial class IdentityStartup
{
    /// <summary>
    /// Fails when the app's context leaves out what the library needs and no schema check would notice: the mapping
    /// (<see cref="OwnWatersIdentityModel.ApplyOwnWatersIdentity"/>, compared index by index, with its collations, cascades
    /// and default groups, so an app that maps the entities some other way fails too), the UTC dates
    /// (<see cref="OwnWatersIdentityModel.ApplyOwnWatersConventions"/>), the access interceptor
    /// (<see cref="AccessGeneration.Interceptor"/>) or the identifier sync in its saves
    /// (<see cref="OwnWatersIdentityDb"/>). Writes nothing, so a database that can't be written to still starts. Call it on
    /// a fresh context with no changes.
    /// </summary>
    public static async Task CheckAsync(IIdentityDb db, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (db is not DbContext context)
        {
            throw new InvalidOperationException("The app's IIdentityDb must be its EF Core DbContext.");
        }

        var created = context.Model.FindEntityType(typeof(User))?.FindProperty(nameof(User.Created));
        if (created is null || context.Model.FindEntityType(typeof(UserIdentifier)) is null)
        {
            throw new InvalidOperationException("The app's OnModelCreating must call modelBuilder.ApplyOwnWatersIdentity().");
        }

        if ((created.GetValueConverter() ?? created.GetTypeMapping().Converter) is not OwnWatersIdentityModel.UtcConverter)
        {
            throw new InvalidOperationException(
                "The app's ConfigureConventions must call configurationBuilder.ApplyOwnWatersConventions(), or dates read back aren't UTC and expiry times compare wrongly.");
        }

        // The entities alone aren't enough: without the unique NOCASE names, two accounts could share a sign-in name.
        var difference = IdentityModelCheck.Difference(context.GetService<IDesignTimeModel>().Model);
        if (difference is not null)
        {
            throw new InvalidOperationException(
                $"The app's OnModelCreating must call modelBuilder.ApplyOwnWatersIdentity() and keep all of its mapping, but {difference}.");
        }

        // The interceptor itself, not only the store: without it, a sign-out or a lower level wouldn't reach the caches.
        var interceptors = context.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.Interceptors ?? [];
        if (!interceptors.Contains(AccessGeneration.Interceptor))
        {
            throw new InvalidOperationException(
                "The app's OnConfiguring must call optionsBuilder.AddInterceptors(AccessGeneration.Interceptor), or ended access would still be cached.");
        }

        // The interceptor marks a save on the hooks and reads the mark back later, so a new instance per read loses it.
        var hooks = db.AccessHooks;
        if (hooks is null || !ReferenceEquals(hooks, db.AccessHooks))
        {
            throw new InvalidOperationException(
                "The app's context must keep one AccessHooks for its lifetime (public AccessChangeHooks AccessHooks { get; } = new();), or ended access would still be cached.");
        }

        if (db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException("Check the context before changing anything in it.");
        }

        // Nothing to save, so neither touches the database; they only show whether both saves go through the helpers.
        context.SaveChanges();
        await db.SaveChangesAsync(cancellationToken);
        if (!OwnWatersIdentityDb.WasUsedSync(context) || !OwnWatersIdentityDb.WasUsedAsync(context))
        {
            throw new InvalidOperationException(
                "The app's SaveChanges and SaveChangesAsync must call OwnWatersIdentityDb.SaveChanges and SaveChangesAsync, or two accounts could get the same sign-in name.");
        }
    }

    /// <summary>
    /// Brings <see cref="UserIdentifier"/> in line with every account (<see cref="UserIdentifier.FillAsync"/>). When that
    /// can't be saved, the app still starts with the keys it has and tries again next time, with a warning. With no keys at
    /// all it stops instead, because it would miss that a new account's name is taken. Accounts that share a key are kept
    /// as they are, never merged: <see cref="AccountLookup.WrittenDifferentlyAsync"/> lists them for an Admin.
    /// From HomePort's <c>DatabaseSetup.MigrateHomePortDataAsync</c>.
    /// </summary>
    /// <param name="db">The app's context.</param>
    /// <param name="logger">Where the messages go.</param>
    /// <param name="appName">The app's name in the messages, for example "HomePort".</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>How many rows were added.</returns>
    public static async Task<int> FillIdentifiersAsync(IIdentityDb db, ILogger logger, string appName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(logger);
        try
        {
            var filled = await UserIdentifier.FillAsync(db, cancellationToken);
            if (filled > 0)
            {
                LogIdentifiersFilled(logger, filled);
            }

            return filled;
        }
        catch (Exception exception) when (exception is DbUpdateException or SqliteException)
        {
            // Not saved with whatever is saved next.
            db.ChangeTracker.Clear();
            // Without any keys, the app would miss that a new account's name is taken.
            if (!await db.UserIdentifiers.AnyAsync(cancellationToken))
            {
                LogNoIdentifiers(logger, exception, appName);
                throw;
            }

            LogIdentifiersNotFilled(logger, exception, appName);
            return 0;
        }
    }

    /// <summary>
    /// Clears <see cref="User.GuestEmail"/> from accounts that got it before it was reserved, so no account shares the
    /// identity forward auth reports for a guest with a stale cookie. Runs at every start after the migrations and
    /// changes nothing once the address is gone. Each account it changes gets a <c>user.update</c> audit entry, saved
    /// with the change. From HomePort's <c>DatabaseSetup.ClearReservedEmailsAsync</c>.
    /// </summary>
    /// <returns>How many accounts were changed.</returns>
    public static async Task<int> ClearReservedEmailsAsync(IIdentityDb db, IIdentityAudit audit, TimeProvider time, ILogger logger, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);

        // NOCASE, like the column: any case, and any spaces around it.
        var users = await db.Users
            .Where(u => u.Email != null && EF.Functions.Collate(u.Email.Trim(), "NOCASE") == User.GuestEmail)
            .ToListAsync(cancellationToken);
        if (users.Count == 0)
        {
            return 0;
        }

        var now = time.GetUtcNow().UtcDateTime;
        foreach (var user in users)
        {
            user.Email = null;
            audit.Add(db, new IdentityAuditEntry
            {
                Time = now,
                Action = "user.update",
                Detail = $"user {user.Id} ({user.Username}): email {User.GuestEmail} cleared at startup; it is reserved for forward auth's guest",
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        LogClearedReservedEmails(logger, users.Count);
        return users.Count;
    }

    [LoggerMessage(EventId = 102, Level = LogLevel.Warning, Message = "Cleared the reserved guest email from {Count} account(s); see the audit log")]
    private static partial void LogClearedReservedEmails(ILogger logger, int count);

    [LoggerMessage(EventId = 103, Level = LogLevel.Information, Message = "Indexed {Count} account identifier(s) for sign-in and collision checks")]
    private static partial void LogIdentifiersFilled(ILogger logger, int count);

    [LoggerMessage(EventId = 104, Level = LogLevel.Warning, Message = "Couldn't update the account identifiers for sign-in, so {App} starts with the ones it has and tries again at the next start. Check that the data folder can be written to and has space left")]
    private static partial void LogIdentifiersNotFilled(ILogger logger, Exception exception, string app);

    [LoggerMessage(EventId = 105, Level = LogLevel.Critical, Message = "{App} can't start: it couldn't save the account identifiers it needs for sign-in, and there are none yet. Check that the database file and the data folder can be written to and have space left, then start {App} again")]
    private static partial void LogNoIdentifiers(ILogger logger, Exception exception, string app);
}
