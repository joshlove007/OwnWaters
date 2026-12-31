# OwnWaters: the suite vision

**Your apps. Your hardware. Your cloud.** One sign-in. One front door. Open source.
HomePort, SHIP and Rigging are each "part of OwnWaters".

Version 2, 2026-12-22. Decisions are in [decisions.md](decisions.md).

Companion docs: [ownership.md](ownership.md) (who owns each feature), [docked.md](docked.md) (what changes when apps
are connected or docked), [contracts.md](contracts.md) (every cross-app contract), [roadmap.md](roadmap.md) (order and
milestones).

## The short version

1. **What it is.** An open-source "create your own cloud". You bring the hardware, the containers and the apps; the
   suite gives them one sign-in, one front door, one top bar and search, one activity feed, and one place to add an app
   or a person.
2. **Three apps, each useful alone, one product together.**
   - **HomePort** is the front door and the shell: portal, launcher, search, the gate, alerts and the Logbook, and the
     Dock host.
   - **SHIP** is identity: directory self-service, the admin console, and soon the suite's sign-in (OIDC provider).
   - **Rigging** sets up your cloud and keeps it running: pick an app and it installs it, gives it a name, a
     certificate and a secure sign-in, opens the right doors on your network, and keeps it healthy and up to date.
     It's the place to start: on its own it takes a bare server to working apps, and it can set up HomePort and SHIP
     for you.
3. **Third parties by choice, not by gap.** Arcane runs containers (first of many managers), Vaultwarden keeps
   passwords, Immich and Nextcloud keep photos and files. We wire them in; we don't rebuild them.
4. **Docked means one product, undocked means separate products.** Docked, SHIP's and Rigging's pages sit in HomePort's
   nav and inside HomePort's own pages, like any HomePort feature. Undocked, each is a complete app at its own address.
5. **Security is the difference.** Web-facing parts can't change the world alone. Power lives in small pieces that check
   proof before acting: SHIP's broker for the directory, Rigging's agent for hosts. Every change is a plan a person
   approves.
6. **Easy first.** Every flow is a short form with good defaults, a plan you can read, and an undo.

## 1. North star

A family with a NAS, a homelabber with thirty containers and a ten-person office should each get something close to the
Azure portal or Google Workspace, on hardware they own:
- one account with two-factor sign-in;
- one front door that decides who gets into what;
- one top bar, search and theme across their apps;
- one place to add an app or a person;
- one feed of what happened, and one place alerts come from;
- a calm way to recover when something breaks.

## 2. Principles

1. **Ease of use first.** If a step can be a default, it is. If it needs a decision, ask at most three questions, show
   the result as a plan, and make undo one click. No YAML to read unless you want to.
2. **Each app stands alone.** HomePort, SHIP and Rigging each give real value with no other suite app installed. Where
   that needs a simpler copy of another app's feature, that's allowed (Cosmos Cloud is the bar).
3. **One owner per feature.** Every feature has one owner ([ownership.md](ownership.md)). A standalone copy steps aside when
   the owner is connected: one alert, one route, one sign-in, never two.
4. **One product when docked.** A docked app's features appear where people expect them in HomePort (nav, account
   pages, user editor, Add app, search, badges), with HomePort's look. Nothing feels bolted on.
5. **Bring your own, open-ended.** Every third-party integration is an adapter family, not a single vendor: container
   managers, proxies, DNS hosts, identity providers, importers. Build deep for the first one; never assume it's the
   only one.
6. **Open source, open contracts.** Apache-2.0. Everything between apps is a published, versioned contract
   ([contracts.md](contracts.md)). We read other formats and borrow ideas, never code against its licence. Clean room: nobody reads
   Organizr's or Cosmos's source.
7. **Secure by default.** No directory or infrastructure credential in a web-facing app. Approvals happen where the
   power is used. Off until an admin turns it on. Everything audited. Secrets never appear in plans, events, logs or
   exports.

## 3. Who it's for

All three audiences are equally important and share one core. End users (family, staff, guests) are the same in all
three: they see a launcher, their apps, one account page and notifications, never a container.

