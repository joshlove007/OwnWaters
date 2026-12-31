# HomePort todo

Links go to [joshlove007/HomePort](https://github.com/joshlove007/HomePort).

## Now (in progress)

## Next (before suite v1)
- [ ] Accessibility pass (keyboard and screen readers) and i18n scaffolding (first step: [#205](https://github.com/joshlove007/HomePort/pull/205), merged; homepage follow-up: [#206](https://github.com/joshlove007/HomePort/pull/206); unlabelled controls fixed in [#245](https://github.com/joshlove007/HomePort/pull/245); the rest in [#269](https://github.com/joshlove007/HomePort/pull/269) and [#271](https://github.com/joshlove007/HomePort/pull/271), in review; done when they merge)
- [ ] Front door only: consider tiles for gated apps without tabs (HomePort is sending Josh a proposal) (preference hidden in [#213](https://github.com/joshlove007/HomePort/pull/213); portal-mode API in [#212](https://github.com/joshlove007/HomePort/pull/212), both merged; from [#189](https://github.com/joshlove007/HomePort/pull/189))
- [ ] Admin API: settings and secrets (WP2; HomePort is sending Josh a proposal); decide whether announcements need a stable by-key route (from [#198](https://github.com/joshlove007/HomePort/pull/198))
- [ ] Turn off LDAP password sign-in once SHIP is linked, so HomePort holds no directory credential [M1]
- [ ] Profile photos from SHIP for people who sign in through SHIP (claims plus SHIP's picture, cached at sign-in); keep AvatarSync for local accounts (HomePort's side done: SHIP sends `picture` in userinfo and AvatarSync caches it at sign-in; end-to-end check with SHIP still open) [M1]
- [ ] Read SHIP's claims (password expiry, recovery set up, MFA enrolled) for the expiry reminder and user badges (password expiry reminder done in [#224](https://github.com/joshlove007/HomePort/pull/224); badges already come from SHIP's Dock status; recovery set up and MFA enrolled aren't read yet) [M1]
- [ ] SHIP surfaces and status working end to end on Account, Security and the Users list ([#175](https://github.com/joshlove007/HomePort/pull/175), [#178](https://github.com/joshlove007/HomePort/pull/178); HomePort's side done, end-to-end check with SHIP still open) [M2]
- [ ] Gated docking for Rigging (Dock 1.2 host side), with its sections, badges and search in HomePort's menu (host PRs [#199](https://github.com/joshlove007/HomePort/pull/199), [#203](https://github.com/joshlove007/HomePort/pull/203) merged; end-to-end still open) [M2]
- [ ] Icons on docked apps' section items in the top bar, with a HomePort setting to show or hide them (unblocked: Dock 1.3 added optional section icons; tracked with the Dock 1.3 host rules in [#266](https://github.com/joshlove007/HomePort/issues/266), not started)
- [ ] Dock 1.3 host rules: "Open in a new window" adds `dock_standalone=1` (a MUST, §9.1 and H18), no overlays over the frame after welcome except the loading cover, and every reported path treated as visible in history ([#266](https://github.com/joshlove007/HomePort/issues/266), not started)
- [ ] Add app opens Rigging's Wire form in place (the rigging.wire surface) (host side done in [#222](https://github.com/joshlove007/HomePort/pull/222); end-to-end check once Rigging declares the surface) [M2]
- [ ] Rigging's DNS and certificate status next to the wildcard self-check in the tab editor (waits on Rigging) [M2]
- [ ] Gate pages show Rigging's "reachable another way" flag for each app (waits on Rigging)

## Later (after suite v1)
- [ ] Further translations beyond the i18n scaffolding
- [ ] Dock helper script for third-party apps and a "Test a docked app" page
- [ ] Signed webhooks for other HomePort events, after the Logbook
- [ ] Personal favourites, per-user tab order and group boards
- [ ] App status dots on tabs and launcher tiles, coordinated with Rigging's wired status
- [ ] Passkeys for local sign-in and admin step-up
- [ ] Access requests with owner approval
- [ ] HomePort's gate as a certificate deploy target for Rigging, designed together
- [ ] HomePort SSO plugin for Jellyfin: refresh a stale server address on older hand-offs, with the next plugin release

## Waiting on Josh (decisions or reviews)
- [ ] Rename "Gate" to "App access", then rework the page (apps first, a wildcard checklist, import in the side panel with a reason when Apply is disabled, a phone layout)
- [ ] Multi-domain directories: refuse a `DOMAIN\name` from another domain, or send it to that domain's controller
- [ ] Should a token with config:apply apply its own Normal-risk plans without approval?
- [ ] Jackett and Prowlarr "send": Co-Admins and Admins, or Admins only
- [ ] Organizr parity freeze: confirm it covers invite provisioning and the Plex, Jellyfin, Emby and FTP sign-in backends
- [ ] Product choices: a WebAuthn package for passkeys, and the UI design for favourites and group boards
- [ ] Update notices: should a same-commit image rebuild count as an update ([#179](https://github.com/joshlove007/HomePort/pull/179))
- [ ] Should the Organizr-compatible forward-auth routes also take `app=`, so an app's rules replace the group check there? `/auth/check?app=` already does this, so it may not be worth it (from [#192](https://github.com/joshlove007/HomePort/pull/192))

## Done recently
- [x] SHIP as HomePort's OIDC provider, with "Sign in with SHIP" as the main button and the password form behind a link ([#249](https://github.com/joshlove007/HomePort/pull/249)) [M1]
- [x] LDAP "both": a saved copy of an old directory password no longer signs anyone in when the directory refuses it, and promotions don't keep one ([#240](https://github.com/joshlove007/HomePort/pull/240))
- [x] Logbook: shared test vectors for senders ([#242](https://github.com/joshlove007/HomePort/pull/242)) and entry retention, 365 days by default ([#243](https://github.com/joshlove007/HomePort/pull/243)) [M4]
- [x] Flaky tests with short hang limits fixed ([#241](https://github.com/joshlove007/HomePort/pull/241))
- [x] Prefill the SHIP card's settings from a Dock pairing ([#244](https://github.com/joshlove007/HomePort/pull/244))
- [x] OpenAPI for the Organizr-compatible routes ([#246](https://github.com/joshlove007/HomePort/pull/246))
- [x] Dashboard imports from Homepage, Homarr and Dashy ([#247](https://github.com/joshlove007/HomePort/pull/247))
- [x] Access rule simulator: "this person, this address" shows what the gate decides ([#239](https://github.com/joshlove007/HomePort/pull/239))
- [x] Forward-auth follow-ups for apps behind another proxy: health checks, per-app decision logs, and an opt-in maintenance response for Traefik and Caddy ([#235](https://github.com/joshlove007/HomePort/pull/235), [#237](https://github.com/joshlove007/HomePort/pull/237), [#238](https://github.com/joshlove007/HomePort/pull/238))
- [x] Logbook intake: signed events with the key pinned at pairing, a logbook:write token, dedupe, redaction, source approval, key rotation and a silence warning ([#228](https://github.com/joshlove007/HomePort/pull/228), [#230](https://github.com/joshlove007/HomePort/pull/230), [#231](https://github.com/joshlove007/HomePort/pull/231), [#233](https://github.com/joshlove007/HomePort/pull/233), [#236](https://github.com/joshlove007/HomePort/pull/236)) [M4]
- [x] Logbook alerts with a switch per app, events the app delivered shown but not re-sent, critical alerts always delivered, and a Logbook page ([#232](https://github.com/joshlove007/HomePort/pull/232)) [M4]
- [x] API tokens: an Extend action (audited, two-factor for high-risk tokens), so Logbook senders don't need re-pairing ([#225](https://github.com/joshlove007/HomePort/pull/225)) [M4]
- [x] A `ship` token owner scope, so SHIP can send Logbook events and own items ([#226](https://github.com/joshlove007/HomePort/pull/226)) [M4]
- [x] Portal frames: the gate's "can't be framed" hints in the portal, fixed Custom and Strict iframe presets, and the tab editor's move from an unsandboxed preset ([#209](https://github.com/joshlove007/HomePort/pull/209), [#234](https://github.com/joshlove007/HomePort/pull/234))
- [x] MCP server with plan tools, plus AGENTS.md and llms.txt for agents ([#204](https://github.com/joshlove007/HomePort/pull/204))
- [x] Tab editor: gate bar edits marked as unsaved, and a new tab's ID reset after a rejected save ([#214](https://github.com/joshlove007/HomePort/pull/214))
- [x] Credential reminders: one link per due credential, one reminder per token, and reminders that survive short audit retention ([#215](https://github.com/joshlove007/HomePort/pull/215))
- [x] Entra ID-token-only mode: provider-aware defaults in the user attributes editor ([#218](https://github.com/joshlove007/HomePort/pull/218))
- [x] Gate path mode: whole-segment tab matching in the migration rollback, and more case variants in the access summary ([#218](https://github.com/joshlove007/HomePort/pull/218))
- [x] RSS card: xml:base applied to relative feed links ([#218](https://github.com/joshlove007/HomePort/pull/218))
- [x] Admin API: people and group writes, homepage and announcements, tabs by name, frame checks and reachability; shared tab saving, `admin approve-plan` and Via in audit CSV and app-address changes ([#188](https://github.com/joshlove007/HomePort/pull/188), [#196](https://github.com/joshlove007/HomePort/pull/196), [#198](https://github.com/joshlove007/HomePort/pull/198), [#202](https://github.com/joshlove007/HomePort/pull/202))
- [x] Late review fixes for the admin API, Dock and Jellyfin, gate and app cards ([#194](https://github.com/joshlove007/HomePort/pull/194), [#197](https://github.com/joshlove007/HomePort/pull/197), [#200](https://github.com/joshlove007/HomePort/pull/200), [#201](https://github.com/joshlove007/HomePort/pull/201))
- [x] Logbook events contract 1.0, generic for any sender with Rigging first ([#184](https://github.com/joshlove007/HomePort/pull/184)) [M0]
- [x] Dock spec 1.2.0 moved unchanged to [OwnWaters-Dock](https://github.com/joshlove007/OwnWaters-Dock) ([#190](https://github.com/joshlove007/HomePort/pull/190)), then the 1.2.1 editorial fix ([OwnWaters-Dock #2](https://github.com/joshlove007/OwnWaters-Dock/pull/2)) [M0]
- [x] Gate split: app rules over forward auth from any proxy, proxy-only labels and the matrix ([#192](https://github.com/joshlove007/HomePort/pull/192)) [M3]
- [x] Front door only mode: sign-in, access rules and docked apps without the homepage, chosen at first run ([#189](https://github.com/joshlove007/HomePort/pull/189))
- [x] Account identifiers indexed in a UserIdentifiers table, so sign-in lookups don't load every user ([#186](https://github.com/joshlove007/HomePort/pull/186))
- [x] Dock 1.2.0: gated docking for apps the host's gate serves ([#187](https://github.com/joshlove007/HomePort/pull/187)) [M0]
- [x] Own-your-data cards: Home Assistant, Immich, Nextcloud, RSS and Vaultwarden ([#185](https://github.com/joshlove007/HomePort/pull/185))
- [x] Gate path mode: browser-accurate redirects and cookies, honest access summary ([#183](https://github.com/joshlove007/HomePort/pull/183))
- [x] Announcements: reachable scroll area, seconds kept, clearer list and preview ([#182](https://github.com/joshlove007/HomePort/pull/182))
- [x] Plex search box, an honest SHIP card and HealthChecks address fixes ([#181](https://github.com/joshlove007/HomePort/pull/181))
- [x] Sign-in hardening: whole provider sids, limited link pages, Entra ID-token-only mode ([#180](https://github.com/joshlove007/HomePort/pull/180))
- [x] HomePort's own operations: readiness, metrics, update notices, credential reminders ([#179](https://github.com/joshlove007/HomePort/pull/179))
- [x] Dock status: SHIP's account status in the Users list and on Account security ([#178](https://github.com/joshlove007/HomePort/pull/178))
- [x] Shared design tokens, small look-and-feel fixes, Font Awesome 4 names on their old glyphs ([#177](https://github.com/joshlove007/HomePort/pull/177), [#159](https://github.com/joshlove007/HomePort/pull/159))
- [x] Dock surfaces: SHIP's cards on Account and in the user editor ([#175](https://github.com/joshlove007/HomePort/pull/175))
- [x] Dock 1.1 groundwork: one app per origin, re-approval in place, accent colour ([#174](https://github.com/joshlove007/HomePort/pull/174))
- [x] Plans: gate app delete and a clientRef; a switch for identity headers ([#173](https://github.com/joshlove007/HomePort/pull/173))
- [x] Dock spec: 1.0.1 clarifications and the 1.1.0 draft with surfaces, status and framed passwords per host ([#165](https://github.com/joshlove007/HomePort/pull/165), [#172](https://github.com/joshlove007/HomePort/pull/172))
- [x] Alerts for public path rules; LAN lists that cover too much are refused ([#171](https://github.com/joshlove007/HomePort/pull/171))
- [x] Plan-only agent tokens, public app alerts and OIDC hardening ([#170](https://github.com/joshlove007/HomePort/pull/170))
- [x] Owner-scoped tokens set ownerRef and share their plans across token renewals ([#169](https://github.com/joshlove007/HomePort/pull/169), [#176](https://github.com/joshlove007/HomePort/pull/176))
- [x] Bar sign-out, a home tile in the launcher, a sign-in check in the tab editor ([#168](https://github.com/joshlove007/HomePort/pull/168))
- [x] Media server cards checked against real Emby and Jellyfin ([#166](https://github.com/joshlove007/HomePort/pull/166))
- [x] Agent plans over the API, approved on the plans page ([#164](https://github.com/joshlove007/HomePort/pull/164))
- [x] Forwarded host headers trusted only where they're needed ([#163](https://github.com/joshlove007/HomePort/pull/163))
- [x] Identity follow-ups: photo lookups, honest previews and refresh results ([#162](https://github.com/joshlove007/HomePort/pull/162))
- [x] Docked apps run in the portal, and Docked is an answer in the tab editor ([#158](https://github.com/joshlove007/HomePort/pull/158))
- [x] Admin API: tabs, categories and groups ([#156](https://github.com/joshlove007/HomePort/pull/156))
- [x] Jellyfin single sign-on through the gate ([#155](https://github.com/joshlove007/HomePort/pull/155))
- [x] First-run screen, a sign-in loop fix and admin fixes ([#153](https://github.com/joshlove007/HomePort/pull/153))
- [x] Backup export and restore hardening, and the pre-restore copy kept ([#152](https://github.com/joshlove007/HomePort/pull/152), [#154](https://github.com/joshlove007/HomePort/pull/154), [#157](https://github.com/joshlove007/HomePort/pull/157))
- [x] Download client and indexer follow-ups ([#151](https://github.com/joshlove007/HomePort/pull/151))
- [x] Calmer app failures, a reconnect strip, known refusals open in their own window ([#150](https://github.com/joshlove007/HomePort/pull/150), [#141](https://github.com/joshlove007/HomePort/pull/141))
- [x] Security alerts: a backup restore alert and review follow-ups ([#149](https://github.com/joshlove007/HomePort/pull/149))
- [x] HomePort bar v3 and app setup from the tab editor ([#148](https://github.com/joshlove007/HomePort/pull/148))
- [x] Dock protocol v1, and the host side: find an app's manifest, pair it, prove it can be framed ([#131](https://github.com/joshlove007/HomePort/pull/131), [#146](https://github.com/joshlove007/HomePort/pull/146))
- [x] Single sign-on ready for SHIP as the identity provider, plus a Forgot username link ([#145](https://github.com/joshlove007/HomePort/pull/145), [#147](https://github.com/joshlove007/HomePort/pull/147))
- [x] Time zone data in the Docker image ([#144](https://github.com/joshlove007/HomePort/pull/144))
- [x] Gate as the edge: open mode, timeouts, unknown hosts, access log, gate admin API, wildcard docs ([#142](https://github.com/joshlove007/HomePort/pull/142), [#160](https://github.com/joshlove007/HomePort/pull/160))
- [x] Admin API foundation: agent auth, scopes, tokens, setup, idempotency and problem details ([#139](https://github.com/joshlove007/HomePort/pull/139), [#161](https://github.com/joshlove007/HomePort/pull/161))
- [x] Sign-in cookie kept on HomePort's own host, plus isolation headers ([#133](https://github.com/joshlove007/HomePort/pull/133))
- [x] Optional SHIP status card on the homepage ([#130](https://github.com/joshlove007/HomePort/pull/130))
- [x] HomePort bar v2: app launcher, top bar and one-click app addresses ([#129](https://github.com/joshlove007/HomePort/pull/129), [#137](https://github.com/joshlove007/HomePort/pull/137))
