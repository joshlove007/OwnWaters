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

### Moves into the library

| Area | From HomePort |
| --- | --- |
| Accounts and groups | `User`, `Group`, `GroupLevels`, `Session`, `ExternalLogin`, `UserIdentifier`, `DirectoryIdentity`, `AccountToken`, `Invite`, `KnownDevice`, with their EF Core mapping. `UserRules`, `GroupRules`, `UserForm`, `UserIdentity` and the identity sync, `OwnerConfirmation`, `PasswordChange` |
| Local sign-in | `PasswordSignIn`, `LocalPasswords` (new hashes in ASP.NET Core Identity's format, imported bcrypt hashes still verify and are replaced at the next sign-in), password rules, `SignInThrottle` and lockout, `ReturnUrls`, `SignInMethods` (nobody removes their own last way in) |
| Two-factor | `Totp`, `TwoFactorPending`, `TwoFactorReset`, `FreshCode`, recovery codes |
| Sessions | `Sessions`, `SessionCookie`, `SessionRevalidation`, `SessionTouches`, `ScreenLock`, remember-me, the session list and "sign out everywhere" |
| Confirm it's you | `StepUp`, `StepUpAdmin`, including the new-tab flow from HomePort #299 |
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
| `OwnWaters.Identity` | Entities and their EF Core mapping, local sign-in, two-factor, sessions and cookies, remember-me, lockout, Confirm it's you, recovery, groups and levels, profile pictures, and the seam interfaces | EF Core (relational only, no provider), BCrypt.Net-Next, Microsoft.AspNetCore.Identity's hasher |
| `OwnWaters.Identity.Oidc` | Single sign-on: SHIP, Entra, other providers, account linking, back-channel logout, and the C24 directory feed client | `OwnWaters.Identity`, Microsoft.IdentityModel.JsonWebTokens |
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
11.0.1, JsonWebTokens 8.25.0, BCrypt.Net-Next 4.2.1, xunit.v3 4.0.4). An app may move a package ahead of the library,
which NuGet accepts, but never behind it, which fails the build. Dependabot runs in all three repos.

`InvariantGlobalization` differs (off in HomePort, on in Rigging). It's an app setting, and the library's tests run
with it on, so nothing in the library depends on culture data.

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
- `IIdentityDb`, an interface with the `DbSet`s it needs plus `SaveChangesAsync` and transactions. The app's own
  `DbContext` implements it. HomePort's `HomePortDb` and Rigging's `RiggingDb` each add the interface and one line.

The library's code keeps using EF Core LINQ as it does now, so the 49 files change a type name, not their logic. A
repository layer would mean rewriting them, which this design avoids.

**Each app owns its tables and its migrations.** The library ships no migrations, because EF Core migrations belong to
one `DbContext` and each app's database also holds its own tables. When a library release changes the model, its
release notes list the change and the app adds a migration in the same pin-bump PR. A test in each app fails if the
model and the app's last migration disagree (`has-pending-model-changes`).

HomePort's users table also holds columns that only HomePort uses (Organizr and donor fields, for example). They stay
exactly where they are, as EF Core shadow properties configured by HomePort, so the table doesn't change. Other
HomePort tables that point at `Users` keep their foreign keys.

### Options and settings

- **Fixed options** at startup: `services.AddOwnWatersIdentity(o => ...)`. The app sets its name, the cookie name
  and scheme, the path base, callback paths, which sign-in methods it offers, and the names of its group levels.
  HomePort passes today's values (`homeport_session` and its `__Host-` form over https), so cookies stay valid.
- **Saved settings** (the sign-in page options, providers, LDAP, remember-me length, lockout, profile pictures):
  `IIdentitySettingsStore`, read and written by section name. HomePort's adapter uses its `SettingsStore` with the
  same section names and JSON, so nothing is re-entered. Fields only HomePort knows (the Organizr cookie options sit in
  the sign-in section today) are kept on every write, never dropped.
- **Secrets** (client secrets, certificates, LDAP bind passwords): `IIdentitySecretStore`. HomePort's adapter is its
  `SecretStore`. Rigging's is its own encrypted store. The library never logs or returns a secret.
- **Data Protection** stays the app's. The library never sets an application name or a key ring, so HomePort's
  existing cookies, links and tickets still decrypt.

### Audit and alerts

`IIdentityAudit.RecordAsync(entry)` with the action names HomePort writes today. HomePort's adapter writes the same
`AuditEntry` rows, so its audit page, filters, CSV export and security alerts see no difference. Rigging maps them into
its own audit log.

### Hooks

HomePort's `SignInHooks` becomes the library's hook point: after sign-in, after sign-out, on a new device, on a level
change, and on a session ending. HomePort uses it for the gate cookie, Dock, new-device alerts and Organizr cookies.
Rigging uses it for its own needs. Mail (recovery, invites, confirm registration) goes through `IAccountMail`, which
each app sends with its own mail settings.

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
  framing, and Confirm it's you opens in a new tab (HomePort #299), as today. `dock_standalone=1` and framing stay in
  the apps.
