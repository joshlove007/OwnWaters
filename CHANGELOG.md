# Changelog

The shared library's releases (`src/`, tagged `lib-vX.Y.Z`). See [the design](docs/design-common-library.md) for
what each release is for.

## 0.3.1

Confirm it's you, ready for apps to adopt. No schema change.

- The library enforces which ways count for linking and new codes. `ConfirmFor.LinkSignIn` and
  `ConfirmFor.NewRecoveryCodes` (purposes `link-sign-in` and `recovery-codes`) never take a recovery code, whatever
  need the app passes in its `ConfirmTrust`: `ConfirmMethods` doesn't offer one or pass one, and the gate and
  `ConfirmChange` don't count a fresh confirm given with one. `ConfirmTrust.Counts(ConfirmFor, string?)` and
  `ConfirmFor.RecoveryCodeCounts` expose the rule. Other purposes are unchanged. Both still always confirm again, as
  own-account changes do.
- `ConfirmSetting.StrongerOf` keeps the fields the library doesn't know from both inputs. Where both have a field,
  this install's value stays, and the app decides the stronger of its own fields.
- Adoption notes in the design: copy the library's `Directory.Build.targets` in the Docker build, and include the
  library's namespace in a restore check that scans for settings classes.

## 0.3.0

"Confirm it's you" (docs/suite/confirm-its-you.md) in `OwnWaters.Identity.Confirm`, copied from HomePort at 03d3d4bf
(#362 and #355), in the formats HomePort stores today. No schema change.

- The setting: `ConfirmSetting` (On every N hours, 1 to 24, default 8, or Off), the app's `ConfirmGroups` with a
  `ConfirmChoice` each (Follow the setting, Every time, Don't ask), and `ConfirmSettingChanges` (tokens can't change
  it, a weaker change asks once and is audited as `stepup.weaken`, an import keeps the stronger choice and says so).
  Fields the library doesn't know in the stored section are kept.
  `ConfirmWords` has the standard's words.
- The gate: `ConfirmGate.Check` says Pass, Ask or SessionEnded for a group, a session and the clock. The window
  (`ConfirmWindow`) starts at a confirm, is bound to the account's stamp and level, and never outlives the session. At
  sign-in only the app's own factor, or a provider with `mfa` in `amr` (from `auth_time`), starts it. What counts is
  the app's `ConfirmTrust` (HomePort's rules, failing closed). `ConfirmFresh` is the confirm just given, bound to its
  person, session, purpose and group (`ConfirmFor`), and `ConfirmChange` holds it for a retry after a refused change,
  as HomePort does. Own-account changes (linking a sign-in, new recovery codes, or any purpose the library doesn't
  know) always confirm again and need no recovery code. The Dock 1.6 framed rules come in as `ConfirmFrame`. The stored value always fits its column: a
  long provider id is stored as a short hash.
- The ways to confirm: `IConfirmMethod`, which the app provides for its own factor, its password and its provider
  sign-in, and `ConfirmMethods`, which offers them in the standard's order, offers only ways that count for the
  action's need, and checks only a way on offer. With their own factor, a person confirms at a provider only with a
  second step the app trusts. With nothing else, a sign-in in the last 10 minutes counts at the top level only. `ProviderConfirm.Accepts` checks `sub`
  and `auth_time`, and refuses one more than 60 seconds ahead. `RecoveryCodes` and `RecoveryCodeMethod`: ten codes, stored hashed, each used once.
- Not in this release: the dialog (`OwnWaters.Identity.UI`). HomePort's `ConfirmBox` is built on its own
  `SignInProof`, admin errors and provider-window script, so it isn't cleanly separable yet. It comes with the pages
  in a later release, and HomePort keeps its own until then.

## 0.2.0

- `OwnWaters.Identity`, part 1: the account entities (`User`, `Group`, `GroupLevels`, `Session`, `ExternalLogin`,
  `UserIdentifier`, `DirectoryIdentity`, `AccountToken`, `Invite`, `KnownDevice`) and their mapping
  (`ApplyOwnWatersIdentity`, `ApplyOwnWatersConventions`), with HomePort's tables exactly. `IIdentityDb`, the save
  helpers that keep `UserIdentifiers` in step (`OwnWatersIdentityDb`), the startup check and identifier fill
  (`IdentityStartup`) and the account lookups (`AccountLookup`). The public API is listed in `PublicAPI.*.txt`.
