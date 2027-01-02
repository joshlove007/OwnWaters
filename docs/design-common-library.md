# Shared library design (C27)

Status: **Draft**, for review by the HomePort and Rigging chats and sign-off by the Suite chat. Nothing is built yet.

## Why

HomePort and Rigging must give people the same ways to sign in, and treat users, groups and profile pictures the same
way, also when each app runs without the other. HomePort's sign-in and user code is by far the more developed, so it
moves here, as it is, into a shared library. HomePort switches to it first with no change in behaviour. Rigging adopts
it after that.

Decided already, and not reopened here:

- The code lives in this repo, in `src/` and `tests/`, next to `docs/` and `todo/`. Apache-2.0, as both apps.
- The apps pull it in as a git submodule pinned to a commit or tag, and build its projects as ProjectReferences.
  Later it moves to nuget.org packages. Tags look like `lib-v0.1.0`.
- net11.0, C#, Blazor and MudBlazor, the same SDK pin (`11.0.100`, roll forward on feature bands) and the same build
  rules as both apps (nullable, analyzers, warnings as errors).
- Every word a person sees follows the [glossary](glossary.md). Colours, corners and type follow the design tokens
  (C15, HomePort's `docs/branding/tokens.md`).

## 1. What moves and what stays

Moves are copies of HomePort's code with its tests. The only edits are namespaces, `internal` to `public` where an app
needs it, and replacing direct uses of HomePort's `HomePortDb`, `HomePortOptions` and settings with the seams in
section 3. About 49 files of HomePort's sign-in and user code touch `HomePortDb` today, and about 10 read
`HomePortOptions`. Only three import gate, tab or plugin code, and those calls become hooks.

Outside the sign-in folders, well over 100 HomePort files (widgets, plugins, tabs, the gate, the Organizr API) use
users, groups and sessions directly. They keep working through a `global using` of the library's namespaces. That
means the entities, `GroupLevels` and the session and user services they call are public API of the library too, not
only what the sign-in pages need. Section 3 says how that surface is kept in check.

### Moves into the library

| Area | From HomePort |
| --- | --- |
| Accounts and groups | `User`, `Group`, `GroupLevels`, `Session`, `ExternalLogin`, `UserIdentifier`, `DirectoryIdentity`, `AccountToken`, `Invite`, `KnownDevice`, with their EF Core mapping. `UserRules`, `GroupRules`, `UserForm`, `UserIdentity` and the identity sync, `OwnerConfirmation`, `PasswordChange` |
| Local sign-in | `PasswordSignIn`, `LocalPasswords` (new hashes in ASP.NET Core Identity's format, imported bcrypt hashes still verify and are replaced at the next sign-in), password rules, `SignInThrottle` and lockout, `ReturnUrls`, `SignInMethods` (nobody removes their own last way in) |
| Two-factor | `Totp`, `TwoFactorPending`, `TwoFactorReset`, `FreshCode`, recovery codes |
| Sessions | `Sessions`, `SessionCookie`, `SessionRevalidation`, `SessionTouches`, `ScreenLock`, remember-me, the session list and "sign out everywhere" |
| Ending access at once | `AccessGeneration` from `HomePort.Data`: the EF interceptor on `User` and `Session`, the `AccessChanged` call for `ExecuteUpdate` and `ExecuteDelete`, and the stamp in the settings table that the command line bumps. See "Ending access" in section 3 |
| Local account | The Local account from the SHIP work: `Users.IsLocalAccount`, its own sign-in at `/signin/local`, its alerts and its command line. Off unless the app offers it |
| Revoked identities | Rigging's `RevokedIdentities`: someone who was unlinked can't link again just by signing in. Off by default; HomePort decides separately whether to turn it on |
| From Rigging, as options off for HomePort | The authorization deadline for external accounts, first-enrollment approval with its pending state and enrollment code, and the "chose own display name" flag (section 5, decisions 2, 3 and 6) |
| Sign-in and account texts | The sign-in, two-factor, recovery, account and admin texts from HomePort's `UiText`, in English and French. See "Texts and languages" in section 3 |
| Confirm it's you | `StepUp`, `StepUpAdmin`, including the new-tab flow planned in HomePort #299 (still open) |
| Recovery | `PasswordRecovery`, `PasswordExpiry`, `AccountTokens`, password reset and confirm-registration flows |
| Single sign-on | Everything in `Auth/Oidc`: SHIP sign-in (C10, C11), Microsoft Entra with certificate credentials, other providers by preset, key pins, back-channel logout, `prompt=none` renewal, group mapping, assurance (`acr`, `amr`), "Link my account" (link, see and unlink on the Account page, PR about to open) |
| Directory | LDAP sign-in and the group reader, `DirectoryGroups` sync, `DirectoryPhoto`, `DirectoryPasswordCopy`, and the SHIP directory feed client (C24) with the "users and groups from SHIP" rules, as HomePort finishes them |
| Profile pictures | Everything in `Users/Avatars`: upload checks (`ImageCheck`), storage, refresh from the directory or a provider, the refresh schedule |
| Shared UI | The MudBlazor theme built from the tokens, status chips with the four status words, the System / Light / Dark choice and the browser colour, the sign-in layout and its background, the sign-in, two-factor, recovery and reset pages, the Account pages (picture, security, sessions, sign-ins), and the admin pages for users, groups, sessions, sign-in settings, single sign-on providers, directory groups, profile pictures and Confirm it's you. Small controls: password dialog, confirm dialog, drop zone, empty state |

### Stays in HomePort

The gate and forward auth (C16), the Dock host (C1), tabs, categories, homepage and widgets, the Organizr-compatible
API under `Compat/` (including `POST /api/v2/login` and the Organizr cookie options), Jellyfin and Plex sign-in
hand-offs (C17), API tokens and their scopes (C2), plans (C3), security alerts, mail templates, backups, the audit page,
the Organizr import (#289, #295) and the admin API. These call the library. They don't move.

### Stays in Rigging

Plans, agents, hosts and pairing, the recipe library, adapters, its API and MCP (C18), its own API tokens and its audit
page. Rigging's current sign-in code (`Auth/`, `Components/Account`, `Components/SignInAdmin`) is replaced by the
library over the migration in section 5.

### Not now

API tokens look alike in both apps but their scopes are each app's own. They stay per app for now and can move later.

## 2. Projects and packages

Each project is a future nuget.org package with the same id. None of them references either app.

| Project | What's in it | Depends on |
| --- | --- | --- |
| `OwnWaters.Identity` | Entities and their EF Core mapping, ending access at once, local sign-in and the Local account, two-factor, sessions and cookies, remember-me, lockout, Confirm it's you, recovery, groups and levels, profile pictures, texts, and the seam interfaces | EF Core with SQLite, BCrypt.Net-Next, Microsoft.AspNetCore.Identity's hasher |
| `OwnWaters.Identity.Oidc` | Single sign-on: SHIP, Entra, other providers, account linking, back-channel logout, revoked identities, and the C24 directory feed client with its four tables, mapped separately by `ApplyOwnWatersShipDirectory()` | `OwnWaters.Identity`, Microsoft.IdentityModel.JsonWebTokens |
| `OwnWaters.Identity.Ldap` | LDAP sign-in, group reader, directory photos, its certificate trust | `OwnWaters.Identity`, System.DirectoryServices.Protocols |
| `OwnWaters.UI` | Razor class library: theme from the tokens, CSS variables, status chip, theme choice, sign-in layout, small controls | MudBlazor |
| `OwnWaters.Identity.UI` | Razor class library: the sign-in, Account and admin pages listed above | `OwnWaters.Identity`, `.Oidc`, `.Ldap`, `OwnWaters.UI` |
| `OwnWaters.Testing` | Not packed. Fake identity provider, fake SHIP feed, SQLite test database helpers | the projects above |

LDAP is its own project because it brings a native library. An app that doesn't offer LDAP can leave it out later as
a package, but both apps offer it today, so both reference it.

Repo layout:

```
Directory.Build.props        same rules as the apps, plus Product, package ids, RestorePackagesWithLockFile
Directory.Packages.props     central versions, matching both apps
global.json                  same SDK pin as the apps
OwnWaters.slnx
src/OwnWaters.*/             the projects above, each with a committed packages.lock.json
tests/OwnWaters.*.Tests/     xUnit v3 on Microsoft.Testing.Platform, as HomePort
.github/workflows/library.yml
```

Package versions: the library pins the same versions both apps use today (MudBlazor 9.16.0, EF Core and ASP.NET
11.0.1, BCrypt.Net-Next 4.2.1, xunit.v3 4.0.4). JsonWebTokens 8.25.0 is HomePort's pin; Rigging gets it through the
OpenID Connect package, so it must resolve to at least that version there. An app may move a package ahead of the library,
which NuGet accepts, but never behind it, which fails the build. Dependabot runs in all three repos.

**SQLite is the supported database.** Both apps use it, and the code relies on it: `NOCASE` columns for unique names
and addresses, and `Serializable` transactions meaning `BEGIN IMMEDIATE` for the "nobody else has this name", last
Admin and sign-in link checks. The library's tests run on a real SQLite file, not an in-memory provider, so those
rules are tested as they run in the apps.

**Globalization: ICU on.** HomePort has run with ICU (`InvariantGlobalization` off) since its #339, because names
with accents didn't compare correctly without it. The library and its tests run the same way. Rigging still runs
invariant today. The rule for library code: compare or sort names with an explicit culture or `StringComparison`, and
normalize text (Form C) before comparing it. With invariant mode, culture-aware comparisons fall
back to ordinal and accented names stop matching, so an app that uses the library's name handling should turn ICU on.
SQLite's `NOCASE` only folds ASCII in either mode, so a `NOCASE` unique column treats `É` and `é` as different; the
library's own checks have to cover that where names can hold accents.
The CI runners (`ubuntu-latest`) ship ICU (`libicu`), so the tests run with real culture data there.

Packing later is a small change: add `IsPackable`, package metadata and a pack step to the workflow, and the apps
swap their ProjectReferences for PackageReferences with the same ids.

### CI in this repo

A new `library.yml` builds and tests `OwnWaters.slnx` on pull requests and on pushes to `main`. Docs-only changes must
not run the .NET build. A path filter on the trigger alone would leave a required check waiting forever on a docs-only
PR, so, as HomePort's CI does, the workflow always starts, a first job looks at the changed paths (`src/`, `tests/`,
`Directory.*.props`, `global.json`, `*.slnx`, the workflow itself), and the build job is skipped when none changed. A
skipped job counts as passed. The existing `owner-approval.yml` and CODEOWNERS are untouched, and `.github/` keeps
needing the owner's review. The workflow also runs a private-names check on `src/` and `tests/`, copied from HomePort's.

## 3. Seams each app provides

The library never reaches into an app. Each app gives it these:

### Storage

The library owns the entity classes and their mapping, and keeps **HomePort's table and column names exactly**
(`Users`, `Groups`, `Sessions`, `ExternalLogins`, `UserIdentifiers` and so on). It provides:

- `modelBuilder.ApplyOwnWatersIdentity()`, called from the app's own `OnModelCreating`.
- `IIdentityDb`, an interface with the `DbSet`s it needs plus `SaveChangesAsync`, transactions, and the two hooks
  ending access needs (`AccessChangePending` and `OnCommit`, below). The app's own `DbContext` implements it.
- Two helpers for what `HomePortDb` does beyond holding tables, which the app calls from its own overrides:
  - `OwnWatersIdentityDb.SaveChangesAsync(...)`, called from the app's `SaveChanges` and `SaveChangesAsync`, keeps
    `UserIdentifiers` in step with the accounts inside one write-locked transaction, so two accounts can never get the
    same sign-in name. Rigging would otherwise lose that rule without any error;
  - `configurationBuilder.ApplyOwnWatersConventions()`, called from `ConfigureConventions`, marks every date as UTC
    when it's read, so expiry times compare correctly. No schema check would see it missing.

  A startup check, `IdentityStartup.CheckAsync`, fails if either is missing, and writes nothing, so a database that
  can't be written to still starts. It compares the app's model with what `ApplyOwnWatersIdentity()` declares (the
  tables, columns, collations, defaults, unique indexes, cascades and default groups), so a context that only finds
  the entities through its DbSets, or that undoes part of the mapping, fails; the app may add to the mapping but not
  take anything away. It also reads the UTC converter, checks that the context keeps one `AccessHooks`, then
  does an empty `SaveChanges()` and an empty `SaveChangesAsync()` and requires both to have gone through the helpers,
  so an app that wires up only one of them fails too. `AddOwnWatersIdentity` registers a hosted service that runs it,
  with `IdentityServices.CheckSeams`, when the host starts, and stops the host if either fails, so no app can forget
  it. `IdentityStartup.FillIdentifiersAsync` needs the app's migrations first: the same service runs it when the app
  sets `FillIdentifiersAtStart` (it migrates before the host starts), or the app keeps calling it after its
  migrations, as HomePort's `DatabaseSetup` does.

The library's code keeps using EF Core LINQ as it does now, so the 49 files change a type name, not their logic. A
repository layer would mean rewriting them, which this design avoids.

**Each app owns its tables and its migrations.** The library ships no migrations, because EF Core migrations belong to
one `DbContext` and each app's database also holds its own tables. When a library release changes the model, its
release notes list the change and the app adds a migration in the same pin-bump PR. A test in each app fails if the
model and the app's last migration disagree (`has-pending-model-changes`).

Only tables HomePort has today are in `ApplyOwnWatersIdentity()`. Everything else has its own mapping call, so it
never reaches HomePort's database unless HomePort asks for it:

- `ApplyOwnWatersShipDirectory()`: the four SHIP feed tables. HomePort calls it (they're HomePort's own new tables),
  Rigging doesn't for now.
- `ApplyOwnWatersRevokedIdentities()`: revoked identities, both kinds (deprovisioned, and provider sign-out). Rigging
  calls it. HomePort doesn't, until it decides to use the rule, and then in a release of its own with a migration.
- `ApplyOwnWatersAccountExtras()`: one table, `UserExtras`, keyed by user id, for the per-account options that came
  from Rigging: the authorization deadline (`AuthorizedUntil`, `DeauthorizedAt`, `GraceUsedAt`), first-enrollment
  approval (pending state, enrollment code hash and expiry) and the "chose own display name" flag. Rigging calls it.
  HomePort doesn't, so none of these become columns on HomePort's `Users`.

Turning on an option whose mapping isn't applied fails at startup. The schema proof in section 5 covers this: an extra
mapping call that slipped into HomePort would change its create script.

HomePort's users table has exactly one column only HomePort uses: `DonorId`. It stays a typed property on the shared
entity, documented as unused by other apps. No shadow properties. So the two HomePort files that read it
(`DonorTags.cs` and `OrganizrImport.People.cs`) don't change, and keep compiler checks. Other HomePort tables that point at `Users` keep their foreign keys.

Because the entities and their services are public (section 1), the library keeps that surface deliberate: public
types are listed in a checked-in API file per project, and a CI check fails when the list changes without the file
being updated. Everything else stays `internal`.

### Ending access at once

This seam is **required**: `AddOwnWatersIdentity` fails at startup if the app doesn't provide it. Without it, a
sign-out, a disabled person or a lower level wouldn't reach the gate's cache, people would keep using gated apps, and
every test of the library alone would still pass.

- **The counter stays in memory.** The library owns the access generation as HomePort has it today: a counter in the
  process, which every access change raises and which forward auth reads on each request. It's never written to the
  database on each change, because that would write often, and inside transactions that are still open.
- **Only the command-line stamp is stored.** The command line runs in another process, so it bumps a stamp in the
  settings table, and the web app picks that up. That stamp is the only thing behind `IAccessGenerationStore`.
  HomePort's adapter keeps today's settings key.
- **Raised twice.** The EF interceptor on `User` and `Session` raises the counter after the save **and again after the
  commit**, because a cache filled between the two still read the old rows. That's what `AccessChangePending` and
  `OnCommit` on `IIdentityDb` are for.
- **Readers take the number before they read.** A reader, such as forward auth filling its cache, takes the current
  number first, then reads the database, and keeps the entry only while the number is unchanged. Being told
  afterwards would leave a gap, so the seam is a number to read, not a subscription.
- **Bulk updates.** `ExecuteUpdate` and `ExecuteDelete` skip the interceptor, so they call `AccessChanged()`. The check
  for that runs over the library's code **and the app's**: the Organizr import and `POST /api/v2/login` stay in
  HomePort and change users or sessions in bulk. `OwnWaters.Testing.BulkUpdateScan` reads both as C# syntax and
  fails closed. Each app lists the entity types that hold no access, by full name with a reason each
  (`BulkWriteTables.Harmless`), and may add access entities of its own. The scan compiles the code to resolve each
  query to its real entity type, so an alias or a qualified name can't pass an access entity off as harmless. An
  `ExecuteUpdate` or `ExecuteDelete` on a harmless entity passes; for `ExecuteUpdate`, every type on every setter's
  property path must be harmless too, since `n => n.User!.Disabled` writes the user's table. A harmless entity must not cascade into one that
  isn't, because a database cascade or SET NULL on delete skips the interceptor, and must not share a table (table
  splitting, an owned type) or an inheritance hierarchy with one that isn't. **An app with a harmless list must run
  `BulkWriteTables.HarmlessProblems` against its context's model in its tests**; `ThrowIfHarmlessProblems` is the
  one-line form. The startup check can't, since the list lives in the tests. Any
  other bulk write (an access entity, one on neither list, a query that can't be resolved) and all raw SQL and
  ADO.NET commands (raw SQL queries such as `FromSqlRaw` and `SqlQueryRaw` included, since they can run
  `UPDATE ... RETURNING`) need an `AccessChanged()` statement later in the same block, reached with no `return`, `throw`,
  `break`, `continue` or `goto` in between, or a `// access-checked: <reason>` comment. `#if` branches are read too.
  `.razor` and `.cshtml` files are read as text and fail closed: any line naming a bulk write or raw SQL call needs
  a line above that is nothing but the marker (`// access-checked: <reason>` or `@* access-checked: <reason> *@`).
  In an `ExecuteUpdate`, the setter builder may only be the receiver of `SetProperty` calls. **The scan doesn't see** a method group (a bulk write named, not called),
  reflection or `dynamic`, generated code, SQL through another library (Dapper's `Execute`, say), or other file
  types; those are left to review.
- **The startup check looks for the interceptor itself** on the app's `DbContext`, not only for the store, because
  providing the store doesn't prove the interceptor is installed.
- HomePort's gate, forward auth (C16) and the work in #298 read the counter exactly as they read `AccessGeneration`
  today. Only the type's namespace changes.
- A HomePort switch test signs someone out, disables someone and lowers a level, and checks that forward auth refuses
  the next request at once.

### Options and settings

- **Startup options**: `services.AddOwnWatersIdentity(o => ...)`. The app sets its name, the cookie scheme, the path
  base, callback paths, which sign-in methods it offers, and the names of its group levels.
- **Cookie names are asked per request**, never fixed at startup. The name depends on whether the public address is
  https, and with HomePort #285 an Admin can change that address while the app runs, with both names accepted for a
  while. So the library asks the app's `ISessionCookieNames` on each request for the name to write and the names to
  accept, read from a live options source (`IOptionsMonitor` or equivalent). HomePort's adapter returns what
  `SessionCookie` decides today (`homeport_session`, its `__Host-` form over https, and both during a change).
- **Data Protection purpose strings and secret names are the app's.** Stored and in-flight values are encrypted with
  fixed purpose strings, and renaming any of them with the namespaces would make stored secrets unreadable (the Entra
  certificate, so Entra sign-in breaks) and fail sign-ins and two-factor setups in progress. So the app passes every
  purpose string and secret name the library uses in through options (`IdentityProtectionNames`), and HomePort passes
  today's exact values (`IdentityProtectionNames.HomePort`). Rigging passes its own. The full list for the code that
  moves, with the two kinds of name that aren't options marked:

  | What | Purpose string or name, unchanged |
  | --- | --- |
  | Secret store | `HomePort.Secrets` (`SecretStore.Purpose`). **Not an option:** it stays inside HomePort's `SecretStore`, the adapter behind `IIdentitySecretStore`, which does the encrypting; the library only sees plaintext through the seam |
  | Two-factor secret of a user | secret name `users.<id>.totpSecret` |
  | LDAP bind password | secret name `ldap.bindPassword` (`LdapSettings.BindPasswordSecret`) |
  | Client secret of each single sign-on provider | secret name `<provider section>.clientSecret` (`OidcSettings.SecretName`) |
  | Entra certificate | not in the secret store: the file `<DataPath>/keys/oidc-entra-client.pfx.protected` (`EntraCertificate.FileName`), protected with `HomePort.Oidc.EntraCertificate` (`EntraCertificate.Purpose`); file name and folder unchanged |
  | Sign-in state during single sign-on | `HomePort.Oidc.State` |
  | ID token hint kept for sign-out | `HomePort.Oidc.IdTokenHint` |
  | Two-factor step between password and code | `HomePort.SignIn.TwoFactorPending` |
  | Two-factor setup in progress | `HomePort.Totp.Enroll.v2` (time-limited) |
  | Fresh codes for single sign-on settings and links | `sso-settings-code`, `link-code` |
  | Account tokens (reset, registration) | `reset`, `register`. **Not options:** they're values stored in `AccountTokens.Purpose`, not Data Protection purposes, so they're constants in the library (`AccountToken.ResetPurpose`, `AccountToken.RegisterPurpose`), the same in every app |
  | Cookie ticket | derived by ASP.NET from the cookie scheme name, which stays the same |

  HomePort's `Backups/ArchiveSecrets.cs` stays in HomePort and uses `EntraCertificate.Purpose` and
  `SecretStore.Purpose`. In the switch PR it takes the Entra certificate's purpose from
  `IdentityProtectionNames.EntraCertificatePurpose`, the option the library uses, and keeps `SecretStore.Purpose`,
  which stays HomePort's own constant. The Organizr import (`OrganizrImport.People.cs`)
  also stays: it writes `users.{id}.totpSecret` as a literal today and clears a user's secrets by the `users.{id}.`
  prefix, next to `users.<id>.totpPending` (Organizr API) and `users.<id>.plexToken` (Plex). In the switch PR it takes
  the two-factor secret name and the per-user prefix from the same option the library uses, so a renamed option can't
  silently break imported two-factor. Purposes of code that stays in HomePort (gate,
  Jellyfin, Plex, widgets) aren't touched at all.
- **Saved settings** (the sign-in page options, providers, LDAP, remember-me length, lockout, profile pictures):
  `IIdentitySettingsStore`, read and written by section name. HomePort's adapter uses its `SettingsStore` with the
  same section names and JSON, so nothing is re-entered. Fields only HomePort knows (the Organizr cookie options sit in
  the sign-in section today) are kept on every write, never dropped. A field stored twice reads as the last one and a
  save keeps that one, with a warning. `IdentitySettings.GetCheckedAsync` is HomePort's checked read (a `null` where
  the class has none fails), for the settings API and profile pictures.
  **Known limit, a follow-up:** HomePort's adapter makes the version from the row's `Updated` time, for parity. That
  doesn't guarantee a new version on every write (two writes in the same tick, or a clock set back). A new app uses a
  counter or a new GUID per write; HomePort can move to a hash of the JSON plus `Updated`, compared in the same
  `UPDATE`, without a migration.
- **Secrets** (client secrets, certificates, LDAP bind passwords): `IIdentitySecretStore`. HomePort's adapter is its
  `SecretStore`. Rigging's is its own encrypted store. The library never logs or returns a secret. A provider's client
  secret may point at a file (`file:/run/secrets/...`), read through `IIdentitySecretStore.ResolveAsync`;
  `IdentitySecrets.ResolveAsync` implements it for an app's adapter. Only files under the folders the operator names
  in configuration or the environment (`SecretFileRules.Roots`, `/run/secrets` by default) are read, checked on the
  full path and then walked one step at a time, a link followed only while it stays inside the root. Only a regular,
  non-empty file of at most 64 KB is read: the handle's length must be 1 to 64 KB, at most 64 KB plus one byte is
  read from it, and where the handle really leads is checked against the same folders (`/proc/self/fd` on Linux,
  `GetFinalPathNameByHandleW` on Windows; on macOS and other platforms nothing is read). Any error in the open or the
  checks counts as unreadable. Known limit: a pipe swapped in between the checks and the open can keep one pool
  thread waiting after the 5 second timeout gives up; that needs write access inside a secret root. `..`, UNC, device and `name:stream` paths, the folders in
  `SecretFileRules.Refused` and the app's data folder are refused; the data folder is a required argument of
  `AddOwnWatersIdentity` and is refused whatever else is set. Nothing about a refused path is looked up on disk, and a
  refused file gives the same answer as a missing one. A bad root (a filesystem root, one that contains the data
  folder or is inside it, a relative, UNC or device path) is always dropped. By default (`OnBadRoot = Ignore`) the
  app still starts, logs an error and lists the root in `IdentityStartupReport` for its pages; with `Stop` the host
  doesn't start.
- **Data Protection** stays the app's. The library never sets an application name or a key ring, so HomePort's
  existing cookies, links and tickets still decrypt.

### Audit and alerts

An audit entry is always saved in the same transaction as the change it records, as HomePort's `AdminAudit.Add` does
today. So the seam is `IIdentityAudit.Add(db, entry)`: it adds the entry to the caller's own `IIdentityDb` and doesn't
save. The library's next `SaveChangesAsync` writes both, or neither. The action names are HomePort's current ones.
HomePort's adapter adds the same `AuditEntry` rows, so its audit page, filters, CSV export and security alerts see no
difference. Rigging's adapter adds its own audit rows to `RiggingDb`. A library test fails a save on purpose and
checks that neither the change nor its entry was written.

### Hooks

HomePort's `SignInHooks` becomes the library's hook point: after sign-in, after sign-out, on a new device, on a level
change, and on a session ending. HomePort uses it for the gate cookie, Dock, new-device alerts and Organizr cookies.
Rigging uses it for its own needs. Mail (recovery, invites, confirm registration) goes through `IAccountMail`, which
each app sends with its own mail settings.

### Confirm it's you

The library decides when to ask (`OwnWaters.Identity.Confirm`, lib-v0.3.0); the app supplies what only it knows.

- **Groups are the app's.** Each app registers its own `ConfirmGroups`, with a key, a title and a default (Follow
  the setting or Every time). A new group in an app, such as the one HomePort #371 adds, needs no library change.
- **What counts is the app's, and fails closed.** The app passes a `ConfirmTrust` for each action:
  - the need: any way, a second step, or no recovery code;
  - the providers whose second step counts in this session now;
  - the providers a plain fresh sign-in counts for;
  - whether the password counts at all.

  A provider the app doesn't list, and any way the library doesn't know, never counts. These are HomePort's
  `SignInProof.CountsAsync` rules.
- **The library enforces which ways count for linking and new codes** (lib-v0.3.1). Linking a sign-in
  (`ConfirmFor.LinkSignIn`) and new recovery codes (`ConfirmFor.NewRecoveryCodes`) never take a recovery code, whatever
  need the app passes: the dialog doesn't offer one, an answer with one doesn't pass, and a confirm given with one
  doesn't count at the gate. Every other purpose follows the need the app passes, as before.
- **On means once every N hours, for admin changes.** Within the window, an admin change counts any confirm whose way
  meets its need, whatever the confirm was given for.
- **Own-account changes always confirm again, as in HomePort.** Linking a sign-in, new recovery codes and every other
  own-account action (and any purpose the library doesn't know) ignore the setting, the window and a window started at
  sign-in. Only a confirm just given for that purpose, or the one held for its retry, counts. It works one way only: a
  fresh own-account confirm starts the window admin changes use, but an admin confirm never covers an own-account change.
- **Anything an app leaves out falls to the strict side.** A missing or unknown purpose always confirms again, and a
  provider's `auth_time` more than 60 seconds ahead of the clock counts as no time.
- **A confirm just given is held for a retry, as in HomePort.** After a right answer in the dialog, the app keeps one
  `ConfirmFresh` for the session. This single-use confirm (held for a retry, spent by an Every time action, or by one
  framed submit without proven visibility) counts only for the same person, session and security stamp, for the same
  purpose (admin changes, the person's own account, or the app's own) and group, and for 10 minutes from when it was
  given, never renewed. A `ConfirmChange` holds it while the change runs. It's used up when the change succeeds, and
  given back when the change is refused (a form with a mistake), so the retry doesn't ask again. With Every time, one
  confirm makes one successful change, and a second change at the same moment asks. A confirm given in a frame
  without proven visibility counts for that one submit only, with no retry.
- **The stored value always fits its column** (`Session.ConfirmedProvider`, 50 characters). A provider id that would
  make it too long, or that holds `:`, `#` or `~`, is stored as `~` and 16 hex characters of its SHA-256.
  - HomePort's reader today still reads that value. `in:~…` and `mfa:~…` never count where a second step is needed.
    Where none is, and HomePort doesn't follow SHIP, it counts any `sso:` or `mfa:` value as a plain sign-in whatever
    the id, so the short form counts there exactly as any plain sign-in does, and nothing counts for more than before.
  - Any other way that wouldn't fit is refused with an error, never cut short.

### Things found by scanning

HomePort finds some things by scanning its own assemblies, and moved classes would drop out without an error:

- `SettingsCheck` (checks settings when an archive is restored) scans three assemblies and only types in namespaces
  starting with `HomePort`.
- `AdminNav.Discover` and `AccountLinks.Discover` build the admin and account menus from page attributes.

So the library never relies on being found by accident. Each library project exposes its assembly as a marker
(`OwnWatersIdentity.Assembly` and so on), and the app registers those assemblies explicitly with its scanners.
HomePort's `SettingsCheck` takes the library's assemblies and the `OwnWaters` namespace prefix as well. Menu entries
stay on the app's thin pages, which carry the attributes and the required level, so menus are still built from the
app's own pages. Each HomePort switch PR adds a test that the list of known settings sections, menu entries and
routes, each with its required level, is exactly the same before and after.

### Texts and languages

The sign-in, two-factor, recovery, account and admin texts move with the code, as embedded resources of the library in
English and French, worded by the glossary. The library owns them. An app sets its own name in them (for example "Sign
in to Rigging") through `ISignInBranding`, can replace any single text through its own resource provider, and adds a
language by shipping its own resource file. A language added to the library reaches both apps at the next bump.
HomePort's `UiText` keeps its other texts and reads the moved ones from the library, so its language switch still
covers every page.

### UI hosting

- Pages with their own address (sign-in, two-factor, recovery, reset, Confirm it's you) are `@page` components in
  `OwnWaters.Identity.UI`, at HomePort's current paths. The app adds the assembly to its router and to
  `MapRazorComponents`. Rigging redirects its old paths.
- Account and admin sections are plain components. Each app places them in its own layout and menus with a thin page
  of its own, so HomePort's admin layout and Rigging's panels stay theirs.
- Branding (app name, logo, sign-in background) comes from `ISignInBranding`.
- Static files are served from `_content/OwnWaters.UI/` and `_content/OwnWaters.Identity.UI/`. Each app's security
  headers must allow them (they're same-origin, so today's policies already do).
- Whether a page runs inside a frame is the app's decision through a hook, so Dock rules stay with the Dock code.

## 4. Suite contracts it touches

- **C10 sign-in profile and C11 SHIP OIDC.** The library holds the one implementation of the SHIP client, so both apps
  follow the same profile version at once. Its CI runs SHIP's `sign-in-vectors.json` at the pinned profile version
  (1.2). Moving a profile version is a library release. This also closes D6 for HomePort when it adopts the release
  with "Sign in with SHIP".
- **C24 directory feed.** The feed client and its rules move as HomePort finishes them, unchanged: objectGUID decides,
  the same per-client filter, and each app with its own confidential SHIP client. Only HomePort uses it today. Rigging
  can turn it on later without new code.
- **C1 Dock and C12.** The library has no Dock code. Third-party sign-in stays top-level when the provider refuses
  framing, as today. Confirm it's you will open in a new tab once HomePort #299 (still open) merges, and the library
  takes that flow with it. `dock_standalone=1` and framing stay in
  the apps.
- **C16 forward auth and the gate** stay in HomePort. They keep reading sessions and the access generation through the
  library's `IAccessGeneration`, so a sign-out or a lost level reaches them at once, as today.
- **C8 Rigging sign-in** is replaced in practice: after Rigging switches, its design doc points here, and the C8 row
  says so.
- **C15 design tokens.** `tokens.md` moves from HomePort to this repo's `docs/branding/tokens.md`, in the same PR as
  `lib-v0.1.0` and not before, so the tokens and the code that implements them sit side by side. HomePort keeps a short
  page at its old path that links here, because its docs and code point to it. SHIP's copy is replaced by a link too.
  Changes still need HomePort's and SHIP's review, as for every contract. The library starts at v1.1, the version
  HomePort already applied.
- **C27** is this library. Changes to its public API or to what a person sees go through the same review as any
  cross-app contract.

## 5. Migration

### Order

HomePort's sign-in and user code is changing right now: Confirm it's you in a new tab (#299, planned), "Link my account", the
Organizr import (#289, #295) and, biggest of all, users and groups from SHIP, whose later parts change sign-in,
two-factor, read-only profile fields and the `Users` table and add four tables. The extraction is designed for the code
as it will be. To avoid copying a moving target:

1. Library projects, CI, the UI pieces and the move of `tokens.md` (`lib-v0.1.0`) start once this design merges. They
   don't touch the sign-in code.
2. From `lib-v0.2.0` on, the work waits until all of these have merged in HomePort: the SHIP-mode migration (the new
   `Users` column and four tables), #285 (public address changes while running), #298 (builds on the access
   moments), #299 (Confirm it's you in a new tab) and "Link my account". The HomePort chat reports each one as it
   merges.
3. `lib-v0.2.0` also can't start until all of HomePort's review points are in this text and HomePort has said they're
   OK.
4. Each later step copies one area from HomePort `main` at a named commit. While that area's switch PR is open in
   HomePort, fixes to that area land in the library first and HomePort takes them with the switch. The freeze is per
   area and short.

### Library releases

| Tag | Contents | HomePort switch |
| --- | --- | --- |
| `lib-v0.1.0` | `OwnWaters.UI`: theme, tokens, status chip, theme choice, sign-in layout, controls. `tokens.md` moves here in the same PR | Swap its copies for the library's, and leave a link page where `tokens.md` was. Screenshots before and after must match |
| `lib-v0.2.0` | Entities, mapping, ending access at once, `IIdentityDb`, settings, secrets, purpose strings, cookie names and audit seams | Implement the seams and register the library's assemblies. The schema checks below must show no change, so no new migration |
| `lib-v0.3.0` | Confirm it's you: the setting, the gate, the ways to confirm (a seam) and recovery codes. Local sign-in, passwords, two-factor, sessions, remember-me, lockout and recovery follow in a later release. The dialog comes with the `OwnWaters.Identity.UI` pages | Keep its gate behind one small interface and switch it to the library's, with no change in what it asks |
| `lib-v0.3.1` | Confirm it's you, ready to adopt: the library enforces which ways count for linking and new codes, and the stronger of a restore keeps both sides' unknown fields | Apps may use the confirm parts from this release on (see "Adopting a release" below) |
| `lib-v0.4.0` | Single sign-on (SHIP, Entra, others, linking, back-channel logout) and LDAP, directory groups and photos, the C24 feed client | Same |
| `lib-v0.5.0` | `OwnWaters.Identity.UI` pages | Same, with screenshot checks |
| `lib-v1.0.0` | API frozen | Rigging starts |

**`OwnWaters.UI` is adopted now (Josh, 2026-12-31).** Josh asked for HomePort and Rigging to start using
`OwnWaters.UI` from `lib-v0.1.0` straight away. Both are adding the submodule, pinned at that tag, for the UI only. Identity adoption
doesn't change: HomePort from `lib-v0.2.0` on, as in the table, and Rigging from `lib-v1.0.0`.

### HomePort: no behaviour change, nothing lost

- **Database.** HomePort keeps owning its database and all its migrations. The library maps the tables HomePort
  already has, with the same names, types, keys and indexes, so the switch adds no migration and moves no data. Users,
  password hashes (including imported Organizr bcrypt hashes and their rehash at the next sign-in), recovery codes,
  external links, sessions and remember-me all stay in the same rows. Two-factor secrets and the Entra certificate
  stay where they are too: in the secret store under the same names and purposes (section 3). The Organizr API
  keeps reading the same tables through the library's services.
- **Proof the schema didn't change.** The check that counts comes from the model itself: the SQL from
  `Database.GenerateCreateScript()` in the release before and in the switch PR must be the same, byte for byte. That
  covers every mapping call, so an extra table or column from the library (section 3) can't slip in. A switch PR that
  adds a migration is refused. Two more checks run as extras: EF finds no pending model changes, and a new database's
  `sqlite_master` matches. Neither can prove the mapping alone: the snapshot is updated in the same PR, and a new
  database is built by the unchanged migrations. The migration snapshot names the CLR types (`HomePort.Data.User`),
  so it's the only migration file whose text changes. Old migration files stay byte for byte as they are, comments
  included, because HomePort's deploy stops when one of them changes.
- **Proof nothing else changed.** HomePort's whole test suite passes, plus the scanning test and the access test
  above. A new upgrade test opens a database and key ring made by the HomePort release before the switch, with
  made-up data:
  - a local account, an imported Organizr bcrypt hash, two-factor on, a SHIP link, a Local account;
  - someone disabled, a remembered session and a locked session;
  - a pending invite and a password reset link;
  - an uploaded profile picture;
  - a stored client secret, a stored Entra certificate and a two-factor secret in the secret store;
  - an archive made by the release before, restored after.

  It checks that each person signs in the same way (including through `POST /api/v2/login`), the disabled person
  can't, the sessions are still valid and the locked one is still locked, the invite and reset link still work, the
  picture still shows, the client secret decrypts, Entra sign-in works with the stored certificate, the two-factor
  code is accepted, the archive restores, and forward auth refuses the
  next request right after a sign-out.
- **Cookies, claims and purposes.** Cookie names and their per-request rules, the cookie scheme, claim type strings,
  every purpose string and secret name in the table in section 3, and the Data Protection key ring stay the same, so nobody is signed out by the upgrade.
- **Going back.** The schema doesn't change, so reverting a switch PR loses nothing.

### Rigging, after `lib-v1.0.0`

Rigging's tables are different today (`Admins`, `AdminSessions`, `AdminLinks`, `RevokedIdentities`) and only admins
can sign in. Its switch is one release, built around one rule: **after the switch, nothing can read the old tables by
accident, and an old release can't either.**

1. **Migration.** One migration adds the library's tables to `RiggingDb`: `ApplyOwnWatersIdentity()`,
   `ApplyOwnWatersRevokedIdentities()` and `ApplyOwnWatersAccountExtras()` (not the SHIP feed tables, unless Rigging
   later follows SHIP's directory). Rigging's `Settings`, `Audit` and `ApiTokens` don't clash. Rigging has no foreign keys:
   `ApiTokens.CreatedByAdminId` and `PairingCodes.CreatedByAdminId` are plain integer columns, so the rename carries
   nothing along and no table is rebuilt. The library adds no foreign keys or cascade deletes to Rigging's own tables,
   so deleting library rows (for example at rollback) never deletes a token or pairing code, and the old release can
   still insert into those tables after a rollback.

   **The migration is edited by hand to drop nothing.** Removing the old sets from the model (step 2) makes EF write
   `DropTable` for `Admins`, `AdminLinks`, `RevokedIdentities` and `AdminSessions` into the same migration, which
   would run before the switch step and lose everything. Those lines are deleted by hand. A test inspects the switch
   migration and fails on any `DropTable`, `DropColumn` or `RenameTable`: the renames are done by the switch step, not
   the migration. The later drop of the `_frozen` tables is a raw SQL migration in a later release, using
   `DROP TABLE IF EXISTS`.
2. **Every reader and writer moves to `Users` in the same release.** The `Admins`, `AdminLinks` and
   `RevokedIdentities` sets, and `AdminSessions` (replaced by the library's sessions), are removed from `RiggingDb`, so
   a forgotten use is a compile error. The switch step and the rollback command reach those tables only through SQL.
   Moved:
   - the per-call token check in `Api/ApiTokens.cs` and `Data/ApiToken.cs` (creator disabled, below Admin, or not
     authorized any more, with the deadline rule from decision 2);
   - expiry warnings (`RiggingExpirySource`) and pairing codes (`CreatedByAdminId`);
   - alert recipients in `Alerts/AlertChannels.cs`, `Alerts/AlertSender.cs` and `Alerts/AlertSettings.cs`, by user id
     and by user name, keeping the rule that only active admins with a usable address get alerts and the tier-0 check
     that a recipient is still active and not disabled; `Components/Pages/SettingsAlerts.razor`
     picks recipients, and the admin ids stored in alert settings stay valid because ids are kept;
   - the actor's name at pairing in `Agents/Hosts.cs`, and the setup check in `Mcp/SetupChecks.cs`;
   - the profile name and picture in `Components/Pages/SignInOverview.razor` and `Components/Layout/MainLayout.razor`;
   - `Data/EntraSubjects.cs` at startup (the live copy, now on the library's tables; the switch step keeps a frozen
     copy of today's logic, step 3.1), `AuthorizationRenewal` and `AdminCli`;
   - all of Rigging's own sign-in code, which the library replaces.

   API tokens themselves don't change: ids, prefixes, hashes, scopes, networks and expiry stay in the same rows, so
   existing API and MCP clients keep working. A token made after the switch by an admin who existed before keeps
   working after a rollback (same id). One made by a user created after the switch fails closed in the old release,
   and the rollback revokes it and says so in its audit entry.

   Disabling, removing or lowering a user still revokes their API tokens, as `AdminCli`, `AuthorizationRenewal` and
   `EntraSubjects` do today, through the library's hook for those moments.

   **The grep test matches code uses only,** not words: member access (`.Admins`, `.AdminLinks`, `.AdminSessions`,
   `.RevokedIdentities`), `DbSet<Admin`, `DbSet<AdminLink`, `DbSet<AdminSession`, `DbSet<RevokedIdentity`, and those
   table names quoted or bracketed in SQL. So user-visible text such as "Admins only" and doc comments don't trip it.
   It covers `src/` and `tests/`, and skips the switch step, the rollback command, their own tests and
   `Data/Migrations/` (old migrations stay byte for byte as they are). The roughly 35 test files that use the old sets
   today are handled in the same PR: tests of behaviour that carries on are ported to `Users` and the library's
   tables, tests of the old sign-in code that the library replaces are dropped in favour of the library's and the
   ported OIDC tests (decision 5), and tests that need the old tables (such as the R1-era database that
   `EntraSubjectMigrationTests` builds) move under the switch-step tests.
3. **The switch step, in one transaction.** At startup Rigging opens a write transaction with `BEGIN IMMEDIATE` and
   only then checks that `Admins` exists and `Admins_frozen` doesn't. The admin CLI and the web host can start at the
   same moment, and checking inside the write lock means only one of them copies. Then it:
   1. runs a **frozen copy of today's `EntraSubjects.FinishAsync` logic** on the old tables: it merges duplicate links
      written in different spellings, keeps the strongest revocation per identity, drops a revocation that a later
      `admin link` replaced, and disables any admin left with no link (revoking their sessions and tokens). Today's
      code can't be called as it is: it goes through the sets step 2 removes, and it opens its own transaction, which
      EF refuses inside the switch's. So the copy is kept for the switch step only, on plain SQL over the switch's own
      connection and its `BEGIN IMMEDIATE` transaction, with no transaction of its own. It never changes after this
      release. A test runs it on a database made by the release before (the R1-era database
      `EntraSubjectMigrationTests` builds) and checks it gives the same result as today's code. After that the links
      and revocations are copied as they are, with no rule of our own;
   2. checks that the copy can't fail, and if it can, stops with a report and writes nothing: two user names
      that differ only in case (Rigging's index is case-sensitive, `Users.Username` is `NOCASE`), a link whose
      provider has no library provider id, or any admin's two-factor secret that can't be decrypted (a lost or
      wrong key ring). Nobody is ever copied without their two-factor;
   3. copies each admin into `Users` **with the same `Id`**, and each link into `ExternalLogins` with the same user
      id, so `ApiTokens` rows keep their owners;
   4. revokes every `AdminSessions` row (everyone signs in again, decision 4);
   5. renames `Admins`, `AdminLinks` and `RevokedIdentities` to `Admins_frozen`, `AdminLinks_frozen` and
      `RevokedIdentities_frozen`;
   6. writes a switch report to the audit log.

   SQLite runs table changes inside transactions too, so a crash halfway leaves nothing behind in the database, and
   the next start redoes the step from the beginning. Two things live outside the transaction: two-factor secrets
   (if the secret store isn't in the same database) and copied profile pictures. Both are written under names made
   only from the user id (`users.<id>.totpSecret`, one fixed picture file name per id), so a redo overwrites instead
   of adding, and the rollback deletes them. The step runs in code, not SQL, because it needs Rigging's Data
   Protection keys.

   **When the pre-check refuses.** The library-tables migration has already committed, but nothing was renamed or
   copied, so Rigging stops with the report and the admin has two ways out:
   - run the old image again, which still works because its tables are untouched and the new tables have no foreign
     keys into them, fix the clash there (rename a user, re-link or remove a link) and upgrade again; or
   - run `rigging identity rename <old> <new>` from the new image, which, like rollback, works without starting the
     web host, then start again.

   A two-factor secret that can't be decrypted means the key ring is wrong: restore the right key folder and start
   again, or reset that admin's two-factor with the old image.

   **The local emergency admin works from the first start** on the new code, with the `LocalNetworks` rule, so a
   provider that's down during the upgrade can't lock everyone out.
4. **The fields map like this:**

   | Rigging | Library | How |
   | --- | --- | --- |
   | `Id`, `Email`, `DisplayName`, `Disabled` | same | copied |
   | `UserName` | `Username` | copied; a case-only collision stops the switch before anything is written (step 3.2) |
   | none | `IdentifiersTrusted` | always `false`, so single sign-on never links to a copied admin by user name or email |
   | `CreatedAt`, `LastSignInAt` (`DateTimeOffset` as ticks) | `Created`, `LastLogin` (UTC `DateTime`) | converted to UTC |
   | `Origin` | `AuthSource` | `local`, or the provider or LDAP source |
   | `PasswordHash` (Rigging's PBKDF2-SHA256 format) | `PasswordHash` | copied as is; an extra hash format in the library verifies it and rehashes at the next sign-in, as for bcrypt |
   | `TotpSecretProtected` | secret store, `users.<id>.totpSecret` | unprotected with Rigging's key, stored through Rigging's secret store |
   | `RecoveryCodes` | `TotpRecoveryCodes` | copied as is: Rigging already stores lower-case hex SHA-256 with the same generator and normalization as HomePort (the base64url comment on `Admin.RecoveryCodes` is stale); a test checks a Rigging-made code still works |
   | `LastTotpStep` | `TotpLastStep` | copied, so a used code can't be replayed |
   | `CredentialStamp` | `SecurityStamp` | copied |
   | `Picture` (a file name in `<data>/avatars`) | `Image` | the file is copied into the library's picture folder, checked again with `ImageCheck`, and `Image` set to its path; a file that fails the check is left out and the person gets initials, noted in the report |
   | `Status = pending` | the library's pending-approval state | copied as pending, never active, and listed in the report; an Admin approves them with one click on the Users page (decision 3); rollback restores them as pending |
   | `EnrollmentCodeHash`, `EnrollmentCodeExpiresAt` | the library's enrollment code | copied as they are, for the first authenticator setup; expired codes stay expired |
   | `AuthorizedUntil`, `DeauthorizedAt`, `GraceUsedAt` | the library's authorization deadline (decision 2) | one to one, and written back one to one at rollback |
   | `DisplayNameChosen` | the library's "chose own display name" flag (decision 6) | one to one, both ways |
   | `AdminLinks.Provider` | `ExternalLogins.Provider` | mapped to the library's provider id for the same provider; one with no match stops the switch (step 3.2) |
   | `AdminLinks` issuer and subject | `ExternalLogins` | copied, same user id |
   | `AdminLinks.Grant` | not needed after step 3.1 | `EntraSubjects.FinishAsync` has already applied what the grant decides |
   | `RevokedIdentities`, `Kind = Deprovisioned` | the library's revoked identities, deprovisioned kind | blocks every sign-in and self-link for that identity until an admin links it again; test: a deprovisioned identity can't sign in or link itself after the switch, and can once an admin links it |
   | `RevokedIdentities`, provider sign-out kind | the library's revoked identities, provider sign-out kind | refuses only sign-ins that started before `RevokedAt`; test: a sign-in started before is refused, one started after works |

5. **Provider registrations keep working:** callback and back-channel paths come from options, so Rigging keeps the
   redirect addresses already registered at SHIP and Entra.
6. **A plain downgrade fails closed.** If someone runs the old image without the rollback command, the old release
   finds no `Admins`, `AdminLinks` or `RevokedIdentities`. It won't start, or refuses every sign-in and token, until
   the command has run, and the old sessions were revoked at the switch anyway. Nobody gets in through stale rows.
7. **Going back: `rigging identity rollback`.** It runs from the new image without starting the web host, so it works
   when the new release won't start (for example `docker run --rm` with the data volume and the command). In one
   transaction it writes back every security change made since the switch, failing closed, then renames the frozen
   tables back, revokes every session, deletes the library's identity rows so a later upgrade starts clean, and
   writes an audit entry. For each admin:
   - disabled, deleted or lowered below Admin: disabled in `Admins`;
   - `SecurityStamp` no longer equal to the copied `CredentialStamp`: disabled in `Admins`. The stamp changes on a
     password set or reset, a two-factor change, a removed link, "sign out everywhere", a level or group change from
     the directory, and an admin's edit of the account. It never changes on the automatic rehash at sign-in, and a
     test proves that. So the rollback disables more admins than a password change alone would. That is deliberate:
     a changed new hash can't be written in Rigging's format, the others can't be told apart cheaply, and disabling
     fails closed. An admin re-enables them with Rigging's CLI;
   - a two-factor secret set or reset: written back, protected again with Rigging's key. It also changed the stamp, so
     the admin is disabled as well: disable wins, and the new secret is in place for when they're re-enabled;
   - recovery codes: the remaining ones written back as they are, so used codes stay used;
   - `TotpLastStep` written back, so a code used just before the rollback can't be used again;
   - a link removed: removed from `AdminLinks`, and that admin is **disabled**. In the old release an admin with no
     link counts as local, so their token would skip the deadline and pass from `LocalNetworks`; disabling closes
     that. A link added is not copied back;
   - the deadline fields (`AuthorizedUntil`, `DeauthorizedAt`, `GraceUsedAt`): written back one to one, so the old
     release judges external admins on current deadlines;
   - pending admins: restored as pending;
   - revoked identities: written back to `RevokedIdentities` with their kind, deprovisioned or provider sign-out;
   - an admin created after the switch: not copied back, so they have no access in the old release.

   **Data Protection.** The command builds Data Protection through the same setup method as the web host (application
   name, key folder, key protection), so the secrets it writes back are readable by the old release. A test writes a
   secret with the command and reads it with the host.

   Then, for API tokens and pairing codes:
   - every `ApiTokens` row whose `CreatedByAdminId` isn't in the restored `Admins` is revoked. `PairingCodes` has no
     revoked column, so such a pairing code is deleted (it's single-use and short-lived, and nothing points at it);
   - the `Admins` id counter in `sqlite_sequence` is raised above the highest `Users.Id`, inserting the counter's row
     when there is none (no admin was ever inserted), so the old release never
     gives a new admin an id that a post-switch user had, and no orphaned token can come back under someone else.

   Tests cover both: a token made by a user created after the switch stays refused after the rollback, and the old
   release's next new admin gets an id above every `Users.Id`.

   So a rollback never brings back an old password, code, link or access, and the worst case is an admin re-enabled
   with Rigging's own CLI. **Why write back instead of refusing rollback:** going back is most needed exactly when the
   new release misbehaves, usually after people have already signed in and changed things, so refusing it once any
   change exists would make it useless when it matters. A release after the next one drops the frozen tables and the
   command.

### Decisions

No questions are left open.

Decided by Josh, 2026-12-31:

1. **Only Admins may sign in to Rigging.** A Rigging admin pairs hosts (root on them), runs plans and makes API and MCP
   tokens, and Rigging has no smaller role yet. Co-Admins and everyone else see "This account can't use Rigging. Ask
   an Admin of Rigging." Co-Admin could come in later, once Rigging has a reduced role such as read-only.

Decided by the Rigging chat:

2. **Authorization freshness comes into the library as an option, off for HomePort.** It covers the per-admin
   deadline, one outage extension, compare-and-set writes against `DeauthorizedAt`, the stamp and the single sign-on
   generation, and a definite "no" revoking API tokens, with hooks for "access ended" and a per-request session check
   (the local admin only from `LocalNetworks`). Rigging's per-call token check depends on it.
3. **First-enrollment approval stays,** as a one-click Approve on the library's Users page, only for external first
   sign-ins whose provider didn't prove MFA. `admin approve` stays as a break-glass command only, never a step on the
   host. Everyone without provider MFA uses the app's own two-factor, with the enrollment code for the first
   authenticator setup.
4. **Everyone signs in once at the switch,** and the local emergency admin works from the first start.
5. **HomePort's OIDC flow replaces ASP.NET's handler in Rigging,** with tests ported from Rigging for each of:
   - the callback at `/signin/oidc/<id>/callback` and back-channel logout at `/signin/oidc/<id>/backchannel`;
   - the redirect URI built from the configured public address, never the Host header;
   - PKCE S256 and `response_mode=query`;
   - Entra `client_assertion` with the certificate under Rigging's own purpose string;
   - key pins on the RFC 7638 thumbprint of the key that verified the token;
   - trusted audiences, with `azp` checked when there are several, and Entra's tenant check;
   - step-up with `prompt=login` and `max_age=0`, the same subject and 5-minute freshness checked on the server, and
     docked step-up opening in a new tab and landing on the same server session;
   - `prompt=none` renewal with `id_token_hint`;
   - back-channel logout's 5-minute `iat` window, and the `logout` revocation.
6. **A per-person "chose own display name" flag** in the library, honoured by the identity sync only when the app turns
   the option on. Off for HomePort.

What Rigging users see change: one sign-in after the upgrade, the library's sign-in and account pages and wording,
the refusal text above for anyone who isn't an Admin, and, after a rollback, admins who changed their password or
lost a link since the switch stay disabled until an Admin re-enables them. Nothing here changes HomePort.

Answered by HomePort:

- **Rigging rules in the library stay off for HomePort** unless the HomePort chat asks for one.
- **Revoked identities move into the library,** off by default, because unlinking someone who can link again just by
  signing in is a gap for any app. HomePort decides separately whether to turn it on.
- **`tokens.md` moves here** in the same PR as `lib-v0.1.0` (section 4).

## 6. Security fixes and releases

A fix in the library must reach both apps the same day.

1. **Fix.** The OwnWaters chat develops and tests the fix locally, with the library's full test suite and both apps
   built against it. No private advisory fork is used: Actions don't run there, and merging from the advisory page
   would need Josh, which would make this the one PR that waits for him.
2. **PR and merge.** It lands as a normal library PR with a plain title that doesn't reveal the problem ("Tighten
   session checks", for example). Everything public stays as plain as the title until the advisory is published: the
   reviewer's comments, commit messages, the library's release notes and both apps' bump PRs. The details go to the
   advisory, and the reviewer discusses them with the author locally, not on GitHub. CI runs as usual, and a separate local reviewer reviews it and merges. A fix that
   changes nothing a person sees needs no suite sign-off first. The Suite chat is told when it merges.
3. **Release, within the same hour.** The OwnWaters chat tags `lib-vX.Y.Z` on the merge commit and moves the
   `lib-release` branch to that tag.
4. **Pin bumps, within the same hour.** Each app's `.gitmodules` follows `lib-release`, and Dependabot (`gitsubmodule`,
   daily) opens bump PRs as a safety net. For a security fix the OwnWaters chat doesn't wait for it: it messages the
   HomePort and Rigging chats, and each opens its own bump PR at once, with a new migration if the release notes ask
   for one.
5. **Merge and deploy.** Each app's reviewer merges once CI passes, and each app deploys as it does for any merge.
6. **Advisory,** if there is one, is published only after both apps are deployed.

**The exposure window runs from the merge to the last deploy,** because once merged the fix is public on `main` and in
both bump PRs. Target: under 4 hours. Each app should show the library tag it was built with next to its own version.

A security fix in an area that is being extracted never waits for the library. If fixing the app's own copy is faster,
the app fixes it there first, and the library takes the same fix before that area's switch, so nothing is lost when
the copy is deleted.

## 7. Building in the apps

The submodule sits at `external/OwnWaters` in each app, pinned to a tag's commit.

- **Clone and local builds.** `git clone --recurse-submodules`, or `git submodule update --init` after a plain clone.
  A missing submodule would fail at restore (NU1105) before any normal build target runs, so the check runs before
  restore: an `InitialTargets` target in each app's `Directory.Build.targets` fails with that exact command if
  `external/OwnWaters/src` is missing. That covers `dotnet restore`, `dotnet build` and `dotnet test`.
- **CI.** Every job that builds uses `actions/checkout@v7` with `submodules: true`. The repo is public, so no token is
  needed. HomePort's docs-only skip must treat a change to `external/OwnWaters` (the pointer) as a code change.
- **Docker.** HomePort's `docker/Dockerfile` keeps the repo root as its context, which after the checkout above already holds the submodule's
  files. Its first build step is `RUN test -d external/OwnWaters/src || (echo "Run git submodule update --init" && exit 1)`,
  ahead of any restore. It then copies the library's `Directory.Build.props`, `Directory.Build.targets`, `Directory.Packages.props`,
  `global.json`, `.editorconfig` (so code style is checked by the same rules as in the library's own CI, since both
  apps build with `EnforceCodeStyleInBuild` and warnings as errors) and each project's `.csproj` and
  `packages.lock.json` before `dotnet restore`, so the restore layer stays cached, then copies
  `external/OwnWaters/src/`. `.dockerignore` adds `external/OwnWaters/docs/`, `external/OwnWaters/todo/`,
  `external/OwnWaters/tests/` and `**/.git`. A local `docker build` needs the submodule checked out too, and the first step
  stops it early if it isn't.
- **Which library commit.** The pointer in the app's repo is the only source. The Dockerfile passes the library's
  commit as a build argument next to `VCS_REF`, so the image records both.
- **Solutions.** The library's projects come in only through ProjectReferences from the app's projects. They are never
  added to `HomePort.slnx` or `Rigging.slnx`: a solution that lists them would fail while loading (MSB3202) when the
  submodule is missing, before `InitialTargets` runs, and people would see that instead of the clear message.
- **MSBuild files.** Library projects pick up the library's own `Directory.Build.props` and `Directory.Packages.props`,
  not the app's, because MSBuild uses the nearest one. That keeps the library building the same in either app.

### Adopting a release

Notes for an app switching to a library release, found while adopting the earlier ones:

- **The Docker build copies the library's `Directory.Build.targets` too**, next to its `Directory.Build.props`. The
  library's file is empty on purpose: without it, MSBuild finds the app's `Directory.Build.targets` above the
  submodule and applies the app's targets (such as the submodule check) to the library's projects, so the image builds
  differently from a clone.
- **A restore check that scans for settings classes includes the library's namespace.** An app check that only
  looks at types in its own namespace (HomePort's `SettingsCheck` looks for `HomePort*`) misses a settings class once
  it moves to the library, with no error. When settings classes move, such as `ConfirmSetting` in
  `OwnWaters.Identity.Confirm`, the check takes the `OwnWaters` prefix and the library's assemblies as well, and the
  before-and-after test of settings sections shows nothing lost.
- **Confirm it's you from lib-v0.3.1.** Apps may use the confirm parts (`OwnWaters.Identity.Confirm`) from 0.3.1 on.
  Pass `ConfirmFor.LinkSignIn` and `ConfirmFor.NewRecoveryCodes` for those two actions, so the library applies its
  rule for them.

## 8. Risks

| Risk | What we do |
| --- | --- |
| HomePort's sign-in work changes the same code during extraction | From `lib-v0.2.0` on, wait for the SHIP migration, #285, #298, #299 and "Link my account"; freeze one area at a time; fixes go to the library first while a switch PR is open |
| A mapping difference quietly changes HomePort's schema | The same `GenerateCreateScript()` output before and after, in every switch PR; no new migration; Rigging-only and optional tables behind their own mapping calls; old migration files untouched |
| Ending access misses a change | Counter in memory, raised after save and after commit, read before the database; interceptor checked at startup; bulk-update scan over the library and the app |
| Sign-in name uniqueness or UTC dates quietly lost | Helpers for `SaveChanges` and `ConfigureConventions`, with a startup check |
| People keep access to gated apps after a sign-out | Ending access at once is a required seam; the app can't start without it; a switch test checks forward auth right after a sign-out, a disable and a lower level |
| A change saved without its audit entry, or the other way round | The audit seam adds to the caller's context and never saves on its own |
| Moved settings or pages drop out of scanning without an error | Library assemblies registered explicitly; a test compares settings sections, menu entries and routes with their levels before and after |
| Stored secrets become unreadable | Purpose strings come from the app, unchanged; the upgrade test decrypts values from the release before |
| People signed out at upgrade, or during an address change | Same cookie names, asked per request; same scheme, claim strings and key ring; the upgrade test checks remembered and locked sessions |
| SQLite-specific rules break unseen | SQLite is the supported database; library tests run on a real SQLite file |
| A settings write drops HomePort-only fields | The settings seam keeps fields it doesn't know; a test saves through the library and reads the Organizr fields back |
| The public API is large, because over 100 HomePort files use users, groups and sessions | A checked-in public API list per project, checked in CI; everything else stays internal |
| Apps fall behind on fixes | `lib-release` branch, daily Dependabot bumps, and the same-day flow in section 6 |
| Package version clashes between library and app | Same versions pinned; apps never go behind the library; Dependabot in all three |
| A missing submodule breaks a build in a confusing way | `InitialTargets` check before restore, and a check first in the Dockerfile, both with the exact fix |
| A forgotten Rigging reader or writer uses stale admin rows | Old tables renamed at the switch and removed from `RiggingDb`; a grep test fails on any use |
| A plain image downgrade lets someone back in | Old sessions revoked at the switch; renamed tables make the old release fail closed |
| A Rigging rollback brings back old credentials or access | `rigging identity rollback` writes back every security change, failing closed, and runs without the web host |
| The migration drops the old tables before the copy | Hand-edited switch migration with a test that fails on `DropTable`, `DropColumn` or `RenameTable` |
| Back-channel sign-outs turn into permanent lockouts, or deprovisioned identities link again | Both revocation kinds mapped to their own library equivalents, each with a test, and both written back at rollback |
| An orphaned API token comes back under a new admin after a rollback | Rollback revokes tokens and pairing codes without an owner and raises the id counter |
| The switch fails halfway | Collisions checked first; copy and rename in one transaction, redone at the next start |
| A Rigging format doesn't carry over (user names, links, recovery codes, pictures, pending admins) | The mapping table in section 5, with a test per format |
| A security fix is public before both apps run it | Plain PR title; tag and bump PRs within the hour; target under 4 hours from merge to the last deploy |
| Rigging's stricter rules get lost | Decisions 2, 3 and 6 bring them into the library as options; decision 5 ports Rigging's sign-in tests |
| A real name or address slips into this public repo with copied code | Private-names check in CI on `src/` and `tests/` |
| Two copies of the tokens drift | `tokens.md` moves here with `lib-v0.1.0`; HomePort and SHIP link to it |

## 9. Build time

My own working time for Phase 2, not counting builds, test runs and review rounds: about 3 hours over six PRs
(scaffolding and CI 20 minutes, UI 25, storage seams 35, local sign-in 40, single sign-on and LDAP 40, pages 20).

## 10. Build notes for the sign-in work

Notes from the review, for the PRs from `lib-v0.2.0` on:

- **Keep HomePort's property order** in every entity class that moves. EF writes columns in property order, so a
  reordered class changes the `GenerateCreateScript()` output and fails the byte-for-byte compare in section 5.
- **Copy `AccessChanged()`'s wait for the commit.** When a transaction is open, HomePort doesn't raise the counter until
  the commit. The library's copy must keep that, or a cache can fill from rows that are about to change.
- **Rigging's host needs HomePort's SQLite `data_version` watch,** so it notices changes its own CLI makes from another
  process (disables, resets, approvals) without a restart.
