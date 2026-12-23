# OwnWaters roadmap

2026-12-22. Order, not dates. Each app owns how and when inside its lane; this page says what blocks what.

## Suite v1 (the target)

On a typical NAS, and repeatable on a fresh mini PC:
1. **One sign-in:** SHIP is the OIDC provider for HomePort, Rigging and the third-party apps that speak OIDC (a
   container manager, a password vault). No app but SHIP sees a directory password.
2. **One product:** SHIP and Rigging are docked in HomePort with sections, surfaces (Account, Users, Add app), badges,
   status and search.
3. **Wire one app:** Rigging wires an existing app (Immich is the test case) end to end in under five minutes with
   nothing edited by hand; Unwire leaves nothing behind.
4. **One Logbook:** HomePort, SHIP and Rigging events in one feed; every alert arrives once.
5. **Still standalone:** each app installs and works alone, and its copies step aside when connected.

## Milestones and what blocks what

```mermaid
flowchart LR
  M0["M0 Contracts settled"] --> M1["M1 One sign-in"]
  M0 --> M3["M3 Wire one app"]
  M0 --> M4["M4 One Logbook"]
  M1 --> M2["M2 One product (docked)"]
  M3 --> M2
  M1 & M2 & M3 & M4 --> V1(("Suite v1"))
```

| Milestone | Done when | Blocked by |
|---|---|---|
| **M0 Contracts settled** | Dock 1.2.0 (gated docking) merged; the Logbook events contract (C5) merged; Rigging's design PRs [Rigging #38](https://github.com/joshlove007/Rigging/pull/38), [Rigging #39](https://github.com/joshlove007/Rigging/pull/39) and [Rigging #40](https://github.com/joshlove007/Rigging/pull/40) merged; the Dock spec in OwnWaters-Dock | Reviews; HomePort and Rigging drafts |
| **M1 One sign-in** | SHIP's provider live (ticket v2, the provider, back-channel logout); HomePort "Sign in with SHIP" with LDAP off; Rigging signs in through SHIP | SHIP 1.2, then ticket v2; HomePort's sign-in profile conformance (C10) |
| **M2 One product** | SHIP surfaces and status in HomePort's Account and Users pages; Rigging docked with its sections, badges, search, the `rigging.wire` surface from Add app, and its DNS, certificate and exposure status in HomePort's pages | M1 (so frames are already signed in); Dock 1.2.0 in HomePort and Rigging; SHIP surfaces |
| **M3 Wire one app** | Rigging v1 done per [Rigging #38](https://github.com/joshlove007/Rigging/pull/38) | HomePort's plan support for deleting a gate app, a client reference on plans and a per-app identity-headers switch, released; Rigging sign-in; Rigging's host firewall rule check (for Docker older than Engine 28) |
| **M4 One Logbook** | HomePort's intake live; Rigging and SHIP sending; their own alert delivery stepped aside | C5 merged; HomePort's intake; Rigging's source ([Rigging #39](https://github.com/joshlove007/Rigging/pull/39)); SHIP's events out |

## Order inside each app

**HomePort**
1. Dock 1.2.0, spec and host side, with the docking guide refreshed.
2. The Logbook events contract (`docs/logbook-events.md`), then the intake.
3. Design tokens v1.1.
4. Sign-in profile conformance, then "Sign in with SHIP" when the provider is live; LDAP off.
5. Surfaces for SHIP; status reads and the "reachable another way" flag for Rigging; Add app opens `rigging.wire`.
6. "Front door only" mode, chosen at first run or by Rigging's bootstrap, and a matrix of which access features work
   over forward auth from any proxy (gaps closed where possible).
7. After v1: the health page, a bell and Web Push.

**SHIP**
1. SHIP 1.2: framed account pages (Dock 1.1.0 §12.2) and the rest of 1.1.0.
2. Persistent ticket key and ticket v2.
3. The OIDC provider, then back-channel logout.
4. Surfaces (`account.profile`, `account.security`, `admin.user`) and status reads.
5. Events out to the Logbook (C5), with admin alerts delivered by HomePort except exceptions A and B.
6. After v1: client registration by plan, plan approvals, agent access, a Linux broker (Samba AD, OpenLDAP).

**Rigging**
1. Sign-in ([Rigging #40](https://github.com/joshlove007/Rigging/pull/40), merged; building): Entra first, SHIP when M1 lands.
2. v1 Wire this app ([Rigging #38](https://github.com/joshlove007/Rigging/pull/38)).
3. Logbook source ([Rigging #39](https://github.com/joshlove007/Rigging/pull/39), against C5).
4. Dock 1.2.0 app side and the `rigging.wire` surface.
5. Alongside, without slowing v1: the Library design ([Rigging #50](https://github.com/joshlove007/Rigging/pull/50)) and its catalog repo, and the design of proxy
   adapters with forward auth to HomePort and of third-party gates ([Rigging #49](https://github.com/joshlove007/Rigging/issues/49)).
6. After v1, in order: the Library and one-click installs through Arcane (about 14 curated recipes) plus the
   standalone path; certificate issue and renewal and a renewal calendar for secrets; network gear (UniFi audit and
   port forwards); update policy with standing approvals for routine upkeep; suite bootstrap. Also: a Viewer role and
   standalone alerts, proxy adapters with forward auth and third-party gates (most popular first), importers wave 1,
   more container managers, DNS hosts and routers (the top three to five of each,
   one at a time), quarantine.

**Container manager (third party)**
- Nothing on the critical path. Its own automation, notifications and auto-heal stay off on suite hosts, so alerts
  come once. Its sign-in moves to SHIP at M1.

## After suite v1

1. **Add an app, add a person:** Rigging's Library, SHIP's "add a person" flow, a
   bell and Web Push, the health page, backup coverage and triggered backups, importers wave 1, passkeys, quarantine.
2. **Own your Azure** (small business): conditional access, delegated admin across the suite, more container managers,
   multi-host agents, Kubernetes (read and wire first), audit export, a one-file suite install, SHIP's Linux broker for
   homes without AD.
3. Revisit a fourth app for monitoring if the health page and alert rules outgrow HomePort.
