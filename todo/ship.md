# SHIP todo

## Now (in progress)
- [ ] Use example names in docs and tests, and add a check for private names (backlog agent)
- [ ] Full UX review of every screen and flow (findings in progress, then fixes)

### Docked: SHIP and HomePort as one app, in review
From a UX review of SHIP docked in HomePort. SH numbers are its findings; S, M and L are the size. The most value for the least work comes first.

- [ ] (docked) Pairing is one approval page, with the address first and the full list under Change ([SHIP #488](https://github.com/joshlove007/SHIP/pull/488), SHIP's half of SH-02) [M2]
- [ ] (docked) Signing out covers both apps, with back-channel logout, also when an account is disabled, paused or offboarded ([SHIP #486](https://github.com/joshlove007/SHIP/pull/486), SH-14; HomePort's half: [HomePort #373](https://github.com/joshlove007/HomePort/pull/373)) [M1]
- [ ] (docked) The status HomePort reads says whether anybody can set up a second factor, `mfaAvailable` ([SHIP #494](https://github.com/joshlove007/SHIP/pull/494), SHIP's half of SH-19; contract C12 is merged) [M2]
- [ ] The directory feed says which accounts aren't people ([SHIP #489](https://github.com/joshlove007/SHIP/pull/489); contract C24 1.1 is merged)
- [ ] (docked) Settings: Enter adds a typed group, and a failed save goes to the problem ([SHIP #490](https://github.com/joshlove007/SHIP/pull/490), SH-12) [M1]
- [ ] (docked) Overview shows changes by people in plain sentences, and one warning about the second factor instead of one per person ([SHIP #491](https://github.com/joshlove007/SHIP/pull/491), SH-18, SH-19) [M2]
- [ ] (docked) SHIP takes its tab's address from HomePort instead of asking for it ([SHIP #492](https://github.com/joshlove007/SHIP/pull/492), first part of SH-10; the rest comes with Dock 1.7: [OwnWaters-Dock #10](https://github.com/joshlove007/OwnWaters-Dock/pull/10)) [M2]

## Next (before suite v1)
- [ ] Events out to the Logbook: signed by the broker, one owner per alert, trust and tier-0 alerts always from SHIP [M4]
- [ ] Move the sign-in profile and test vectors into the OwnWaters repos [M0]

### Docked: SHIP and HomePort as one app, still open
- [ ] (docked) Being worked on: "Confirm it's you" and other questions inside a card: ask HomePort for enough height, put the cursor in the field, and make the dangerous button red (S, SH-29, SH-31; HomePort hides its own buttons meanwhile) [M2]
- [ ] (docked) A new Admin or Co-Admin without an authenticator can set one up during the sign-in from HomePort (M, SH-27; HomePort sends them there and back) [M1]
- [ ] (docked) Cards open at the same speed every time: show remembered answers at once, and log the time of each step (M, the rest of SH-26; reading side by side is done: [SHIP #484](https://github.com/joshlove007/SHIP/pull/484)) [M2]
- [ ] (docked) "Forgot your password?", a locked account and a new account lead back to HomePort afterwards (S, SH-44) [M1]
- [ ] (docked) Every change in a card tells the host with Dock 1.5's `dock:changed`, so HomePort's list follows (S, SHIP's half of SH-32) [M2]
- [ ] (docked) Docked sign-in puts the cursor in the user name box (S, SH-49) [M1]
- [ ] (docked) The question after changing a setting says what changes, such as "HomePort may now show password pages" (S, SH-40) [M2]
- [ ] (docked) Finishing the authenticator setup in a docked sign-in takes one click (S, SH-48; with the Dock 1.6 click guard) [M1]
- [ ] (docked) A page's title for the host is just the page's name (S, SHIP's half of SH-43) [M2]
- [ ] (docked) Escape inside a card reaches HomePort (S, SHIP's half of SH-45) [M2]
- [ ] (docked) Say while pairing that "Search the directory too" lets HomePort's search find people (S, SHIP's half of SH-37) [M2]
- [ ] (docked) When a portal undocks SHIP, SHIP takes it off its list (S, SHIP's half of SH-42; waits on the Dock spec) [M2]
- [ ] (docked) The security card says each thing once, in words that fit a family too (M, SH-36) [M2]
- [ ] (docked) One confirm holds for a while, also from one card to the next, by the suite's "Confirm it's you" standard (M, SH-30; whether it also counts in HomePort is for the suite to decide) [M2]
- [ ] (docked) Using HomePort keeps the SHIP sign-in alive, never past its 8 hours (M, SH-15; contract C30 is merged: [OwnWaters #64](https://github.com/joshlove007/OwnWaters/pull/64)) [M1]
- [ ] (docked) Without a SHIP sign-in, a card shows one short line instead of the whole sign-in form (M, SHIP's half of SH-38) [M1]
- [ ] (docked) Connect SHIP, SHIP's half: one approval for docking, sign-in and people together (L, SH-02, SH-04, SH-10, SH-11; contract C29 is agreed: [OwnWaters #60](https://github.com/joshlove007/OwnWaters/pull/60)) [M1] [M2]
- [ ] (docked) One Admin, one Users list, one set of words, and "Add a person" that starts in the usual place instead of asking for an OU (L, design first, SH-20, SH-21, SH-34; with HomePort) [M2]
- [ ] (docked) One Security page, SHIP's half: one card without boxes in boxes (M, design first, SH-23; with HomePort) [M2]

## Later (after suite v1)
- [ ] Client authentication with private_key_jwt, so rigged apps need no shared secret
- [ ] Approve another app's sign-in client as a plan, at SHIP, with a second factor
- [ ] Read-only agent access with MCP
- [ ] Agent-proposed changes, approved at SHIP with a second factor
- [ ] Plan approval tokens for other apps' high-risk changes

## Feature gaps (competitor review, 2026-12-31)
Every gap from a review against LAM, phpLDAPadmin, ADManager/ADSelfService Plus, FreeIPA, authentik, Keycloak, Kanidm, Entra,
Okta and others, sorted by how badly it's needed, its value and its size. Details and evidence are in the review notes.

### Tier 1: do now (needed, mostly S-M)
- [ ] Passkeys, the rest: sign-in with a passkey alone and recovery, with the checks that go with them (L). Released in SHIP 1.5.17: adding and removing them, and a passkey as the second step at sign-in ([SHIP #471](https://github.com/joshlove007/SHIP/pull/471), [SHIP #477](https://github.com/joshlove007/SHIP/pull/477), [SHIP #481](https://github.com/joshlove007/SHIP/pull/481))
- [ ] Unlock-only self-service, chosen per recovery profile (S-M)
- [ ] Pending registrations page with approve, deny and emails (S)
- [ ] Offboard and Lock down account actions with preview: disable, new password, end sessions, clear MFA, strip groups (recorded), move (M)
- [ ] Invite and temporary access links: set a password and enrol 2FA from one single-use link or QR code (M)
- [ ] Require recovery setup at sign-in until a recovery profile can be met, with a skip limit and yearly re-confirm (M)
- [ ] Admin alerts by email, push and signed webhook: admin group changes, lockout storms, recovery abuse, broker offline; defaults on (M)
- [ ] OIDC refresh tokens with rotation and reuse detection, a revocation endpoint, a consent screen and prompt=select_account (M)
- [ ] Backup, the rest: scheduled backups, a tested restore, and a domain backup in SHIP Directory (M). Released in SHIP 1.5.15: the backup button, saved on the DC
- [ ] Append-only, hash-chained activity log for the Linux broker and direct LDAP mode (M)
- [ ] Mark password rules "enforced everywhere" (domain or fine-grained policy) or "enforced in SHIP only" (S)
- [ ] Sign-in app presets for common self-hosted apps, with copy-paste app settings (S)
- [ ] Say in the README and docs that push means a code, that SHIP is single-domain, and that SSO needs a broker (S)
- [ ] New sign-in notice on by default; "your account was locked" notice with an unlock link (S)
- [ ] Publish SHIP Directory with a one-compose portal plus directory quick start, after SHIP 1.6.0 (S-M)
- [ ] My groups: join or leave open groups, owners manage members, Request access on app tiles with owner approval (M; L with multi-stage approval)

### Goal: replace Entra Connect Sync
SHIP becomes the way AD reaches Microsoft 365, so Entra Connect Sync can be uninstalled. Josh chose password sync (2026-12-31); the design note comes first.
- [ ] Design note: object matching (ms-DS-ConsistencyGuid as immutable ID), taking over from Entra Connect safely, what isn't covered (Exchange hybrid, hybrid join, writeback)
- [ ] Users and groups to Entra through Microsoft Graph: create, update, disable, membership, from SHIP's group filter (L)
- [ ] Sign-in route for Microsoft 365: **password sync** (Josh, 2026-12-31). Passwords changed through SHIP are synced; changes at Ctrl+Alt+Del or in ADUC need a DC component (a password notification package in LSASS), which gets its own design and risk review before Entra Connect can be removed (L)
- [ ] Password sync to Microsoft 365 and Google Workspace for changes made through SHIP, without keeping the password (L). Not enough on its own to remove Entra Connect; see the sign-in route.
- [ ] Sync status page: last run, errors, objects in scope, dry run before the first sync (M)

### Goal: Home mode as its own product (Josh, 2026-12-31)
- [ ] Step 1: one-screen "Add a person", a plain person page, an Advanced switch for AD details, People list without built-ins, palette wording (M)
- [ ] Step 2: four areas (People, Apps, Family, Security) and one merged Family page (M)

### Tier 2: next (should-haves)
- [ ] Console roles: groups mapped to pages, actions and OU scopes; several helpdesk rule sets (M)
- [ ] Linux broker parity on Samba AD: move, rename, delete, computers, attribute editor, queries, import (L-XL)
- [ ] Forward-auth endpoint for Traefik, nginx and Caddy with group rules and headers (M)
- [ ] Security posture page: krbtgt age, admin count, delegation, LAPS coverage, MachineAccountQuota, recycle bin (M)
- [ ] Health page: clock skew, certificate expiry, mail, policy errors, broker version (M)
- [ ] Remember this device for up to 30 days, listed with sessions (S-M)
- [ ] SMS gateway (Twilio-compatible) for recovery codes, and email, push or SMS code as a sign-in second factor per group (S-M)
- [ ] Access rules: group, app and network decide MFA, passkey or deny (M)
- [ ] Schedule any saved query or report by email with a CSV (S-M)
- [ ] Access reports: who has access to what (person, transitive groups, apps), group nesting, what each admin can do, failed sign-in trend (M)
- [ ] Revert a change from History (before-values, secrets excluded) (M)
- [ ] Time-bound group membership ("for 2 hours", "until Friday") (M)
- [ ] Scheduled actions: start date, end date, disable on a date (M)
- [ ] Onboarding wizard: template, invite, groups, welcome mail (S-M, after invites)
- [ ] Children ask for more time; parents approve from their phone (S-M)
- [ ] Parents turn a kid's app access on or off (M)
- [ ] Guest accounts with a sponsor and an expiry; people can deactivate their own account (M)
- [ ] "Set up my household" button for OUs and groups on any directory (S-M)
- [ ] "Update broker" button with a fresh admin sign-in; tolerate one minor version of skew (M)
- [ ] Export, import and diff of settings without secrets (S-M)
- [ ] Read-only scoped admin API on the OIDC client credentials (M); writes stay propose-and-approve (Later)
- [ ] Throttle dashboard: list and clear throttled people and addresses (M)
- [ ] Protect-from-deletion toggle on existing objects (S)
- [ ] POSIX attributes and SSH public keys, with self-service keys (M)
- [ ] proxyAddresses editor with a uniqueness check (S-M)
- [ ] Domain join help with an offline join blob for SHIP Directory full-DC users (S-M)
- [ ] LDIF users and groups import into SHIP Directory, to move from lldap, OpenLDAP or Synology (M)
- [ ] Windows sign-in screen: docs and a kiosk link for forgotten passwords (S)
- [ ] Localize user pages and emails, then the console (L)
- [ ] Publish a threat model; ZAP and OpenID conformance runs in CI; invite an external security review (S-M)
- [ ] "Who changed it" in History from the DC's security events (M)
- [ ] Second broker on another DC with failover (L)
- [ ] SAML 2.0 identity provider (L)
- [ ] Webhooks as a notification channel for Discord, Slack, Teams and Home Assistant (S-M, with alerts)

### Tier 3: later (nice to have)
- [ ] Account expiry reminders (S)
- [ ] Passphrase suggestions for everyone (S)
- [ ] Password reminders default to the whole domain (S)
- [ ] Per-app re-sign-in checklist after a password change (S)
- [ ] Read-only LDAP filter search, an ADUC-style Find dialog in the query editor, and LDIF import in the console (S, M)
- [ ] Copy as PowerShell on change dialogs (M)
- [ ] Read-only DC health, replication, DNS, GPO and gMSA views (M each)
- [ ] Password audit tool on the DC: weak, shared and breached passwords (M)
- [ ] Extra password rules per group or OU (S-M)
- [ ] Dynamic groups from a saved query, with preview (M)
- [ ] Access reviews with owner confirmation and CSV evidence (M)
- [ ] Device authorization grant for TVs and CLIs (S-M)
- [ ] Sign in with Google or any OIDC provider, with explicit linking (M)
- [ ] Local sign-in risk signals that only raise requirements (M)
- [ ] Trusted-contact recovery: a parent approves (M)
- [ ] Outbound SCIM to connected apps (L)
- [ ] Inbound SCIM and HR-driven provisioning: create, change and disable accounts from an HR system or CSV feed (XL)
- [ ] Setup nudges direct LDAP users towards the Linux broker, which keeps the directory credential off the portal (S)

### Won't build (say so in the docs)
- Multiple domains, forests or tenants (run two instances)
- MDM, device trust and desktop agents
- A RADIUS server (document FreeRADIUS or NPS against the directory)
- A Windows credential provider for now (needs code signing; revisit later)
- Password sync to app-local stores (apps should sign in with SHIP instead)
- A DC password filter that enforces SHIP's own password rules (document Lithnet Password Protection). A password notification package for Microsoft 365 sync is a separate item under the Entra Connect goal, pending its own risk review
- A multi-instance portal

## Waiting on Josh (decisions or reviews)
- [ ] Upload the social preview image in the repo settings

## Done recently
- [x] (docked) The same site is recognized by the Public Suffix List, so pairing your own portal starts with everything working inside it ([SHIP #482](https://github.com/joshlove007/SHIP/pull/482), SH-01) [M2]
- [x] (docked) No sideways scroll bar, Home goes on to a useful page, and "Signed in as" stands there once, and "My family" is in the host's bar for parents ([SHIP #487](https://github.com/joshlove007/SHIP/pull/487), SH-17, SH-22, SH-24, SH-46) [M2]
- [x] (docked) Cards read side by side and keep their height, and framed pages don't wait for the list of portals ([SHIP #484](https://github.com/joshlove007/SHIP/pull/484), [SHIP #483](https://github.com/joshlove007/SHIP/pull/483), SHIP's half of SH-16, part of SH-26) [M2]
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
