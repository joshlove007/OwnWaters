# Rigging todo

Rigging sets up your cloud and keeps it running. Links go to [joshlove007/Rigging](https://github.com/joshlove007/Rigging).

## Now (in progress)

Nothing in progress right now.

## Next (before suite v1)
- [ ] Logbook sender: signed outbox, heartbeat, critical and delivered rules, shared vectors, against HomePort's intake. Settle the follow-ups in [#54](https://github.com/joshlove007/Rigging/issues/54) while building it [M4]
- [ ] Health probes: build `probe.http`, the fallback when HomePort isn't connected (contract C25) [M3]
- [ ] Network isolation for rigged apps, and the host firewall helper for older Docker engines: design approved ([#108](https://github.com/joshlove007/Rigging/pull/108)), not built yet [M3]
- [ ] Apply and update without Arcane, with a backup check, a health check and rollback, and a masked diff before applying (host control stage 3, FEAT-001)
- [ ] Move to the sign-in profile and vectors in this repo (now 1.3); Rigging still pins the 1.1 copy from SHIP [M0]
- [ ] An Overview reminder until each host's recovery key is saved, and Get started mentions it (UX review group 4)
- [ ] An optional host plugin: read-only health by default, and an opt-in full mode with host operations (FEAT-012, FEAT-014)
- [ ] Live stats per app: CPU and memory from Docker's one-shot stats (restart count and out-of-memory stops are already shown) (FEAT-002)
- [ ] Disk use: images, volumes and build cache with their sizes from Docker, a warning when unused images are big, clean-up through Arcane and never a volume prune (FEAT-005)
- [ ] Rewrite the design's "not a container manager" non-goal: no log streaming or shells through Rigging, but lifecycle, stats and disk use yes (FEAT-001, FEAT-005)
- [ ] Recovery codes offered when two-factor is set up, and invite links for new admins: with the shared sign-in library (UX-005, UX-031)

## Later (after suite v1)
- [ ] Rebuild a host from Rigging's export and backups (FEAT-010, FEAT-007)
- [ ] Rigging's own backups for hosts without Arcane (FEAT-007)
- [ ] Certificates and secrets stage 4: automatic secret rotation ([#93](https://github.com/joshlove007/Rigging/issues/93))
- [ ] Certificates and secrets stage 5: retire the old renewal and rotation scripts ([#93](https://github.com/joshlove007/Rigging/issues/93))
- [ ] Library: paste a `docker run` command (compose files already work) (FEAT-019)
- [ ] Library: the rest of the 14 curated recipes ([#51](https://github.com/joshlove007/Rigging/issues/51), FEAT-019)
- [ ] Put an app behind a VPN: a recipe with gluetun and the app, keys kept on the agent
- [ ] Reach apps without a port forward with Tailscale, after Cloudflare Tunnel (FEAT-015)
- [ ] Network gear: read-only audit, and routers after UniFi
- [ ] Update policy per app: backup first, health check after, roll back on failure; standing approvals for routine upkeep, and maintenance windows for when updates and backups may run (FEAT-022)
- [ ] Suite bootstrap: set up HomePort or a front door only, SHIP, the domain, the certificate, the router and the first apps
- [ ] More proxies and gates: Traefik and NPM, forward auth to HomePort, third-party gates (Authelia first) ([#49](https://github.com/joshlove007/Rigging/issues/49), FEAT-017)
- [ ] Importers, wave 1: DSM, Traefik, NPM, Caddy, then moving from Cosmos, CasaOS, Runtipi and Umbrel ([#43](https://github.com/joshlove007/Rigging/issues/43))
- [ ] Container manager adapters: another manager when a real user brings one ([#44](https://github.com/joshlove007/Rigging/issues/44), FEAT-006)
- [ ] DNS adapters after Azure and DuckDNS: Cloudflare, Route 53, Pi-hole or AdGuard (also answering rigged names on your own network, FEAT-018), deSEC or Porkbun ([#88](https://github.com/joshlove007/Rigging/issues/88))
- [ ] A Viewer role (FEAT-023)

## Waiting on Josh (decisions or reviews)
- [ ] Scoped write API tokens (tokens are read-only today)
- [ ] Compose edits and "publish this port" through Arcane (UX-036)
- [ ] DSM with 2-step verification: needs a design and a real DSM to test (UX-033)
- [ ] Library design questions ([#51](https://github.com/joshlove007/Rigging/issues/51)), gate split ([#49](https://github.com/joshlove007/Rigging/issues/49)), container managers ([#44](https://github.com/joshlove007/Rigging/issues/44)), importers ([#43](https://github.com/joshlove007/Rigging/issues/43))

## Done recently
- [x] VPN page: tunnel status, exit country, leak check, and restart a VPN with the apps that use it ([#191](https://github.com/joshlove007/Rigging/pull/191))
- [x] Rigging's own Caddy, set up in one click where a host has no reverse proxy: certificates and secrets stage 3 ([#186](https://github.com/joshlove007/Rigging/pull/186), [#188](https://github.com/joshlove007/Rigging/pull/188), [#193](https://github.com/joshlove007/Rigging/pull/193), [#93](https://github.com/joshlove007/Rigging/issues/93))
- [x] Containers without Arcane: the host registry, adopt and release, start, stop, restart and remove, set up in one click or one command (FEAT-001, FEAT-004; [#139](https://github.com/joshlove007/Rigging/pull/139), [#160](https://github.com/joshlove007/Rigging/pull/160), [#161](https://github.com/joshlove007/Rigging/pull/161), [#189](https://github.com/joshlove007/Rigging/pull/189))
- [x] Host control design, approved ([#109](https://github.com/joshlove007/Rigging/pull/109), [#117](https://github.com/joshlove007/Rigging/pull/117))
- [x] Certificates and secrets stage 2: certificates issued, renewed and handed to HomePort through its API (contract C26; [#133](https://github.com/joshlove007/Rigging/pull/133), [#135](https://github.com/joshlove007/Rigging/pull/135), [#147](https://github.com/joshlove007/Rigging/pull/147), [#162](https://github.com/joshlove007/Rigging/pull/162), [#167](https://github.com/joshlove007/Rigging/pull/167))
- [x] Disaster recovery export, one passphrase-locked file, and scheduled backups of Rigging's own database ([#125](https://github.com/joshlove007/Rigging/pull/125), [#175](https://github.com/joshlove007/Rigging/pull/175))
- [x] "Confirm it's you" in one setting, and docked pages that work inside HomePort's frame ([#129](https://github.com/joshlove007/Rigging/pull/129), [#132](https://github.com/joshlove007/Rigging/pull/132), [#187](https://github.com/joshlove007/Rigging/pull/187), [#190](https://github.com/joshlove007/Rigging/pull/190), [#192](https://github.com/joshlove007/Rigging/pull/192))
- [x] Move to the shared OwnWaters UI library, and install SHIP Directory from SHIP's setup link ([#176](https://github.com/joshlove007/Rigging/pull/176), [#177](https://github.com/joshlove007/Rigging/pull/177), [#183](https://github.com/joshlove007/Rigging/pull/183))
- [x] Email, webhook and ntfy alerts when Rigging runs alone, and alerts sent by each agent ([#118](https://github.com/joshlove007/Rigging/pull/118), [#138](https://github.com/joshlove007/Rigging/pull/138))
- [x] Health over time, image updates (private registries too), drift checks and read-only host health ([#111](https://github.com/joshlove007/Rigging/pull/111), [#131](https://github.com/joshlove007/Rigging/pull/131), [#140](https://github.com/joshlove007/Rigging/pull/140), [#154](https://github.com/joshlove007/Rigging/pull/154), [#168](https://github.com/joshlove007/Rigging/pull/168))
- [x] Backup coverage per app from Arcane, "Back up now", and Logs and Stats links into Arcane ([#144](https://github.com/joshlove007/Rigging/pull/144), [#158](https://github.com/joshlove007/Rigging/pull/158))
- [x] Dynamic DNS, checked by the host's agent ([#137](https://github.com/joshlove007/Rigging/pull/137), [#159](https://github.com/joshlove007/Rigging/pull/159), [#164](https://github.com/joshlove007/Rigging/pull/164))
- [x] Find each host's LAN address and public IP, one-command pairing and clearer action errors ([#146](https://github.com/joshlove007/Rigging/pull/146), [#150](https://github.com/joshlove007/Rigging/pull/150), [#173](https://github.com/joshlove007/Rigging/pull/173))
- [x] Library: your own compose file, Cloudflare Tunnel and more curated recipes ([#148](https://github.com/joshlove007/Rigging/pull/148), [#152](https://github.com/joshlove007/Rigging/pull/152), [#157](https://github.com/joshlove007/Rigging/pull/157))
- [x] Address, framing and other runtime settings in the UI, and the Dock pairing page ([#120](https://github.com/joshlove007/Rigging/pull/120), [#136](https://github.com/joshlove007/Rigging/pull/136), [#174](https://github.com/joshlove007/Rigging/pull/174), closes [#7](https://github.com/joshlove007/Rigging/issues/7))
- [x] DuckDNS setup in one step, with follow-ups ([#106](https://github.com/joshlove007/Rigging/pull/106), [#149](https://github.com/joshlove007/Rigging/pull/149), [#153](https://github.com/joshlove007/Rigging/pull/153))
- [x] Rig preflight: Rig is off with the reason when it can't work, and asks which service of a compose project people open ([#141](https://github.com/joshlove007/Rigging/pull/141), [#143](https://github.com/joshlove007/Rigging/pull/143))
- [x] UX review: keyboard focus and copy fixes, honest status, quieting stopped apps, the first-admin hint and later small fixes ([#103](https://github.com/joshlove007/Rigging/pull/103), [#104](https://github.com/joshlove007/Rigging/pull/104), [#151](https://github.com/joshlove007/Rigging/pull/151), [#173](https://github.com/joshlove007/Rigging/pull/173), [#179](https://github.com/joshlove007/Rigging/pull/179), [#180](https://github.com/joshlove007/Rigging/pull/180), [#184](https://github.com/joshlove007/Rigging/pull/184), [#185](https://github.com/joshlove007/Rigging/pull/185), [#194](https://github.com/joshlove007/Rigging/pull/194))
- [x] Shorter first certificate warnings for short-lived certificates ([#119](https://github.com/joshlove007/Rigging/pull/119))
- [x] Keep the TLS test server on loopback ([#105](https://github.com/joshlove007/Rigging/pull/105))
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
