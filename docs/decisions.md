# Suite decisions

Newest last. App-level decisions live in each app's repo.

| Date | Decision |
|---|---|
| 2026-12-22 | **Three apps:** HomePort (front door and shell), SHIP (identity), Rigging (wiring). No fourth or fifth app for now; monitoring is the one to revisit if it outgrows HomePort |
| 2026-12-22 | **Each app stands alone.** Standalone copies of another app's feature are allowed and step aside when the owner is connected: one alert, one route, one sign-in |
| 2026-12-22 | **One product when docked.** Docked apps appear in HomePort's nav and inside its own pages (Account, Users, Add app), not as a separate site in a tab |
| 2026-12-22 | **What moves to Rigging:** DNS records and certificate expiry alerts, all edge and access-rule importers, infrastructure drift, container health, exposure audit, quarantine, wiring and recipes. HomePort keeps the gate, per-route HTTP health, its wildcard probe as a self-check, read-only proxy exports, alerts on its own config, the Logbook and its own approvals |
| 2026-12-22 | **Integrations are open-ended adapter families** (container managers, proxies, DNS hosts, identity providers, importers). Build deep for the first one; never assume it's the only one |
| 2026-12-22 | **Backups:** the container manager runs them; Rigging reports coverage and may trigger one through the manager's adapter by an approved plan. Each suite app backs up itself |
| 2026-12-22 | **Importers wave 1:** DSM, Traefik, NPM, Caddy, and platform migration (Cosmos, CasaOS, Runtipi, Umbrel). Portal imports (Organizr, dashboards) stay HomePort's |
| 2026-12-22 | **Docker before Engine 28** (still shipped by some NAS platforms): Rigging generates, explains and verifies a host firewall rule; it never writes host firewall rules itself |
| 2026-12-22 | **Gated docking** (an app behind HomePort's gate can still be docked) goes into Dock 1.2.0 |
| 2026-12-22 | **One Logbook events contract** for every sender, owned by HomePort (`docs/logbook-events.md`) |
| 2026-12-22 | **Alert delivery:** once an app is a paired Logbook source, HomePort delivers its routine admin alerts, with a per-event fallback after about 10 minutes. Alerts about the integration's own trust (A) and tier-0 changes (B) are always delivered by the app too, marked `delivered: "source"` so HomePort doesn't send them again |
| 2026-12-22 | **No directory credential in HomePort, in the end:** with SHIP as provider, profile data comes from SHIP's claims and surfaces, and HomePort drops its LDAP bind |
| 2026-12-22 | **Family name OwnWaters**, mark "a cloud resting on the water" (unlike the app marks, no darker right half: the umbrella looks different from the apps on purpose), tagline "Your apps. Your hardware. Your cloud.", subline "One sign-in. One front door. Open source." |
| 2026-12-22 | **Repos:** suite docs here; the Dock protocol in its own repo, OwnWaters-Dock. An OwnWaters GitHub organization may come later |
