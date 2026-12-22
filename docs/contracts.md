# Cross-app contract registry

Checked 2026-12-22 against HomePort `main` 2fc4744, SHIP `main` 7fcf7d5 and Rigging `main` 477cd3a. Each contract is
written in its owner's repo; this page is the index. The Dock protocol moves to
[ownwaters-dock](https://github.com/joshlove007/ownwaters-dock).

Status: **Live** (shipped and in use), **Merged** (in a repo, not fully used yet), **Draft** (a PR or a design),
**Plan** (not written as a contract yet).

| # | Contract | Owner | Version | Doc | Users | Status |
|---|---|---|---|---|---|---|
| C1 | **Dock protocol** (UI embedding: handshake, sections, theme, search, badges, surfaces, status reads, pairing) | HomePort for now, then [ownwaters-dock](https://github.com/joshlove007/ownwaters-dock) | Wire 1, revision **1.1.0**; **1.2.0** (gated docking) drafting | HomePort `docs/dock/` (protocol.md, schema, example); byte-identical copy in SHIP `docs/dock/` | HomePort host; SHIP app; Rigging app (from 1.2.0) | 1.1.0 merged in both repos; released builds speak 1.0.1 |
| C2 | **HomePort admin API** `/api/admin/v1` (gate, tabs, categories, groups, plans, scopes, owner/ownerRef, agent and service tokens) | HomePort | v1 (#139, #142, #156, #164, #169, #173) | HomePort `docs/admin-api.md`, OpenAPI at `/openapi/v1.json` | Rigging; scripts and AI agents | Live; #171 to #173 (HP-1 `gate.app.delete`, HP-2 `clientRef`, HP-6 `identityHeaders`) merged |
| C3 | **Agent plans** (propose, human approval, all-or-nothing apply, risk levels) | HomePort | part of C2 | HomePort `docs/admin-api.md` | Rigging; agents | Live |
| C4 | **Gate import format** | HomePort | `homeport-gate/1.1` | HomePort `docs/gate.md` "Importing gate rules" | Rigging importers (output format) | Live |
| C5 | **Logbook events** (signed CloudEvents into HomePort, pairing, rotation, heartbeat, `delivered: "source"` for alerts the sender already delivered) | HomePort (intake); every app sends | 1.0 | HomePort `docs/logbook-events.md` and `docs/vectors/` (PR #184, draft). A per-source rotatable signing key (HomePort holds only the public key), the event `id` as the idempotency key, names and ids only, never secrets or recovery data | Rigging first (#39), then SHIP (needs a `ship` token owner scope in HomePort) | Draft, in review |
| C6 | **Rigging as a Logbook source** (its event types, redaction, outbox, fallback) | Rigging | v1 | Rigging `docs/design-events.md` (PR #39) | HomePort | Draft, in review |
| C7 | **Rigging v1 "Wire this app"** (three-phase plan, HomePort steps, Unwire, step-aside conditions) | Rigging | v1 rev 5 | Rigging `docs/design-v1.md` (PR #38) | HomePort (HP-1 to HP-6) | Draft, in review |
| C8 | **Rigging sign-in** (Entra now, SHIP later, LDAP, break-glass) | Rigging | draft | Rigging `docs/design-signin.md` (PR #40) | SHIP (consumes C10) | Draft, in revision |
| C9 | **SHIP integration contract** (public paths, health, metrics, docking) | SHIP | contract v2 | SHIP `docs/integration-contract.md` | HomePort | Live |
| C10 | **Suite sign-in profile and vectors** (claims, `acr`/`amr`, `prompt=none` errors, §2.7 renewal) | SHIP; moves to the `ownwaters` repo with history (SHIP leaves a link) | 1.1 | SHIP `docs/suite/sign-in-profile.md`, `docs/suite/sign-in-vectors.json` | Rigging (pins a SHIP commit; re-pins at the move); HomePort (not yet) | Merged |
| C11 | **SHIP OIDC provider** (`sub` = objectGUID, groups by sAMAccountName filtered per client, `ship_pwd_expires_at`, `ship_recovery_ready`, `ship_mfa_enrolled`, back-channel logout) | SHIP | plan | Not published yet; SHIP will write it into its docs before building | HomePort (#145 ready), Rigging, Arcane, Vaultwarden | Plan; after SHIP 1.2 and ticket v2 |
| C12 | **SHIP Dock surfaces and status** (`account.profile`, `account.security`, `admin.user` with objectGUID subject; status reads) | SHIP, inside C1 | Dock 1.1.0 §8.3, §8.4 | C1 | HomePort | Not built in SHIP yet (after SHIP 1.2) |
| C13 | **Plan approval tokens** (RFC 9396 `authorization_details` bound to a plan hash) | SHIP | plan | Not published yet | Rigging, HomePort | Plan; opt-in after the provider |
| C14 | **SSO client registration by plan** (sealed secret or `private_key_jwt`) | SHIP | plan | same as C13 | Rigging | Plan |
| C15 | **Design tokens** | HomePort | v1 (v1.1 pending) | HomePort `docs/branding/tokens.md`; identical copy in SHIP; Rigging links to HomePort's | All three | Live v1 |
| C16 | **Forward auth for other proxies** (Organizr-compatible `/api/v2/auth/<group>`, `/auth/check`) | HomePort | v1 | HomePort `docs/forward-auth.md` | nginx gates, later Traefik and Caddy users | Live |
| C17 | **Jellyfin SSO hand-off** | HomePort | plugin 1.1.1.0 | HomePort `docs/gate.md`, `docs/sso.md`; repo jellyfin-plugin-homeport-sso | Jellyfin plugin | Live |
| C18 | **Rigging API and MCP** `/api/v1`, `/mcp` | Rigging | v0 (read-only) | Rigging `docs/api.md` | Agents; HomePort later | Live v0 |
| C19 | **Recipe format** (`x-rigging`, `recipe: 1`) | Rigging | 1 (v1 subset of nine fields) | Rigging `docs/design.md` §9, `design-v1.md` §6.1 | Recipe authors | Draft |
| C20 | **Container-manager adapters** (declared capabilities) and **importers** | Rigging | none yet | Rigging issues #43 and #44 | Arcane first | Plan |
| C21 | **Arcane reading path** (Rigging reads Docker; Arcane only as a delegated adapter; HomePort reads Rigging, never Arcane) | Suite (rule) | n/a | [ownership.md](ownership.md) | Rigging, HomePort | Decided |

## Drift and conflicts

| # | What | Where | State |
|---|---|---|---|
| D1 | The Logbook intake was written as Rigging-only (`Rigging-Signature`), but SHIP and later apps need it too | C5, C6 | **Fixing:** HomePort owns the generic C5; #39 becomes C6 |
| D2 | HomePort's `docs/docking.md` said a docked app never takes a password inside HomePort, and that gated apps can't be docked | C1 vs HomePort docs | **Fixing** in the Dock 1.2.0 PR |
| D3 | Rigging couldn't be docked while behind HomePort's gate (Dock §2.3), against the "one product when docked" rule | C1, C7 (D10) | **Fixing:** Dock 1.2.0 gated docking |
| D4 | Released SHIP builds speak Dock 1.0.x; both repos have 1.1.0 | C1 | Tracked: SHIP 1.2 |
| D5 | Design tokens v1.1 (HomePort) not yet published; SHIP's copy stays at v1 until then | C15 | Open |
| D6 | HomePort doesn't consume the suite sign-in profile and vectors yet | C10 | Open, HomePort (before "Sign in with SHIP") |
| D7 | The old suite vision said Rigging plans are approved at SHIP with a plan-bound token; the real v1 uses host CLI approval plus HomePort's own approval, with SHIP as a later opt-in | C7, C13 | **Fixed** in vision v2 |
| D8 | The old suite vision put DSM and NPM importers in HomePort (earlier planning) | C4, C20 | **Fixed:** Rigging only |
| D9 | Claim name `ship_password_expires_at` vs `ship_pwd_expires_at`; mismatched numbering of SHIP's back-channel logout step | C10, C11 | Fixed (by SHIP and Rigging) |
| D10 | The Dock spec lives in HomePort and is copied into SHIP; Rigging would be a third copy | C1 | **Decided:** moves to ownwaters-dock; the copies become links |
| D11 | Rigging's design §10 says the Dock app needs `requires: admin` sections; with gated docking the gate's Admin rule also applies. Make sure the two agree on who sees Rigging's sections | C1 1.2.0, C7 | Check in the 1.2.0 review |
