# Rigging todo

Rigging sets up your cloud and keeps it running. Links go to [joshlove007/Rigging](https://github.com/joshlove007/Rigging).

## Now (in progress)
- [ ] Sign-in design: Entra and SHIP sign-in, optional LDAP, a local break-glass admin ([#40](https://github.com/joshlove007/Rigging/pull/40)) [M0]
- [ ] Logbook source design: signed events from Rigging to HomePort's Logbook ([#39](https://github.com/joshlove007/Rigging/pull/39)) [M0]
- [ ] Wire this app design: put an app behind the gate with DNS, isolation, approval and undo ([#38](https://github.com/joshlove007/Rigging/pull/38)) [M0]
- [ ] Library and one-click installs design (design PR in progress)
- [ ] Flag Docker networks that use public address space ([#46](https://github.com/joshlove007/Rigging/pull/46), closes [#42](https://github.com/joshlove007/Rigging/issues/42))
- [ ] Stronger handshake test and correct status for chained one-shot containers ([#45](https://github.com/joshlove007/Rigging/pull/45), closes [#36](https://github.com/joshlove007/Rigging/issues/36))
- [ ] Match routes by exposed port and container address, and warn on a wrong public IP ([#47](https://github.com/joshlove007/Rigging/pull/47), part of [#7](https://github.com/joshlove007/Rigging/issues/7))
- [ ] Sign-in throttle no longer reveals which user names exist ([#48](https://github.com/joshlove007/Rigging/pull/48), closes [#15](https://github.com/joshlove007/Rigging/issues/15))

## Next (before suite v1)
- [ ] Sign-in R1: shared foundation, one-pass client address, renewal interfaces, admin disable [M1]
- [ ] Sign-in R2: OIDC with Entra, PKCE, tenant checks, real-browser test through the gate [M1]
- [ ] Sign-in R3: renewal by silent re-check, account status checks, Suite sign-in profile vectors [M1]
- [ ] Sign-in R4: optional LDAP over LDAPS with a pinned CA, always followed by TOTP [M1]
- [ ] Sign-in R5: SHIP as a provider with back-channel logout, once SHIP's provider is live [M1]
- [ ] Sign-in R6: CLI linking and approval, audit and docs [M1]
- [ ] Gated docking: manifest `hostGate`, gated pairing, badges, `rigging.wire` surface, the Dock pairing page ([#7](https://github.com/joshlove007/Rigging/issues/7)) [M2]
- [ ] Logbook sender: signed outbox, heartbeat, critical and delivered rules, shared vectors [M4]
- [ ] Wire this app: saga contract and plan journal first, then DNS, Docker writes, gate plans, the UI and end-to-end tests [M3]
- [ ] Wire this app: generate, explain and verify the host firewall rule for older Docker engines (never written by Rigging) [M3]
- [ ] Health probes for apps when Rigging runs on its own, handing over to HomePort per route [M3]
- [ ] Track the shared sign-in profile and vectors at their new home in the OwnWaters repo [M0]

## Later (after suite v1)
- [ ] Library and one-click installs through Arcane, about 10 to 15 curated recipes, plus direct Docker deploy and a plain Caddy route
- [ ] Certificates issued, renewed and deployed (ACME DNS-01), and a renewal calendar for certificates and secrets
- [ ] Network gear: read-only audit and port forwards, UniFi first
- [ ] Update policy per app: backup first, health check after, roll back on failure; standing approvals for routine upkeep
- [ ] Suite bootstrap: set up HomePort or a front door only, SHIP, the domain, the certificate, the router and the first apps
- [ ] Pluggable proxies, forward auth to HomePort, third-party gates (Authelia first) ([#49](https://github.com/joshlove007/Rigging/issues/49))
- [ ] Importers, wave 1: DSM, Traefik, NPM, Caddy, then moving from Cosmos, CasaOS, Runtipi and Umbrel ([#43](https://github.com/joshlove007/Rigging/issues/43))
- [ ] Container manager adapters: Arcane, then Portainer, Komodo, Dockge, Dockhand ([#44](https://github.com/joshlove007/Rigging/issues/44))
- [ ] DNS adapters after Azure: Cloudflare, Route 53, Pi-hole or AdGuard, DuckDNS or Porkbun
- [ ] A Viewer role, then email and webhook alerts for Rigging on its own
- [ ] Unwire cleanup when a DSM rule claims the name after wiring ([#41](https://github.com/joshlove007/Rigging/issues/41))
- [ ] Design follow-ups: data in a container's writable layer, backup status ([#3](https://github.com/joshlove007/Rigging/issues/3))

## Waiting on Josh (decisions or reviews)
- [ ] Approve the sign-in design ([#40](https://github.com/joshlove007/Rigging/pull/40)) [M0]
- [ ] Approve the Logbook source design together with HomePort's events contract ([#39](https://github.com/joshlove007/Rigging/pull/39), [HomePort #184](https://github.com/joshlove007/HomePort/pull/184)) [M0]
- [ ] Review the Wire this app design and its open questions ([#38](https://github.com/joshlove007/Rigging/pull/38)) [M0]
- [ ] Library design open questions (when its PR is up)

## Done recently
- [x] Reviewed the gated docking spec, Dock 1.2.0 ([HomePort #187](https://github.com/joshlove007/HomePort/pull/187)) [M2]
- [x] Proposed Rigging's design ([#2](https://github.com/joshlove007/Rigging/pull/2))
- [x] Read-only discovery v0: agent inventory, pairing, status engine, web UI, API, MCP and Dock manifest ([#4](https://github.com/joshlove007/Rigging/pull/4) to [#24](https://github.com/joshlove007/Rigging/pull/24))
- [x] v0 follow-ups and end-to-end fixes ([#27](https://github.com/joshlove007/Rigging/pull/27) to [#37](https://github.com/joshlove007/Rigging/pull/37))
- [x] Agreed ownership with HomePort and SHIP; recorded scope v2 and the gate split ([#43](https://github.com/joshlove007/Rigging/issues/43), [#44](https://github.com/joshlove007/Rigging/issues/44), [#49](https://github.com/joshlove007/Rigging/issues/49))
