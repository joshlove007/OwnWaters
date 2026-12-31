# Cross-app contract registry

Updated 2026-12-30. Each contract is written in its owner's repo; this page is the index. The Dock protocol lives in
[OwnWaters-Dock](https://github.com/joshlove007/OwnWaters-Dock).

Status: **Live** (shipped and in use), **Merged** (agreed and in a repo, being built or adopted), **Draft** (a PR or a
design in review), **Plan** (not written as a contract yet).

Changes to a cross-app contract are reviewed by the apps it affects, then signed off at suite level before they merge.

| # | Contract | Owner | Version | Doc | Users | Status |
|---|---|---|---|---|---|---|
| C1 | **Dock protocol** (UI embedding, pairing, per-host full-app framing, a host tab hint, `admin.group` and manage links) | HomePort (content owner) | Wire 1; **1.4.0** merged ([#5](https://github.com/joshlove007/OwnWaters-Dock/pull/5) for 1.3.0, [#6](https://github.com/joshlove007/OwnWaters-Dock/pull/6) for 1.4.0) | [OwnWaters-Dock](https://github.com/joshlove007/OwnWaters-Dock) (protocol.md, schema, example) | HomePort host; SHIP app; Rigging app | Merged; hosts and apps adopt 1.3/1.4 separately. 1.3.0 adds per-host full-app framing, optional host tab links, secret-free reported paths and the `dock_standalone=1` escape; 1.4.0 adds `admin.group` and manifest `manage` links. Pairing approval stays top-level; third-party sign-in stays top-level only if the provider refuses framing. Implementations are separate from spec revision |
| C2 | **HomePort admin API** `/api/admin/v1` (gate, tabs, categories, groups, plans, scopes, owner/ownerRef, agent and service tokens) | HomePort | v1 | HomePort `docs/admin-api.md`, OpenAPI at `/openapi/v1.json` | Rigging; scripts and AI agents | Live |
| C3 | **Agent plans** (propose, human approval, all-or-nothing apply, risk levels) | HomePort | part of C2 | HomePort `docs/admin-api.md` | Rigging; agents | Live; explicitly trusted Rigging writes are the opt-in exception in C23 |
| C4 | **Gate import format** | HomePort | `homeport-gate/1.1` | HomePort `docs/gate.md` "Importing gate rules" | Rigging importers (output format) | Live |
| C5 | **Logbook events** (signed CloudEvents into HomePort, pairing, rotation, heartbeat, `delivered: "source"` for alerts the sender already delivered) | HomePort (intake); every app sends | 1.0 | HomePort `docs/logbook-events.md` and `docs/vectors/` ([HomePort #184](https://github.com/joshlove007/HomePort/pull/184)). A per-source rotatable signing key (HomePort holds only the public key), the event `id` as the idempotency key, names and ids only, never secrets or recovery data | Rigging first, then SHIP (needs a `ship` token owner scope in HomePort) | Signed off, merging |
| C6 | **Rigging as a Logbook source** (its event types, redaction, outbox, fallback) | Rigging | 1 | Rigging `docs/design-events.md` ([Rigging #39](https://github.com/joshlove007/Rigging/pull/39)) | HomePort | Signed off; merges after C5 |
| C7 | **Rigging v1 "Rig this app"** (three-phase plan, HomePort steps, Unrig, step-aside conditions) | Rigging | 1 | Rigging `docs/design-v1.md` ([Rigging #38](https://github.com/joshlove007/Rigging/pull/38)) | HomePort | Draft, merging after review |
| C8 | **Rigging sign-in** (Entra now, SHIP later, optional LDAP, local break-glass admin) | Rigging | 1 | Rigging `docs/design-signin.md` | SHIP (consumes C10) | Merged; being built |
| C9 | **SHIP integration contract** (public paths, health, metrics, docking) | SHIP | contract v2 | SHIP `docs/integration-contract.md` | HomePort | Live |
| C10 | **Suite sign-in profile and vectors** (claims, `acr`/`amr`, `prompt=none` errors and renewal) | SHIP; moves to this repo with history (SHIP leaves a link) | 1.1 merged; **1.2** merged (`amr` includes `mfa` when SHIP's second factor was used, or Microsoft's when SHIP's `TrustEntraMfa` is on, `auth_time` in every ID token, `prompt=login`/`max_age=0` force a new sign-in, filtered groups) | SHIP `docs/suite/sign-in-profile.md`, `docs/suite/sign-in-vectors.json`; 1.2 from [SHIP #395](https://github.com/joshlove007/SHIP/pull/395) | Rigging (pins a version); HomePort (before "Sign in with SHIP") | 1.1 and 1.2 Merged (1.2 ships in SHIP 1.5.5) |
| C11 | **SHIP OIDC provider** (`sub` = directory object id, groups filtered per client, `ship_pwd_expires_at`, `ship_recovery_ready`, `ship_mfa_enrolled`, back-channel logout) | SHIP | live core; amended for C10 1.2 | SHIP `docs/oidc-provider.md`; amendment from [SHIP #395](https://github.com/joshlove007/SHIP/pull/395) | HomePort, Rigging, third-party apps | Live (sign-in, userinfo, sign-out); 1.2 amendment Merged (SHIP 1.5.5); back-channel logout Draft |
| C12 | **SHIP Dock surfaces and status** (`account.profile`, `account.security`, `admin.user`; status reads) | SHIP, inside C1 | Dock 1.1.0 §8.3, §8.4 | C1 | HomePort | HomePort side merged; SHIP side after SHIP 1.2 |
| C13 | **Plan approval tokens** (RFC 9396 `authorization_details` bound to a plan hash) | SHIP | plan | Not published yet | Rigging, HomePort | Plan; opt-in, after suite v1 |
| C14 | **Sign-in client registration by plan** (sealed secret or `private_key_jwt`) | SHIP | plan | Not published yet | Rigging | Plan; after suite v1 (until then a SHIP admin registers clients by hand) |
| C15 | **Design tokens** | HomePort | v1 (v1.1 pending) | HomePort `docs/branding/tokens.md`; identical copy in SHIP; Rigging links to HomePort's | All three | Live v1 |
| C16 | **Forward auth for any proxy** (`/auth/check`, and the Organizr-compatible `/api/v2/auth/<group>`) | HomePort | v1 | HomePort `docs/forward-auth.md`; a matrix of what works over forward auth versus only with HomePort as the proxy is coming in `docs/gate.md` | Any proxy Rigging wires (Traefik, Caddy, NPM, nginx) | Live; matrix planned |
| C17 | **Jellyfin SSO hand-off** | HomePort | plugin 1.1.1.0 | HomePort `docs/gate.md`, `docs/sso.md`; repo [jellyfin-plugin-homeport-sso](https://github.com/joshlove007/jellyfin-plugin-homeport-sso) | Jellyfin plugin | Live |
| C18 | **Rigging API and MCP** `/api/v1`, `/mcp` | Rigging | v0 (read-only) | Rigging `docs/api.md` | Agents; HomePort later | Live v0. Status call contract merged, not built yet: a read-only `GET /api/v1/status/apps` (running, stopped on purpose, exited, unknown; `generatedAt`, ETag) with a `status:read` token Rigging hands HomePort on connect, in Rigging `docs/api.md` ([Rigging #121](https://github.com/joshlove007/Rigging/pull/121)). It needs a HomePort call to receive that credential (C7, [HomePort #276](https://github.com/joshlove007/HomePort/issues/276) §8) |
| C19 | **Recipe format** (`x-rigging`, schema 2: signed, digest-pinned, at most three questions, secrets generated on the host) | Rigging | 2 | Rigging `docs/design-library.md` ([Rigging #50](https://github.com/joshlove007/Rigging/pull/50)); catalog in [OwnWaters-Library](https://github.com/joshlove007/OwnWaters-Library) | Recipe authors | Draft, signed off |
| C20 | **Adapters**: container managers (declared capabilities), importers, proxies, third-party gates, DNS, certificates, network gear | Rigging | none yet | Rigging issues [#43](https://github.com/joshlove007/Rigging/issues/43), [#44](https://github.com/joshlove007/Rigging/issues/44), [#49](https://github.com/joshlove007/Rigging/issues/49) | Arcane first | Plan |
| C21 | **Container manager reading path** (Rigging reads Docker itself; the manager only as a delegated adapter; HomePort reads Rigging, never the manager) | Suite (rule) | n/a | [ownership.md](ownership.md) | Rigging, HomePort | Decided |
| C22 | **Portal mode** (`portal.mode`: full or front door), set at first run or through the setup API | HomePort | plan | HomePort docs, when built | Rigging bootstrap | Plan |
| C23 | **Trusted Rigging writes** (apply without approval) | HomePort | v1; [HomePort #254](https://github.com/joshlove007/HomePort/pull/254) | HomePort `docs/admin-api.md#apply-without-approval` | Rigging service token | Merged (d63fc78); suite sign-off given 2026-12-29; image published, not yet deployed when reported |
| C24 | **SHIP directory feed** (read-only users and groups keyed by objectGUID, group members including primary-group members as at sign-in, opaque change cursor, tombstones, full-resync signal, same per-client group filter as C11). Auth: the consumer's own confidential SHIP OIDC client, `client_credentials`, scope `ship.directory.read`, off by default and enabled per client in SHIP's UI | SHIP | 1 | SHIP `docs/directory-feed.md` ([SHIP #397](https://github.com/joshlove007/SHIP/pull/397)) | HomePort ("users and groups from SHIP" mode) | Merged (SHIP #397); implementation in SHIP #404 to #406, shipping in SHIP 1.5.4; suite sign-off given |
| C25 | **Health split** (Rigging reads HomePort's `GET /api/admin/v1/gate/health`, scope `gate:read`: `gateOn` and per app `id`, `host`, `pathPrefix`, `enabled`, `maintenance`, `health{status, statusCode, problem, checked, served}`; HomePort checks once a minute with a 5 s limit and any HTTP answer is up. Rigging runs its own `probe.http` only when HomePort isn't connected or doesn't list the app: LAN addresses and published ports, no redirects, no credentials or cookies, status code only. HomePort connected but silent shows the last check time with a dash for the state (the glossary's word; Rigging's doc still says "unknown" until it is updated), never a switch to Rigging's probe) | HomePort (endpoint); Rigging (fallback probe) | 1 | HomePort `docs/admin-api.md`; Rigging `docs/contract-health.md` ([Rigging #107](https://github.com/joshlove007/Rigging/pull/107)) | Rigging | HomePort side Live; Rigging fallback Plan; suite sign-off given 2026-12-30; follows [ownership.md](ownership.md) "Per-route HTTP health" |
| C26 | **Certificates through HomePort's API** (HomePort creates and keeps the private key and returns a CSR from `POST /api/admin/v1/certificates/requests`; Rigging issues it by DNS-01 and `PUT`s the public chain back; HomePort checks key, names, dates and size, switches without a restart and keeps the last good certificate; `GET` returns status. Scopes `certificates:write` and `certificates:read`. Other proxies use one Rigging adapter interface with two kinds: CSR, where the target keeps its key, and key-upload, where the key is made on the agent and kept in its encrypted store, never on the control plane. Rigging alerts on expiry; HomePort keeps its own expiry warning only for certificates Rigging doesn't supply. No keys in logs, plans or backups. DNS-01 wildcard first) | HomePort (API); Rigging (issuer and adapters, C20) | 1 (draft) | Rigging `docs/contract-certificates.md` ([Rigging #107](https://github.com/joshlove007/Rigging/pull/107)); HomePort `docs/admin-api.md` when built; [HomePort #261](https://github.com/joshlove007/HomePort/issues/261), [Rigging #93](https://github.com/joshlove007/Rigging/issues/93) stage 2 | Rigging; other proxies through adapters | Plan; HomePort agreed and Suite signed off on Rigging #107; Josh approved the design on 2026-12-30 (reported by HomePort); HomePort's side is stage 2 of [HomePort #276](https://github.com/joshlove007/HomePort/issues/276), which waits for Josh's go-ahead |

### C23: trusted Rigging writes

- Off by default. The token must be a Rigging **service** token (`ownerScope: rigging`) with `config:plan` or
  `config:apply`. Its own Admin enables it on **Admin > API tokens**, after HomePort's "confirming it's them" check ([docs/sso.md](https://github.com/joshlove007/HomePort/blob/main/docs/sso.md#confirming-sensitive-actions): a second factor by default, which an Admin can relax); any Admin can
  disable it. Restore clears it. The token resource reports `trustedSince`.
- Direct writes are limited to Rigging-owned tabs and categories (no `config:apply` required for these routes) and
  gate apps/imports (`gate:write` still required), including High-risk changes to those owned items. Other scopes
  and the ordinary owner check remain in force.
- The token still cannot change gate-wide settings or import LAN networks, apps that receive HomePort's cookie or
  use a local backend, hosts on the forward-auth list, Jellyfin's sign-on host, hosts with a Dock pairing, or a host
  a templated tab address could open. It also cannot restore a Dock pairing, show a tab with an active pairing to
  more people, or change tab/category order, homepage or announcements. Without `config:apply`, it cannot set a
  tab address with variables, show a variable-address tab to more people, switch off a tab's Dock pairing (including
  turning that tab off), or delete a category holding tabs that aren't Rigging's. New or changed hostnames must be
  within a configured HomePort domain and not an additional HomePort host or a host another owner's tab could open.
  These paths still need approval (`auth.scope` or `auth.high-risk`), or fail the owner check (`owner.not-yours`).
  The docs warn that forward-auth names must be listed to protect them.
- HomePort also refuses loopback and link-local backends at connection time unless the app explicitly allows a
  local backend.
- Every trusted write is audited as `apitoken.trusted-apply` and raises the `trusted-change` security alert. Rigging
  can try a direct call and fall back to a plan when refused. No new scope; existing tokens and plans are unchanged.

## Drift and conflicts

| # | What | Where | State |
|---|---|---|---|
| D1 | The Logbook intake was written as Rigging-only, but SHIP and later apps need it too | C5, C6 | **Fixed:** HomePort owns the generic C5; Rigging's is C6 |
| D2 | HomePort's docking guide said a docked app never takes a password inside HomePort, and that gated apps can't be docked | C1 vs HomePort docs | **Fixed** in the Dock 1.2.0 PR |
| D3 | Rigging couldn't be docked while behind HomePort's gate, against the "one product when docked" rule | C1, C7 | **Fixed:** Dock 1.2.0 gated docking |
| D4 | Released SHIP builds speak Dock 1.0.x; SHIP's repo implements 1.1.0 while 1.2.2 is merged and 1.3.0 is draft. Nothing in 1.2.0 is required of SHIP, which isn't gated | C1 | Tracked: SHIP 1.2 |
| D5 | Design tokens v1.1 (HomePort) not yet published; SHIP's copy stays at v1 until then | C15 | Open |
| D6 | HomePort doesn't consume the suite sign-in profile and vectors yet | C10 | Open, HomePort (before "Sign in with SHIP") |
| D7 | Earlier planning had Rigging plans approved at SHIP with a plan-bound token; v1 uses host approval plus HomePort's own approval, with SHIP as a later opt-in | C7, C13 | **Fixed** in vision v2 |
| D8 | Earlier planning put DSM and NPM importers in HomePort | C4, C20 | **Fixed:** Rigging only |
| D9 | Claim name `ship_password_expires_at` vs `ship_pwd_expires_at`; mismatched numbering of SHIP's back-channel logout step | C10, C11 | Fixed |
| D10 | The Dock spec lives in HomePort and is copied into SHIP; Rigging would be a third copy | C1 | **Fixed:** moved to OwnWaters-Dock; the copies are being replaced by links |
| D11 | Rigging's Dock sections are admin-only, and with gated docking HomePort's gate rule also applies; the two must agree on who sees them | C1 1.2.0, C7 | Checked in the 1.2.0 review |
