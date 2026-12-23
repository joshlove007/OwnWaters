# SHIP todo

## Now (in progress)
- [ ] Account and password pages inside a trusted portal, with a click guard and step-up ([#343](https://github.com/joshlove007/SHIP/pull/343)) [M2]
- [ ] Release 1.2: framed account pages, persistent sessions, __Host- cookies, Dock 1.1.0 manifest [M2]

## Next (before suite v1)
- [ ] Dock surfaces: profile, security and admin user cards for a portal's own pages (Dock 1.1) [M2]
- [ ] Account status reads for portals: your own status, and admins' view of the people they manage (Dock 1.1) [M2]
- [ ] Follow the portal's accent colour, and finish the docked layout (transparent background, compact spacing) [M2]
- [ ] Say "signed in as someone else" when the portal's person differs ([#341](https://github.com/joshlove007/SHIP/issues/341)) [M2]
- [ ] Don't drop the first status messages when many portals are paired ([#337](https://github.com/joshlove007/SHIP/issues/337)) [M2]
- [ ] Opt-in silent Microsoft sign-in when opened from a portal [M1]
- [ ] OpenID Connect provider: signing key on the broker, client registry, endpoints and claims [M1]
- [ ] Renewal with prompt=none as the suite sign-in profile 1.1 says [M1]
- [ ] Back-channel logout, including when an account is disabled or paused [M1]
- [ ] Events out to the Logbook: signed by the broker, one owner per alert, trust and tier-0 alerts always from SHIP [M4]
- [ ] Move the Dock spec copy and the sign-in profile into the OwnWaters repos [M0]

## Later (after suite v1)
- [ ] Client authentication with private_key_jwt, so wired apps need no shared secret
- [ ] Approve another app's sign-in client as a plan, at SHIP, with a second factor
- [ ] Read-only agent access with MCP
- [ ] Agent-proposed changes, approved at SHIP with a second factor
- [ ] Plan approval tokens for other apps' high-risk changes
- [ ] Keep reset and registration links working across broker restarts ([#348](https://github.com/joshlove007/SHIP/issues/348))
- [ ] Admin downloads and searches that write an audit event just by opening ([#344](https://github.com/joshlove007/SHIP/issues/344))
- [ ] Stop accepting version 1 session tickets, one release after 1.2
- [ ] Design tokens 1.1 from HomePort
- [ ] Linux broker for Samba AD and OpenLDAP ([#322](https://github.com/joshlove007/SHIP/issues/322))

## Waiting on Josh (decisions or reviews)
- [ ] Whether read-only agent access comes before the OpenID Connect provider
- [ ] Upload the social preview image in the repo settings

## Done recently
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