- **C8 Rigging sign-in** is replaced in practice: after Rigging switches, its design doc points here, and the C8 row
  says so.
- **C15 design tokens.** `OwnWaters.UI` implements tokens v1 from HomePort's `tokens.md`. HomePort still owns C15. When
  v1.1 is published (D5), the library takes it in a release.
- **C27** is this library. Changes to its public API or to what a person sees go through the same review as any
  cross-app contract.

## 5. Migration

### Order

HomePort's sign-in and user code is changing right now: Confirm it's you in a new tab (#299), "Link my account", the
Organizr import (#289, #295) and, biggest of all, users and groups from SHIP, whose later parts change sign-in,
two-factor, read-only profile fields and the `Users` table and add four tables. The extraction is designed for the code
as it will be. To avoid copying a moving target:

1. Library projects, CI and the UI pieces go first. They don't touch the sign-in code.
2. The entities and storage seam wait until HomePort's SHIP-mode migration (the new `Users` column and four tables) has
   merged, so the library's mapping includes them from the start.
3. Each later step copies one area from HomePort `main` at a named commit. While that area's switch PR is open in
   HomePort, fixes to that area land in the library first and HomePort takes them with the switch. The freeze is per
   area and short.

### Library releases

| Tag | Contents | HomePort switch |
| --- | --- | --- |
| `lib-v0.1.0` | `OwnWaters.UI`: theme, tokens, status chip, theme choice, sign-in layout, controls | Swap its copies for the library's. Screenshots before and after must match |
| `lib-v0.2.0` | Entities, mapping, `IIdentityDb`, settings, secrets and audit seams | Implement the seams. The model check must show no pending changes, so no migration |
| `lib-v0.3.0` | Local sign-in, passwords, two-factor, sessions, remember-me, lockout, Confirm it's you, recovery | Delete its copies, reference the library |
| `lib-v0.4.0` | Single sign-on (SHIP, Entra, others, linking, back-channel logout) and LDAP, directory groups and photos, the C24 feed client | Same |
| `lib-v0.5.0` | `OwnWaters.Identity.UI` pages | Same, with screenshot checks |
| `lib-v1.0.0` | API frozen | Rigging starts |

### HomePort: no behaviour change, nothing lost

- **Database.** HomePort keeps owning its database and all its migrations. The library maps the tables HomePort
  already has, with the same names, types, keys and indexes, so the switch adds no migration and moves no data. Users,
  password hashes (including imported Organizr bcrypt hashes and their rehash at the next sign-in), two-factor
  secrets and recovery codes, external links, sessions and remember-me all stay in the same rows. The Organizr API
  keeps reading the same tables through the library's services.
- **Proof in each switch PR.** HomePort's whole test suite passes. A new upgrade test opens a database made by the
  HomePort release before the switch (made-up data: a local account, an imported bcrypt hash, two-factor on, a SHIP
  link, a remembered session) and checks that each person signs in the same way and the session is still valid.
- **Cookies and claims.** Cookie names, the cookie scheme, claim type strings and the Data Protection key ring stay the
  same, so nobody is signed out by the upgrade.
- **Going back.** The schema doesn't change, so reverting a switch PR loses nothing.

### Rigging, after `lib-v1.0.0`

Rigging's tables are different today (`Admins`, `AdminSessions`, `AdminLinks`, `RevokedIdentities`) and only admins
can sign in. Its switch:

1. One migration adds the library's tables to `RiggingDb`. Rigging's `Settings`, `Audit` and `ApiTokens` don't clash.
2. A one-time startup step copies each admin into `Users` at the Admin level and each link into `ExternalLogins`.
   Rigging's password hashes use its own PBKDF2 format, so the library gets an optional extra hash format (the same
   pattern as bcrypt: verify, then rehash at the next sign-in). Rigging's two-factor secrets are protected with its
   own keys, so the step unprotects each one and stores it in the library's form. It runs in code, not SQL, because it
   needs those keys.
3. The old tables stay for one release, untouched, so going back is possible. A later release drops them.
4. Its provider registrations keep working: callback and back-channel paths come from options, so Rigging keeps the
   redirect addresses already registered at SHIP and Entra.
5. API tokens stay Rigging's. Each one's owner id is remapped to the new user id in the same step.

### Open questions where an app would change behaviour

For the Rigging chat:

1. **Who may sign in.** Rigging only knows admins. The library has HomePort's levels (Admin, Co-Admin, Super User,
   Power User, User, Guest). Proposed: Rigging lets only Admin in at first, and anyone else gets "This account can't
   use Rigging". Should Co-Admin get in too?
2. **Authorization freshness.** Rigging's C8 design has a deadline per external admin (`AuthorizedUntil`, a bounded
   grace on outages, `DeauthorizedAt`). HomePort rechecks providers differently. Is HomePort's recheck strict enough for
   C8? If not, Rigging's rules come into the library as an option, off for HomePort.
3. **First enrollment.** Rigging approves new admins from the command line (`admin approve`). HomePort has invites and
   registration. Keep Rigging's command as a Rigging-only step on top of the library?
