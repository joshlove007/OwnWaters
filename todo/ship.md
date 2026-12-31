# SHIP todo

## Now (in progress)
- [ ] OpenID Connect provider: signing key on the broker, client registry, endpoints and claims (core first) [M1]

## Next (before suite v1)
- [ ] Opt-in silent Microsoft sign-in when opened from a portal [M1]
- [ ] Renewal with prompt=none as the suite sign-in profile 1.1 says [M1]
- [ ] Back-channel logout, including when an account is disabled or paused [M1]
- [ ] Events out to the Logbook: signed by the broker, one owner per alert, trust and tier-0 alerts always from SHIP [M4]
- [ ] Move the sign-in profile and test vectors into the OwnWaters repos [M0]
- [ ] Dock surface follow-ups: return to the surface after sign-in and refresh after an in-place password change ([#363](https://github.com/joshlove007/SHIP/issues/363)) [M2]
- [ ] Add lockout-until to Dock status and cover helpdesk batches ([#359](https://github.com/joshlove007/SHIP/issues/359), [#367](https://github.com/joshlove007/SHIP/issues/367)) [M2]

## Later (after suite v1)
- [ ] Client authentication with private_key_jwt, so rigged apps need no shared secret
- [ ] Approve another app's sign-in client as a plan, at SHIP, with a second factor
- [ ] Read-only agent access with MCP
- [ ] Agent-proposed changes, approved at SHIP with a second factor
- [ ] Plan approval tokens for other apps' high-risk changes
- [ ] Remaining admin GET audit events ([#356](https://github.com/joshlove007/SHIP/issues/356))
- [ ] Stop accepting version 1 session tickets, one release after 1.2
- [ ] Design tokens 1.1 from HomePort
- [ ] Linux broker for Samba AD and OpenLDAP ([#322](https://github.com/joshlove007/SHIP/issues/322))

## Waiting on Josh (decisions or reviews)
- [ ] Upload the social preview image in the repo settings

## Done recently
- [x] 1.3.0 live: framed account and password pages with click guard and step-up ([#343](https://github.com/joshlove007/SHIP/pull/343)); includes persistent sessions and __Host- cookies. No separate 1.2 tag was cut. [M2]
- [x] Dock surfaces: profile, security and admin user cards ([#353](https://github.com/joshlove007/SHIP/pull/353), [#361](https://github.com/joshlove007/SHIP/pull/361)) [M2]
- [x] Account status for the signed-in person and people admins/helpdesk can manage ([#358](https://github.com/joshlove007/SHIP/pull/358)) [M2]
- [x] Follow the portal's accent, transparent and compact framed layout, and say when the host's person differs ([#343](https://github.com/joshlove007/SHIP/pull/343), [#341](https://github.com/joshlove007/SHIP/issues/341)) [M2]
- [x] Don't drop the first status messages when many portals are paired ([#337](https://github.com/joshlove007/SHIP/issues/337)) [M2]
- [x] Keep reset and registration links working across broker restarts ([#352](https://github.com/joshlove007/SHIP/pull/352)) [M2]
- [x] Admin downloads as POSTs and BitLocker ID search on Find ([#354](https://github.com/joshlove007/SHIP/pull/354), [#344](https://github.com/joshlove007/SHIP/issues/344))
- [x] Move the Dock spec and pin it from OwnWaters-Dock ([#351](https://github.com/joshlove007/SHIP/pull/351)) [M0]
- [x] Suite sign-in profile 1.1: renewal with prompt=none ([#347](https://github.com/joshlove007/SHIP/pull/347))
- [x] Persistent session ticket key and ticket v2 ([#346](https://github.com/joshlove007/SHIP/pull/346))
- [x] No state changes on GET, and __Host- cookies ([#345](https://github.com/joshlove007/SHIP/pull/345))
- [x] Dock spec 1.1.0 and a manifest that matches it ([#342](https://github.com/joshlove007/SHIP/pull/342))
- [x] Suite sign-in profile and test vectors ([#339](https://github.com/joshlove007/SHIP/pull/339)) [M0]
- [x] Dock spec 1.0.1 ([#338](https://github.com/joshlove007/SHIP/pull/338))
- [x] Code owner review for workflow changes ([#336](https://github.com/joshlove007/SHIP/pull/336))
- [x] Embedded mode and Dock protocol 1.0 as an app ([#334](https://github.com/joshlove007/SHIP/pull/334)) [M2]
- [x] Docker Hub overview updates without a release ([#333](https://github.com/joshlove007/SHIP/pull/333))
- [x] 1.0.0 release notes and docs ([#332](https://github.com/joshlove007/SHIP/pull/332))