| Audience | Example | What they want | Typical setup |
|---|---|---|---|
| **Homelab** | A NAS with the *arr stack, Jellyfin, Vaultwarden and Immich | Everything behind one sign-in and gate, apps added fast, told when something breaks | Arcane, DSM or Traefik, Azure DNS or Cloudflare, SHIP with AD |
| **Own your data** | A parent replacing Google Photos, Drive and passwords | It just works; family accounts; nothing scary | A NAS or mini PC, Arcane, Caddy, a simple directory |
| **Small business** | An office manager with 5 to 50 staff | Accounts with MFA, joiners and leavers, apps per team, audit, backups | AD through SHIP, Arcane or Komodo, Traefik, a SIEM |

## 4. The apps

| App | One line | Owns | Never does |
|---|---|---|---|
| **HomePort** | The front door and the shell | Portal (or a "front door only" mode without the homepage), tabs, homepage and widgets, launcher and Ctrl+K, the access rules (enforced in its own proxy or by forward auth from any proxy), per-route HTTP health, maintenance pages, access log, the Dock host, alerts and their delivery, the Logbook, its own plans and approvals, local accounts and break-glass sign-in, portal imports (Organizr, dashboards) | DNS, certificates, containers, host changes, directory passwords (once SHIP is the provider) |
| **SHIP** | Identity | Directory self-service, the admin console and helpdesk, MFA and recovery, family accounts, directory audit; next the OIDC provider for the suite, then plan approvals for other apps' high-risk changes and agent access | Routes, DNS, containers, social or local logins |
| **Rigging** | Sets up your cloud and keeps it running; the place to start | The Library and one-click installs (through the container manager, or plain Docker on its own), wiring (DNS, certificates issued and renewed, routes through your proxy, sign-in clients, per-app networks), network gear (UniFi first: audit and port forwards), a renewal calendar for certificates and secrets, health and update policy, suite bootstrap, discovery and exposure audit, drift, importers, quarantine | Running containers itself when a manager is connected, deciding who gets in (HomePort's access rules or a gate you chose), identity (SHIP) |

### Deliberately third party

| Need | Who | Why not ours |
|---|---|---|
| Container management (deploy, update, logs, shell, backups) | **Arcane** first; Komodo, Portainer, Dockhand, Dockge through adapters | Mature tools exist; we wire them, Rigging adds policy |
| Password vault | Vaultwarden (signs in through SHIP later) | A vault is a specialist job |
| Photos, files, office | Immich, Nextcloud, Seafile | Same |
| Deep metrics and logs | Uptime Kuma, Grafana, Dozzle (docked or as tabs) | HomePort's health page covers "is it up"; depth stays specialist |
| Media | Jellyfin, Plex, the *arr apps | Same; HomePort gives them a front door and SSO hand-offs |

### Not new apps (decided 2026-12-22)

Backups (the container manager runs them, Rigging reports coverage), monitoring (HomePort plus Rigging, third parties for
depth; the one to revisit if it outgrows HomePort), a notification relay (HomePort delivers when connected), an app store
(Rigging's Library, which has the container manager install the app, shown in HomePort as Add an app), files and
passwords (third party).

### The front door is two jobs

- **The proxy** (routes traffic, holds certificates) is your choice: HomePort's built-in proxy, Caddy, Traefik, Nginx
  Proxy Manager, nginx, DSM or Cloudflare Tunnel. Rigging writes the routes for whichever you run, and deploys Caddy
  only when you have none.
- **Who gets in** is HomePort's access rules, enforced in HomePort's own proxy or through forward auth from any other
  proxy. People who already run Authelia, authentik, oauth2-proxy or Pomerium can keep it; Rigging wires apps to it
  instead.
- A setup can choose: the full portal, HomePort as a front door only, no gate (apps use their own sign-in), or an
  existing gate.

## 5. How they fit

```mermaid
flowchart TB
  U[People] --> HP["HomePort<br/>front door, shell, gate, Logbook"]
  HP -- "Dock (UI)" --> SHIP["SHIP<br/>identity"]
  HP -- "Dock (UI, gated)" --> RIG["Rigging<br/>wiring, no host rights"]
  HP -- "OIDC client" --> SHIP
  RIG -- "plans; opt-in direct writes to owned items" --> HP
  RIG -. "SSO client plans, later" .-> SHIP
  AG["Rigging agent per host<br/>socket, DNS key, host policy"] -- "outbound, signed" --> RIG
  AG -- "adapters" --> MGR[("Arcane, Komodo, Docker")]
  AG -- "adapters" --> INF[("DNS, certificates, proxies")]
  SHIP -- "broker" --> DIR[("AD, later Samba and OpenLDAP")]
  SHIP & RIG -- "signed events" --> LB["HomePort Logbook and alerts"]
  APPS["Your apps"] -- "OIDC, later" --> SHIP
  HP -- "gate" --> APPS
```

Four kinds of contract hold it together: **OIDC** for who you are, **Dock** for one UI, **plans and their explicit
approval boundaries** (HomePort's admin API, Rigging's agent, later SHIP approvals), and **events** for one Logbook.
The full list, with versions and owners, is [contracts.md](contracts.md).

## 6. Security model in one table

| Part | Holds | If it's compromised |
|---|---|---|
| HomePort | Sessions, gate rules, tabs | Can't deploy or touch DNS. Can re-route apps it already proxies, as any proxy can |
| SHIP portal | Nothing that signs (the broker holds keys) | Can phish live admins, as any IdP can; can't mint tokens or act without the admin's own rights |
| Rigging control plane | Wiring records, redacted inventory, a HomePort token (plan-only by default) | Can propose plans by default. An Admin may opt that Rigging service token into direct writes to Rigging's own tabs, categories and permitted gate items, including their access rules, without approval ([C23](contracts.md#c23-trusted-rigging-writes)); it still cannot change other owners' items or protected gate settings, and every trusted write is audited and alerted |
| Rigging agent | Socket, DNS key, host policy | Root on that host: kept tiny, outbound only, approvals on the host |
| Container manager (Arcane) | Its own Docker access (through a proxy, later Rigging's gateway) | What the manager can do; Rigging's gateway is meant to shrink that |

Rule for approvals: **each executor checks the approval itself.** Today that's the host CLI for the agent and HomePort's
own approval page (with its "confirming it's them" check) for HomePort's part by default. The explicit C23 token opt-in lets Rigging directly apply
only the bounded, owned HomePort changes listed above; it does not waive the host's approval or HomePort's protected
operations. SHIP approvals come later as an opt-in that can cover both.

## 7. What "v1 of the suite" means

On a typical NAS, and repeatable on a fresh mini PC:
1. People sign in once, through SHIP, everywhere that speaks OIDC (HomePort, Rigging, Arcane, Vaultwarden).
2. SHIP and Rigging are docked in HomePort and feel like HomePort features (sections, account and user pages, Add app,
   badges, search).
3. Rigging has discovered every container, shows its exposure honestly, and has wired Immich end to end in under five
   minutes with nothing edited by hand. Unwire leaves nothing behind.
4. One Logbook shows what HomePort, SHIP and Rigging did, and each alert arrives once.
5. Each app still installs and works on its own.

The order to get there is in [roadmap.md](roadmap.md).

## 8. Risks

| Risk | Mitigation |
|---|---|
| One maintainer, three apps, a long adapter tail | Strict roadmap gates; adapters and recipes as open contracts others can add to |
| The Rigging agent is root-equivalent on its host | Tiny agent, outbound only, host approvals, host policy; keep tier-0 systems (like a domain controller) off hosts it manages |
| Docker before Engine 28 (still shipped by some NAS platforms) can let LAN hosts reach containers' unpublished ports | Rigging generates and verifies a host firewall rule; an admin applies it by hand |
| SHIP becomes the key to everything | Narrow provider scope, broker-held keys, conformance tests |
| Contracts drift between three repos | One registry ([contracts.md](contracts.md)), one copy of the Dock spec in its own repo, shared test vectors |
| Third-party churn (Arcane majors every few months, Portainer CE ending Aug 2027) | Adapters with declared capabilities and contract tests; never depend on one vendor |
| Naming and trademarks (Rigging, Dock, the family name) | Clash checks before 1.0 |

## 9. Open questions (with the current lean)

1. **Trademarks:** a proper search for OwnWaters, Rigging and Dock before 1.0.
2. **Identity without AD** for the own-your-data home: SHIP's Linux broker for Samba AD and OpenLDAP ([SHIP #322](https://github.com/joshlove007/SHIP/issues/322)) is the
   suite answer; bring-your-own IdP through Rigging's identity adapters for people who already run one.
3. **SHIP approvals for plans:** opt-in after the provider; does one SHIP approval replace both the host CLI and
   HomePort's TOTP, or only HomePort's?
4. **A one-file suite install:** a compose file in the suite repo that brings up HomePort, SHIP and Rigging paired.
   When?
5. **Monitoring as a 4th app:** revisit after the HomePort health page ships.