4. **Sessions at the switch.** Copying Rigging's sessions is possible but fiddly. Proposed: Rigging admins sign in once
   after the upgrade, said in the release notes. Is that acceptable?
5. **OIDC handler.** Rigging uses ASP.NET's OpenID Connect handler. HomePort uses its own flow, which is what moves.
   Rigging's behaviour should stay the same, but its tests must prove it.
6. **Revoked identities.** Rigging refuses identities it revoked (`RevokedIdentities`). HomePort has no table for it.
   Bring it into the library, or keep it in Rigging through the sign-in hook?

For the HomePort chat:

7. **Nothing should change for people.** If a Rigging rule comes into the library (questions 2 and 6), it stays off for
   HomePort unless the HomePort chat asks for it.
8. **Where tokens live.** Should C15's `tokens.md` move to this repo next to the code that implements it, with HomePort
   and SHIP linking to it? It stays HomePort's for now.

## 6. Security fixes and releases

A fix in the library must reach both apps the same day.

1. **Fix.** The OwnWaters chat opens a fix PR here. If it's a vulnerability that isn't public yet, the fix is made in a
   GitHub private security advisory for this repo instead, so the public repo shows nothing until the release.
2. **Review and merge.** A separate local reviewer reviews it and merges, as for every PR. A fix that changes nothing
   a person sees needs no suite sign-off first. The Suite chat is told when it merges.
3. **Release.** The OwnWaters chat tags `lib-vX.Y.Z` on the merge commit at once and moves the `lib-release` branch to
   that tag.
4. **Pin bumps.** Each app's `.gitmodules` follows `lib-release`, and Dependabot (`gitsubmodule`, daily) opens the bump
   PR in both apps. For a security fix the OwnWaters chat doesn't wait for Dependabot: it messages the HomePort and
   Rigging chats, and each opens its own bump PR within the hour, with a new migration if the release notes ask for one.
5. **Merge and deploy.** Each app's reviewer merges once CI passes, and each app deploys as it does for any merge.
6. **Publish** the advisory once both apps are deployed.

Target: under a day from fix to both apps running it. Each app should show the library tag it was built with next to its own version.

## 7. Building in the apps

The submodule sits at `external/OwnWaters` in each app, pinned to a tag's commit.

- **Clone and local builds.** `git clone --recurse-submodules`, or `git submodule update --init` after a plain clone.
  A build target in each app fails with that exact command if `external/OwnWaters/src` is missing, instead of a
  confusing compile error.
- **CI.** Every job that builds uses `actions/checkout@v7` with `submodules: true`. The repo is public, so no token is
  needed. HomePort's docs-only skip must treat a change to `external/OwnWaters` (the pointer) as a code change.
- **Docker.** The build context stays the repo root, which after the checkout above already holds the submodule's
  files. The Dockerfile copies the library's `Directory.Build.props`, `Directory.Packages.props`, `global.json` and each
  project's `.csproj` and `packages.lock.json` before `dotnet restore`, so the restore layer stays cached, then copies
  `external/OwnWaters/src/`. `.dockerignore` adds `external/OwnWaters/docs/`, `external/OwnWaters/todo/`,
  `external/OwnWaters/tests/` and `**/.git`. A local `docker build` needs the submodule checked out too, and the build
  target above stops it early if it isn't.
- **Which library commit.** The pointer in the app's repo is the only source. The Dockerfile passes the library's
  commit as a build argument next to `VCS_REF`, so the image records both.
- **MSBuild files.** Library projects pick up the library's own `Directory.Build.props` and `Directory.Packages.props`,
  not the app's, because MSBuild uses the nearest one. That keeps the library building the same in either app.

## 8. Risks

| Risk | What we do |
| --- | --- |
| HomePort's SHIP-mode work changes the same code during extraction | Wait for its migration before step 2; freeze one area at a time; fixes go to the library first while a switch PR is open |
| A mapping difference quietly changes HomePort's schema | Model check with no pending changes in every switch PR; HomePort's migration snapshot must not change |
| People signed out at upgrade | Same cookie names, scheme, claim strings and key ring; the upgrade test checks a remembered session |
| A settings write drops HomePort-only fields | The settings seam keeps fields it doesn't know; a test saves through the library and reads the Organizr fields back |
| The public API grows large because `internal` became `public` | Only what an app calls is public; the rest stays internal with tests in the library |
| Apps fall behind on fixes | `lib-release` branch, daily Dependabot bumps, and the same-day flow in section 6 |
| Package version clashes between library and app | Same versions pinned; apps never go behind the library; Dependabot in all three |
| A missing submodule breaks a build in a confusing way | Build target with the exact fix |
| Rigging's stricter rules get lost | Open questions 2, 3 and 6 are answered before Rigging switches |
| A real name or address slips into this public repo with copied code | Private-names check in CI on `src/` and `tests/` |
| Two copies of the tokens drift | `OwnWaters.UI` is the one implementation; open question 8 |

## 9. Build time

My own working time for Phase 2, not counting builds, test runs and review rounds: about 3 hours over six PRs
(scaffolding and CI 20 minutes, UI 25, storage seams 35, local sign-in 40, single sign-on and LDAP 40, pages 20).
