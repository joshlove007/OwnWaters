# SHIP todo

## Now (in progress)
- [ ] Use example names in docs and tests, and add a check for private names (backlog agent)
- [ ] Full UX review of every screen and flow (findings in progress, then fixes)

## Next (before suite v1)
- [ ] Back-channel logout, including when an account is disabled or paused [M1]
- [ ] Events out to the Logbook: signed by the broker, one owner per alert, trust and tier-0 alerts always from SHIP [M4]
- [ ] Move the sign-in profile and test vectors into the OwnWaters repos [M0]

## Later (after suite v1)
- [ ] Client authentication with private_key_jwt, so rigged apps need no shared secret
- [ ] Approve another app's sign-in client as a plan, at SHIP, with a second factor
- [ ] Read-only agent access with MCP
- [ ] Agent-proposed changes, approved at SHIP with a second factor
- [ ] Plan approval tokens for other apps' high-risk changes

## Feature gaps (competitor review, 2026-12-31, ranked)
Compared against LAM, phpLDAPadmin, ADManager/ADSelfService Plus, FreeIPA, authentik, Keycloak, Kanidm, Entra, Okta and others.
- [ ] Passkeys (WebAuthn) for sign-in, 2FA, recovery and step-up, keys held and verified by the broker (L)
- [ ] Unlock-only self-service, chosen per recovery profile (S-M)
- [ ] Invite and temporary access links: set a password and enrol 2FA from one single-use link or QR code (M)
- [ ] Require recovery setup at sign-in until a recovery profile can be met, with a skip limit and yearly re-confirm (M)
- [ ] Admin alerts (email, push, signed webhook) for admin group changes, lockout storms, recovery abuse and broker offline (M)
- [ ] My groups: join or leave open groups, owners manage members, Request access on app tiles with owner approval (M-L)
- [ ] Offboard and Lock down account actions with preview: disable, new password, end sessions, strip groups (recorded), move (M)
- [ ] Pending registrations page with approve, deny and emails (S)
- [ ] Encrypted, scheduled backup and restore of SHIP's state; scheduled Samba domain backup in SHIP Directory (M)
- [ ] OIDC refresh tokens with rotation and reuse detection, and a revocation endpoint (M)
- [ ] Forward-auth endpoint for Traefik, nginx and Caddy with group rules (M)
- [ ] Sign-in app presets for common self-hosted apps, with copy-paste app settings (S)
- [ ] Console roles: groups mapped to pages, actions and OU scopes; several helpdesk rule sets (M)
- [ ] Linux broker parity on Samba AD: move, rename, delete, computers, attribute editor, queries, import, activity log (L-XL)
- [ ] Localize user pages and emails (L)
- [ ] Email or push code and SMS gateway as a sign-in second factor; trusted-device option (S-M)
- [ ] Security posture page and health page (M)
- [ ] SSH public keys and POSIX attributes, with self-service keys (M)
- [ ] Children ask for more time; parents approve from their phone (S)
- [ ] Guest accounts with a sponsor and an expiry (M)
- [ ] Publish SHIP Directory with a one-compose portal plus directory quick start (S, after SHIP 1.6.0)
- [ ] Revert a change from History (before-values, secrets excluded) (M)
- [ ] Mark password rules as "enforced everywhere" (domain or fine-grained policy) or "enforced in SHIP only" (S)
- [ ] Say in the README and docs that push means a code, not push approval, and that SHIP is single-domain (S)
- [ ] SAML 2.0 identity provider; later SCIM outbound provisioning (L)

## Waiting on Josh (decisions or reviews)
- [ ] Upload the social preview image in the repo settings

## Done recently
- [x] Opt-in silent Microsoft sign-in when opened from a portal [M1]
- [x] Renewal with prompt=none as the suite sign-in profile 1.1 says [M1]
- [x] Dock surface follow-ups: return to the surface after sign-in and refresh after an in-place password change ([#363](https://github.com/joshlove007/SHIP/issues/363)) [M2]
- [x] Add lockout-until to Dock status and cover helpdesk batches ([#359](https://github.com/joshlove007/SHIP/issues/359), [#367](https://github.com/joshlove007/SHIP/issues/367)) [M2]
- [x] Remaining admin GET audit events ([#356](https://github.com/joshlove007/SHIP/issues/356))
- [x] Stop accepting version 1 session tickets, one release after 1.2
- [x] 1.5.3 to 1.5.7 live (2026-12-31): Home mode setup, Linux broker, Connect an app with app accounts that can't sign in, directory feed C24 with renamed-group safety (tested on the real DC), Dock 1.3 rules and 1.4 manage links and admin.group, one-click switch to stop asking admins to sign in again, fresh sign-in for recovery details, sign-in profile 1.2, framed click guard fix, Home mode without company fields, 8px corners and tokens 1.1 ([#384](https://github.com/joshlove007/SHIP/pull/384) to [#420](https://github.com/joshlove007/SHIP/pull/420))
- [x] OpenID Connect provider: signing key on the broker, client registry, endpoints and claims (back-channel logout still to do) [M1]
- [x] SHIP Directory repo: Samba AD plus the Linux broker in one image, records its app accounts; publishes after SHIP 1.6.0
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
