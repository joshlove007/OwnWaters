# Docked and connected matrix

2026-12-23.

The rule, suite-wide: **one product when docked, separate products when undocked.** Docked apps must feel like
"just another feature of HomePort", not something bolted on.

## Three levels

| Level | What links the apps | Set up by |
|---|---|---|
| **Standalone** | Nothing | Installing the app |
| **Connected** | Back-end contracts: SHIP as the OIDC provider, a Rigging token for HomePort's admin API, a Logbook source pairing | Each admin, in the apps' settings |
| **Docked** | The Dock protocol: the app's UI inside HomePort (sections, surfaces, status, badges, search) | Dock pairing (HomePort admin, then the app's admin, top-level) |

Docked needs connected for the full feel (one sign-in), but they're separate switches. Everything an app does
standalone keeps working when it's docked; the docked version just shows up inside HomePort instead. Suite apps
MUST offer the full-app option for paired hosts. Its app admin opts in per host; new and unapproved pairings stay
at the legacy framing rules. From Dock 1.7.0 the option may start ticked on the app's approval page for a new pairing,
only for an https host on the same site, and the app's admin can untick it. Pairing approval stays top-level, and a third-party sign-in stays top-level only when
the provider refuses framing. An app may also offer an explicit preference for top-level visits to its own address
to open inside a paired host, using the host's tab hint without a manually typed address. No secret belongs in a
host deep link.

## SHIP

| Feature | Standalone | Connected (SHIP is HomePort's sign-in; events on) | Docked in HomePort |
|---|---|---|---|
| Sign-in | SHIP's own | One sign-in for HomePort and other OIDC apps; HomePort's LDAP sign-in off | Same; SHIP's frames are already signed in |
| Home tiles (launcher) | Shown | Shown | **Hidden** (HomePort's launcher) |
| Its pages (people, groups, console) | At ship.example.com | Same | **Sections in HomePort's nav**, address `/#SHIP/...` |
| My account (profile, password, MFA, recovery) | `/me` | Same; HomePort shows password expiry from claims | **SHIP cards inside HomePort's Account pages** (`account.profile`, `account.security`); framed password pages for this host if SHIP's admin turns on §12.2 (SHIP 1.2) |
| Managing a directory user | SHIP's console | Same | **"Directory (SHIP)" section inside HomePort's Users editor** (`admin.user`); status column in the Users list (status reads) |
| Badges (password expiry, recovery missing) | In SHIP | Same | On SHIP's tab, the launcher and Ctrl+K |
| Search | SHIP's own | Same | Inside HomePort's Ctrl+K, when granted |
| Admin alerts | SHIP's channels | Routine ones through HomePort, with a per-event fallback; trust and tier-0 alerts (exceptions A and B in [ownership.md](ownership.md)) still go out from SHIP too | Same as connected |
| User security notices | SHIP | SHIP | SHIP |
| Activity | SHIP's event log and syslog | Also in HomePort's Logbook | Same |
| Full-app option | n/a | n/a | The SHIP admin can opt in per paired host. Then trust settings, setup, revocation, delegation, imports and secret actions are available in the frame with SHIP's guards. Only pairing approval and third-party sign-in that cannot frame stay top-level. SHIP's own sign-in, registration and set-password links can frame when allowed |

## Rigging

| Feature | Standalone | Connected (HomePort admin API, Logbook source; later SHIP sign-in) | Docked in HomePort (Dock 1.2.0 gated docking) |
|---|---|---|---|
| Sign-in | Local admins with TOTP; Entra, then SHIP | Same | Same, behind HomePort's gate (Admins) |
| Apps, Hosts, Plans pages | At rigging.example.com | Same, now with HomePort's routes, tabs and health | **Sections in HomePort's nav** |
| Discovery and exposure audit | Yes | Yes, matched to HomePort's gate apps and tabs | Plus the **"reachable another way" flag on HomePort's gate pages** |
| Install a new app from the Library | Yes, through your proxy, or Caddy that Rigging deploys when you have none | Yes: HomePort's part is a HomePort plan | **Opens in place from HomePort's Add app** (a `rigging.install` surface) |
| Rig an app that's already running | Yes, same as above | Yes: HomePort's part is a HomePort plan | **Opens in place from HomePort's Add app** (a `rigging.wire` surface) |
| DNS and certificate status | On Rigging's Apps page | Same | **Next to HomePort's probe in the tab editor** (status read) |
| Health | Its own HTTP probes plus container health | HomePort's per-route health replaces its probes; container health stays | Container health on HomePort's health page |
| Alerts | Its own email and webhook | Routine ones through HomePort, with a per-event fallback ("Logbook didn't confirm"); exceptions A and B still go out from Rigging too | Same |
| Badges ("3 apps not rigged", "1 plan waiting") | In Rigging | Same | On Rigging's tab, the launcher and Ctrl+K |
| Search (apps, hosts) | Rigging's own | Same | Inside HomePort's Ctrl+K |
| Approvals | Host CLI for agent steps | Plus HomePort's approval page for HomePort's part | The UI can be framed with full-app framing, but the agent plan still needs independent proof (host CLI in v1); a click in the frame is never proof |

## HomePort

| Feature | Standalone | With SHIP connected or docked | With Rigging connected or docked |
|---|---|---|---|
| Sign-in | Local, LDAP, any OIDC (Entra) | "Sign in with SHIP"; LDAP off; local admin as break-glass | n/a |
| Forgot password, username, new account | HomePort's own for local accounts | Links to SHIP | n/a |
| Account and Users pages | HomePort's data | SHIP's cards inside them (docked) | n/a |
| Add an app | Tab editor and gate "Add app" | n/a | "Rig it with Rigging" in place (docked) or as a link |
| App addresses | Probe and gate route | n/a | Plus Rigging's DNS and certificate status |
| Health page | Per-route HTTP health | n/a | Plus container health and exposure from Rigging |
| Logbook | HomePort's own activity | Plus SHIP's events | Plus Rigging's events |
| Alerts | HomePort's channels | Also delivers SHIP's routine admin alerts | Also delivers Rigging's alerts |

## Third parties

| App | How it joins | Docked? |
|---|---|---|
| Arcane | Rigging's delegated adapter; signs in with Entra, later SHIP; a HomePort tab behind the gate | Not yet: it has no Dock manifest and hard-codes `frame-ancestors 'self'`; HomePort's gate rewrites the header. Upstream asks are drafted. HomePort never holds an Arcane key |
| Vaultwarden, Immich, Nextcloud, Grafana | Rigged by Rigging; OIDC through SHIP when available; HomePort tabs | No (ordinary tabs) unless they adopt Dock |
| Jellyfin, Plex, Seerr | HomePort's gate and SSO hand-offs | No |

## Features that exist only when docked

- SHIP's cards in HomePort's Account pages, and the Directory section in HomePort's Users editor.
- Status columns and badges from SHIP and Rigging inside HomePort's lists.
- Rigging's rig form opened from HomePort's Add app, and its DNS and certificate status in the tab editor.
- One Ctrl+K across all three, and docked sections in HomePort's nav.

## Features that exist only when connected

- One sign-in (SHIP as provider) and back-channel sign-out.
- Rigging's plans into HomePort (gate routes and tabs owned by `rigging`).
- The suite Logbook with events from every app, and one alert path.
