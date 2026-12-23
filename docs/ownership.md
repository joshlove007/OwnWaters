# Feature ownership matrix

2026-12-22. Each app owns its own design; this page says who owns what.

**Rules**
1. Every feature has one **owner**. Other apps may keep a **standalone copy** so they work alone.
2. When the owner is connected, the copy **steps aside**: one alert, one route, one sign-in, never two.
3. Only the owner alerts. Others may show the owner's data.
4. Each app always keeps its own audit log and its own backups; those aren't duplicates.

Status: **Decided** (a suite decision, in [decisions.md](decisions.md)), **Agreed** (accepted in the affected apps' designs), **Proposed** (not decided yet).

## Identity and sign-in

| Feature | Owner | Standalone copies | How the copy steps aside | Status |
|---|---|---|---|---|
| Directory self-service (change, forgot and reset password, forgot username, registration, recovery) | SHIP | none | HomePort's links go to SHIP | Agreed |
| OIDC provider for the suite | SHIP (planned) | Apps use Entra or another IdP until then | Each app switches its issuer to SHIP | Agreed |
| Directory password sign-in (LDAP bind) | SHIP | HomePort, Rigging (LDAP modes) | Turned off once SHIP's provider is live. Break-glass is each app's own local admin account, LAN-only, never a directory password | Agreed |
| Local accounts and invites (non-directory people) | Each app for itself (HomePort's guests, Rigging's local admins) | n/a | With SHIP, Rigging maps SHIP groups to Admin and Viewer; local admin stays as break-glass | Agreed |
| MFA for directory accounts | SHIP | Each app's TOTP for its own local accounts | Apps trust SHIP's `acr`/`amr` and stop asking twice | Agreed |
| Profile photo and directory attributes | SHIP (ID token claims at sign-in and each `prompt=none` re-check; photo from `/oidc/picture`; edits through the `account.profile` surface) | HomePort's AvatarSync from LDAP and Graph | Off for directory accounts that sign in through SHIP. HomePort caches each person's photo when they sign in and shows that copy to others. AvatarSync stays for local accounts and standalone HomePort. **End state:** nothing in HomePort reads LDAP, so it drops its LDAP service-account bind and holds no directory credential | Decided |
| Conditional access (per-app MFA, group, network, time) | SHIP decides at sign-in | HomePort gate rules (group, LAN) | The gate keeps enforcing per request, reading SHIP's `acr` and `auth_time`; no second policy | Proposed |
| Sign out everywhere | Each app for its sessions | n/a | SHIP's back-channel logout ends app sessions | Agreed |
| Family accounts, helpdesk, delegation | SHIP | none | n/a | Agreed |
| User-facing security notices (new sign-in, password changed) | SHIP | none | SHIP keeps sending them even with HomePort connected | Agreed |
| SSO hand-offs into apps without OIDC (Jellyfin, Plex, Seerr) | HomePort | none | n/a | Agreed |
| SSO client registration for OIDC apps | SHIP registers; Rigging proposes as a plan | none | n/a | Agreed (design) |

## Portal and UI

| Feature | Owner | Standalone copies | How the copy steps aside | Status |
|---|---|---|---|---|
| Portal, tabs, launcher, homepage, widgets, Ctrl+K | HomePort (a "front door only" mode hides the homepage and widgets) | SHIP's Home tiles | Hidden when SHIP is docked | Agreed |
| Search across apps | HomePort (Dock search) | Each app's own search | Docked: Ctrl+K in any app opens HomePort's | Agreed |
| Account pages (profile, security) | HomePort's page; SHIP fills it with surfaces when docked | SHIP's `/me` | Docked: SHIP's cards appear inside HomePort's Account pages | Agreed (Dock 1.1.0) |
| User admin | HomePort for its users; SHIP for directory users | SHIP's console | Docked: SHIP's `admin.user` surface inside HomePort's Users editor | Agreed (Dock 1.1.0) |
| Design tokens | HomePort (`tokens.md`) | n/a | n/a | Agreed |
| Portal imports (Organizr, Homepage, Homarr, Dashy) | HomePort | none | n/a | Decided |
| Request access to an app | HomePort launcher, approved as a SHIP group request | none | n/a | Proposed |

## Edge and wiring

| Feature | Owner | Standalone copies | How the copy steps aside | Status |
|---|---|---|---|---|
| Access rules (who gets in), enforced in HomePort's proxy or by forward auth from any proxy | HomePort | A third-party gate (Authelia, authentik, oauth2-proxy, Pomerium) that the user chose, wired by Rigging | For apps on a third-party gate, HomePort steps aside (no gate app; the tab just links) | Decided |
| Proxy (routes and TLS): HomePort's built-in proxy, Caddy, Traefik, NPM, nginx, DSM, Cloudflare Tunnel | Whichever the user runs; Rigging writes routes through adapters | Rigging deploys Caddy (no sign-in of its own) when there's none | Handover by plan; never two proxies for one name | Decided |
| Gate extras (framing, the HomePort bar, SSO hand-offs, maintenance pages) | HomePort, only when it is the proxy | none | n/a | Decided |
| Forward auth for other proxies, read-only proxy exports | HomePort | none | n/a | Decided |
| Writing to other proxies (DSM, Caddy, Traefik, NPM) | Rigging | none | n/a | Decided |
| App address on the gate (one-click subdomain or path) | HomePort | none | n/a | Decided |
| Wildcard and app-name probe | HomePort (self-check) | n/a | With Rigging, HomePort also shows Rigging's DNS and certificate status | Decided |
| DNS records | Rigging | none | n/a | Decided |
| Certificates: issue, renew, deploy, expiry alerts | Rigging | HomePort shows what its probe saw | Only Rigging alerts | Decided |
| Edge and access-rule importers (DSM, Traefik, NPM, Caddy, platforms first) | Rigging | HomePort imports its own `homeport-gate` files | n/a | Decided |
| Per-app networks and isolation | Rigging | none | n/a | Decided |
| Exposure audit (side doors, risky mounts, public-address networks) | Rigging | none | HomePort's gate pages show Rigging's "reachable another way" flag | Decided |
| Host firewall rule for Docker before Engine 28 | Rigging generates and verifies; an admin applies | none | n/a | Decided |
| "Never proxy" list | HomePort | Rigging's protect list | Rigging mirrors HomePort's | Agreed |
| Wire this app, Unwire | Rigging | none | Docked: opens in place from HomePort's Add app | Decided |
| Library (app catalog) and one-click installs, admins only | Rigging orchestrates; the container manager executes. Catalog in [OwnWaters-Library](https://github.com/joshlove007/OwnWaters-Library) | Rigging's plain Docker deploy when no manager is connected | Deploys go through the manager once one is connected | Decided |
| Network gear (audit; port forwards by approved plan; firewall, VLAN and DHCP writes later) | Rigging (UniFi first) | none | n/a | Decided |
| Renewal calendar and secret rotation | Rigging | Each app rotates its own internal keys | n/a | Decided |
| Suite bootstrap (first install of HomePort, SHIP, domain, certificate, router) | Rigging | Each app's own installer | n/a | Decided |
| Quarantine | Rigging plan class; HomePort and SHIP approve their parts | none | n/a | Decided |

## Operations

| Feature | Owner | Standalone copies | How the copy steps aside | Status |
|---|---|---|---|---|
| Per-route HTTP health | HomePort | Rigging's HTTP probes | Rigging shows HomePort's health once connected (its condition 3) | Decided |
| Container health | Rigging | Arcane's notifications and auto-heal | Kept off on suite hosts | Decided |
| Health page (one view of everything) | HomePort | Rigging's Apps page | Rigging's data feeds HomePort's page | Proposed |
| Alert delivery (email, webhook, ntfy, later push) | HomePort | Rigging's email and webhook; SHIP's admin alert channels | Once paired as a Logbook source, HomePort delivers the app's routine alerts and the app stops its own delivery. Fallback per event: if the Logbook hasn't accepted it (2xx) within about 10 minutes, the app delivers it itself, labelled "HomePort unreachable". **Two exceptions are always delivered by the app directly and also sent to the Logbook:** (A) alerts about the integration's own trust (Dock pairing, Logbook source pairing, framing changes, HomePort's own sign-in client); (B) tier-0 changes (protected groups, the app's own admin group, break-glass or local admin use). Per-alert-type setting "Delivered by: HomePort / the app / both"; A and B can't be set to HomePort only | Decided; A and B lists per app below |
| Logbook (suite activity feed) | HomePort | none | n/a | Decided |
| Events contract (signed CloudEvents into the Logbook) | HomePort (intake), every app sends | n/a | n/a | Decided: one contract for all senders |
| Infrastructure drift | Rigging | Ad-hoc host scripts | Retire them once Rigging covers the same checks | Decided |
| Drift in an app's own config | Each app (HomePort's "an app was made public" alerts and so on) | n/a | n/a | Decided |
| App data backups | The container manager runs them; Rigging reports coverage and may trigger one by plan | none | n/a | Decided |
| Suite app backups | Each app backs up itself | n/a | n/a | Decided |
| Update policy (when, backup first, health check after, roll back) | Rigging | The manager's own auto-update | Off in the manager for apps under Rigging's policy | Decided |
| Container update mechanics, logs, shells, stacks | Container manager (Arcane first) | none | n/a | Decided |
| Usage view (disk, CPU, memory per app) | Rigging (from Docker or the manager) | none | HomePort shows it | Proposed, later |
| Bell and Web Push | HomePort | none | n/a | Proposed |
| Syslog and metrics | Each app for itself | n/a | n/a | Agreed |
| Admin API and MCP | Each app for itself, with HomePort's API conventions | n/a | n/a | Agreed |
| Plan approvals | The executor: host CLI for Rigging's agent, HomePort's page for HomePort | n/a | SHIP approvals later as an opt-in | Decided |
| Agent access (AI and script tokens) | Each app's tokens now; SHIP's agent access later | n/a | n/a | Proposed |

## Alert exceptions per app (always delivered by the app and also sent to the Logbook with `delivered: "source"`)

HomePort records these in the Logbook and Security alerts as "Also delivered by <app>" and does not re-send them
through its own channels.

| App | (A) Trust of the integration | (B) Tier-0 changes |
|---|---|---|
| SHIP | Dock pairing added, changed or removed; Logbook source paired, changed or unpaired; framing changes; HomePort's own OIDC client in SHIP | Protected group membership (Domain Admins and similar); SHIP's own admin group; break-glass or local admin use |
| Rigging | HomePort token or connection changes; Logbook source pairing; agent pairing or unpairing; Dock pairing (later); DNS provider credential added, changed or removed; the Docker write path changing | An admin created, approved, re-enabled, linked with `--replace`, disabled or deprovisioned; sign-in provider changes (incl. MFA policy and SSO on or off); break-glass networks widened; host policy changes; host firewall evidence missing, stale or not covering a wired app |

Rigging's fallback label is "Logbook didn't confirm"; a late 2xx doesn't recall it. Until Rigging's email and webhook
delivery lands (right after v1), "delivered directly" means its alert banner and audit.

## Needs an answer

1. **Health page:** HomePort's, fed by Rigging. Not settled yet.
