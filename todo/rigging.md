# Rigging todo

Rigging sets up your cloud and keeps it running. Links go to [joshlove007/Rigging](https://github.com/joshlove007/Rigging).

## Now (in progress)
- [ ] UX review group 1, quick wins: keyboard focus, Escape closes dialogs, copy fixes, audit labels, local times ([#104](https://github.com/joshlove007/Rigging/pull/104))
- [ ] UX review group 2, honest status: real connection state, locked stores, route counts, waiting rigs, Expiring refresh ([#103](https://github.com/joshlove007/Rigging/pull/103))
- [ ] Keep the TLS test server on loopback ([#105](https://github.com/joshlove007/Rigging/pull/105))

## Next (before suite v1)
- [ ] Runtime settings in the UI, with the Compose values as the floor: paired HomePorts, public address, trusted proxies (UX-013), after #103 and #104 merge (Josh, 2026-12-30)
- [ ] The Dock pairing page, on top of the runtime settings ([#7](https://github.com/joshlove007/Rigging/issues/7)) [M2]
- [ ] Network isolation for rigged apps, and the host firewall helper for older Docker engines: design in [#108](https://github.com/joshlove007/Rigging/pull/108), for Josh to approve [M3]
- [ ] DuckDNS follow-ups: a setup wizard ([#88](https://github.com/joshlove007/Rigging/issues/88))
- [ ] UX review group 3, Rig preflight: Rig is disabled with the reason and the fix when it can't work, a service picker for multi-service apps, one who-gets-in choice, say up front if approval is needed
- [ ] UX review group 4, first run: a welcome page when there's no admin yet, recovery codes after two-factor setup, a recovery-key dialog after the first secret and an Overview reminder until it's saved, Get started mentions Arcane and the recovery key, quiet stopped containers with "ignore"
- [ ] Certificates and secrets stage 2: certificates issued, renewed and handed to HomePort ([#93](https://github.com/joshlove007/Rigging/issues/93), the read-only PEM folder handoff is agreed with HomePort as contract C26, status Plan until Josh approves: [#107](https://github.com/joshlove007/Rigging/pull/107), [HomePort #261](https://github.com/joshlove007/HomePort/issues/261))
- [ ] Logbook sender: signed outbox, heartbeat, critical and delivered rules, shared vectors ([#54](https://github.com/joshlove007/Rigging/issues/54)) [M4]
- [ ] Health probes: build `probe.http`, the fallback when HomePort isn't connected; the split with HomePort is agreed as contract C25 ([#107](https://github.com/joshlove007/Rigging/pull/107)) [M3]
- [ ] Track the shared sign-in profile and vectors at their new home in the OwnWaters repo, once they move from SHIP [M0]
- [ ] Containers without Arcane: the agent's own narrow start, stop, restart, apply and remove, only for Rigging-made and adopted projects, images pinned by digest, a tier-0 alert whenever it's used or changed; design first (FEAT-001)
- [ ] Adopt existing compose projects, one app at a time or all on a host (FEAT-004)
- [ ] Host health, read-only: disk free per data folder, clock skew, Docker version and end of life, memory (FEAT-012)
- [ ] An optional host plugin: read-only health by default, and an opt-in full mode with host operations (FEAT-012, FEAT-014)
- [ ] Host control design: the agent's write operations and the optional host plugin, being written now; the two items above link to it once it lands (FEAT-001, FEAT-012, FEAT-014)
- [ ] Backup coverage per app from Arcane, and "Back up now" before an update or redeploy; Rigging's own restic only for hosts without Arcane, later (FEAT-007)
- [ ] Email, webhook and ntfy alerts for Rigging on its own, reusing HomePort's channel code; tier-0 alerts always sent directly (FEAT-008)
- [ ] Health over time: crash loops, OOM kills, unhealthy for too long, stopped but should be running (FEAT-009)
- [ ] Image updates: compare running digests with the registry and show "Update available" (FEAT-003)
- [ ] Dynamic DNS: watch the WAN address and update Rigging's own records when it changes (FEAT-016)
- [ ] Back up Rigging's own database on a schedule (FEAT-010)
- [ ] Export each host's desired state: compose files and Rigging's records, secret names only, checked by the redaction canary (FEAT-010)
- [ ] "Open logs" and "Open shell" links into Arcane on every app and failure (FEAT-002)
- [ ] Live stats per app: CPU, memory, restart count and OOM kills from Docker's one-shot stats (FEAT-002)
- [ ] Disk use: images, volumes and build cache with their sizes from Docker, a warning when unused images are big, clean-up through Arcane and never a volume prune (FEAT-005)
- [ ] Drift on everything Rigging owns: DNS, proxy rules, port forwards, gate routes, compose files (FEAT-011)
- [ ] Rewrite the design's "not a container manager" non-goal: no log streaming or shells through Rigging, but lifecycle, stats and disk use yes (FEAT-001, FEAT-005)

## Later (after suite v1)
- [ ] Rebuild a host from Rigging's records and backups, after the export and backup coverage (FEAT-010, FEAT-007)
- [ ] Certificates and secrets stage 3: a built-in proxy, so no NAS proxy is needed ([#93](https://github.com/joshlove007/Rigging/issues/93))
- [ ] Certificates and secrets stage 4: automatic secret rotation ([#93](https://github.com/joshlove007/Rigging/issues/93))
- [ ] Certificates and secrets stage 5: retire the old renewal and rotation scripts ([#93](https://github.com/joshlove007/Rigging/issues/93))
- [ ] Library: bring your own compose or `docker run`, with the risk checks, then Rig it (FEAT-019)
- [ ] Library: reach apps without a port forward, Cloudflare Tunnel first, then Tailscale (FEAT-015)
- [ ] Library: the rest of the 14 curated recipes, plus a plain Caddy route ([#51](https://github.com/joshlove007/Rigging/issues/51), FEAT-019)
- [ ] Network gear: read-only audit, and routers after UniFi
- [ ] Update policy per app: backup first, health check after, roll back on failure; standing approvals for routine upkeep, and maintenance windows for when updates and backups may run (FEAT-022)
- [ ] Suite bootstrap: set up HomePort or a front door only, SHIP, the domain, the certificate, the router and the first apps
- [ ] Pluggable proxies, forward auth to HomePort, third-party gates (Authelia first); proxies Caddy first, then Traefik, NPM last ([#49](https://github.com/joshlove007/Rigging/issues/49), FEAT-017)
- [ ] Importers, wave 1: DSM, Traefik, NPM, Caddy, then moving from Cosmos, CasaOS, Runtipi and Umbrel ([#43](https://github.com/joshlove007/Rigging/issues/43))
- [ ] Container manager adapters: Arcane, then other managers when a real user brings one ([#44](https://github.com/joshlove007/Rigging/issues/44), FEAT-006)
- [ ] DNS adapters after Azure and DuckDNS: Cloudflare, Route 53, Pi-hole or AdGuard (also answering rigged names on your own network, FEAT-018), deSEC or Porkbun ([#88](https://github.com/joshlove007/Rigging/issues/88))
- [ ] A Viewer role (FEAT-023)

## Waiting on Josh (decisions or reviews)
- [ ] Shorter first certificate warnings for short-lived certificates: run the changed tests (branch `fix/short-cert-warnings`)
- [ ] UX review group 5: the agent finds the LAN and public IP, one-command pairing, clearer action errors, invite links for new admins
- [ ] UX review group 6: in-frame step-up so docked pages stay docked, DSM with 2-step verification, compose edits and "publish this port" through Arcane (UX-036), scoped write API tokens and MCP snippets, certificates for DuckDNS names
- [ ] Library design questions ([#51](https://github.com/joshlove007/Rigging/issues/51)), gate split ([#49](https://github.com/joshlove007/Rigging/issues/49)), container managers ([#44](https://github.com/joshlove007/Rigging/issues/44)), importers ([#43](https://github.com/joshlove007/Rigging/issues/43))

## Done recently
- [x] Certificates and secrets stage 1: an encrypted secret store on each agent, the Expiring list with warnings, and a fresh second factor before using a recovery key ([#97](https://github.com/joshlove007/Rigging/pull/97) to [#102](https://github.com/joshlove007/Rigging/pull/102))
- [x] Certificates and secrets plan ([#94](https://github.com/joshlove007/Rigging/pull/94))
- [x] Redeploy checks the container's writable layer for data first ([#96](https://github.com/joshlove007/Rigging/pull/96), closes [#3](https://github.com/joshlove007/Rigging/issues/3))
- [x] Unrig cleanup when a DSM rule claims the name, and a "what answers for this name" check ([#95](https://github.com/joshlove007/Rigging/pull/95), closes [#41](https://github.com/joshlove007/Rigging/issues/41))
- [x] DuckDNS for people without a domain, with setup steps and set-address in the UI ([#91](https://github.com/joshlove007/Rigging/pull/91), [#92](https://github.com/joshlove007/Rigging/pull/92))
- [x] Rig an app with one button: DNS, proxy, sign-in and portal tab on one page, retries, live steps ([#58](https://github.com/joshlove007/Rigging/pull/58), [#66](https://github.com/joshlove007/Rigging/pull/66), [#68](https://github.com/joshlove007/Rigging/pull/68), [#80](https://github.com/joshlove007/Rigging/pull/80), [#85](https://github.com/joshlove007/Rigging/pull/85), [#86](https://github.com/joshlove007/Rigging/pull/86), [#90](https://github.com/joshlove007/Rigging/pull/90)) [M3]
- [x] App, Containers, Reverse proxy and DNS pages, with Arcane links and history ([#65](https://github.com/joshlove007/Rigging/pull/65), [#83](https://github.com/joshlove007/Rigging/pull/83), [#84](https://github.com/joshlove007/Rigging/pull/84), [#87](https://github.com/joshlove007/Rigging/pull/87), [#89](https://github.com/joshlove007/Rigging/pull/89))
- [x] Synology DSM reverse proxy and each name's chain ([#77](https://github.com/joshlove007/Rigging/pull/77))
- [x] UniFi port forwards on a Network page ([#75](https://github.com/joshlove007/Rigging/pull/75))
- [x] Library through Arcane, first 2 recipes: Uptime Kuma and whoami ([#60](https://github.com/joshlove007/Rigging/pull/60), [#67](https://github.com/joshlove007/Rigging/pull/67))
- [x] Azure DNS records, set up by signing in ([#59](https://github.com/joshlove007/Rigging/pull/59), [#64](https://github.com/joshlove007/Rigging/pull/64), [#73](https://github.com/joshlove007/Rigging/pull/73))
- [x] Several connections of each kind, managed on the Settings tabs ([#70](https://github.com/joshlove007/Rigging/pull/70), [#78](https://github.com/joshlove007/Rigging/pull/78), [#81](https://github.com/joshlove007/Rigging/pull/81))
- [x] Gated docking: HomePort docks Rigging through its gate, with section icons ([#71](https://github.com/joshlove007/Rigging/pull/71)) [M2]
- [x] Sign-in R1 to R6: shared core, OIDC with Entra, LDAP, SHIP and HomePort's providers, local accounts with recovery codes, users page, CLI ([#52](https://github.com/joshlove007/Rigging/pull/52), [#55](https://github.com/joshlove007/Rigging/pull/55), [#57](https://github.com/joshlove007/Rigging/pull/57), [#61](https://github.com/joshlove007/Rigging/pull/61), [#62](https://github.com/joshlove007/Rigging/pull/62), [#69](https://github.com/joshlove007/Rigging/pull/69), [#72](https://github.com/joshlove007/Rigging/pull/72), [#74](https://github.com/joshlove007/Rigging/pull/74), [#79](https://github.com/joshlove007/Rigging/pull/79)) [M1]
- [x] Logbook source design: signed events from Rigging to HomePort's Logbook ([#39](https://github.com/joshlove007/Rigging/pull/39)) [M0]
- [x] Wire this app design: put an app behind the gate with DNS, isolation, approval and undo ([#38](https://github.com/joshlove007/Rigging/pull/38)) [M0]
- [x] Library and one-click installs design ([#50](https://github.com/joshlove007/Rigging/pull/50))
- [x] Sign-in design: Entra and SHIP sign-in, optional LDAP, a local break-glass admin ([#40](https://github.com/joshlove007/Rigging/pull/40)) [M0]
- [x] Faster pull request checks: images for every platform built only on main ([#53](https://github.com/joshlove007/Rigging/pull/53))
- [x] Flag Docker networks that use public address space ([#46](https://github.com/joshlove007/Rigging/pull/46))
- [x] Stronger handshake test and correct status for chained one-shot containers ([#45](https://github.com/joshlove007/Rigging/pull/45))
- [x] Match routes by exposed port and container address, and warn on a wrong public IP ([#47](https://github.com/joshlove007/Rigging/pull/47))
- [x] Sign-in throttle no longer reveals which user names exist ([#48](https://github.com/joshlove007/Rigging/pull/48))
- [x] Reviewed the gated docking spec, Dock 1.2.0 ([HomePort #187](https://github.com/joshlove007/HomePort/pull/187)) [M2]
- [x] Proposed Rigging's design ([#2](https://github.com/joshlove007/Rigging/pull/2))
- [x] Read-only discovery v0: agent inventory, pairing, status engine, web UI, API, MCP and Dock manifest ([#4](https://github.com/joshlove007/Rigging/pull/4) to [#24](https://github.com/joshlove007/Rigging/pull/24))
- [x] v0 follow-ups and end-to-end fixes ([#27](https://github.com/joshlove007/Rigging/pull/27) to [#37](https://github.com/joshlove007/Rigging/pull/37))
- [x] Agreed ownership with HomePort and SHIP; recorded scope v2 and the gate split ([#43](https://github.com/joshlove007/Rigging/issues/43), [#44](https://github.com/joshlove007/Rigging/issues/44), [#49](https://github.com/joshlove007/Rigging/issues/49))