- `OwnWaters.Identity`, part 2: ending access at once. `AccessGeneration` (the in-process number and its EF Core
  interceptor), `AccessChangeHooks` (`AccessChanged`, waiting for the commit, and `OnCommit`) and
  `IAccessGenerationStore` for a command line's shared stamp. The startup check also looks for the interceptor.
  `OwnWaters.Testing.BulkUpdateScan` reads C# syntax, `#if` branches included, and fails closed. Bulk writes to
  entities the app lists as harmless (`BulkWriteTables`, resolved by the compiler, so aliases can't fool it) pass, and
  `BulkWriteTables.HarmlessProblems` refuses a harmless entity that cascades into, shares a table with, or shares a
  hierarchy with one that isn't; every other
  `ExecuteUpdate` and `ExecuteDelete`, and all
  `ExecuteSql`, `ExecuteNonQuery`, `ExecuteScalar`, `ExecuteReader`, `FromSql` and `SqlQuery` calls (and their
  variants), need a reachable `AccessChanged(...)`
  statement after them in the same block, or a `// access-checked: <reason>` comment. The startup check also proves
  the context keeps one `AccessHooks`. An `ExecuteUpdate` through a navigation counts as a write to that entity, and `.razor` and
  `.cshtml` files are read as text, failing closed.

- `OwnWaters.Identity`, part 3: the seams each app provides. `IIdentitySettingsStore` with `IdentitySettings`
  (keeps fields the library doesn't know, saves only at the version read), `IIdentitySecretStore` with
  `IdentitySecrets` (the mask, and pasted keys trimmed, as HomePort #336), `IdentityProtectionNames` (every purpose
  string and secret name, HomePort's today in `IdentityProtectionNames.HomePort`), `ISessionCookieNames` with
  `HostOnlySessionCookieNames`, `IIdentityAudit`, `HostNames` (from HomePort, with #337 and #345),
  `AddOwnWatersIdentity`, `IdentityServices.CheckSeams` and `IdentityStartup.ClearReservedEmailsAsync`.
  `IdentityStartup.CheckAsync` now compares the app's model with what `ApplyOwnWatersIdentity()` declares, so
  entities mapped without it (no unique NOCASE sign-in names, no cascades, no default groups) stop the app. It also
  compares column types, value converters, concurrency tokens and value generation, and refuses query filters on
  library entities.
  `AddOwnWatersIdentity` registers a hosted service that runs `CheckSeams` and `CheckAsync` when the host starts and
  stops it on failure, and the fill too with `FillIdentifiersAtStart`. `IIdentitySecretStore.ResolveAsync` and
  `IdentitySecrets.ResolveAsync` for `file:` secrets (only under `SecretFileRules` roots, `/run/secrets` by default,
  never in the data folder `AddOwnWatersIdentity` now requires; bad roots are dropped and reported in
  `IdentityStartupReport`, or stop the host with `OnBadRoot = Stop`), `IdentitySettings.GetCheckedAsync`, and a field stored twice
  keeps its last value on save. `IIdentityDb` is now a required seam. Known limit: a version made from `Updated`
  doesn't promise a new one on every write.

## 0.1.1

- `DropZone` takes several files at once with `Multiple`. `OnChange` then gets them all, and only when there is at
  least one. With `Multiple` off it works as before.
- `OwnWatersTheme` puts menus, lists and calendars over the app bar (popover z-index 1310), so the header can't cover
  them near the top of a small screen.
- The sign-in frame's CSS adds the page title style, phone sizes (480px and narrower) and no transitions when the
  visitor asks for reduced motion.
- An empty `Directory.Build.targets` at the root, so an app's own targets file doesn't reach the library's projects
  when it is a submodule.
- ICU is on (`InvariantGlobalization` off), as in HomePort.

## 0.1.0

- `OwnWaters.UI`: the token theme and `ownwaters.css`, the status chip, System / Light / Dark with the browser colour,
  the sign-in frame, the empty state and the drop zone.
- The shared design tokens (C15) move to `docs/branding/tokens.md`.
