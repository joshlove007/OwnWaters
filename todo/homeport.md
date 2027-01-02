# HomePort todo

Links go to [joshlove007/HomePort](https://github.com/joshlove007/HomePort). A ticked item is merged.

## Now (in progress)
- [ ] (docked) Connect SHIP: one button and one approval in each app, for docking, sign-in and people together, with no addresses or secrets to copy, no Finish, and a place on HomePort's setup list ([HomePort #405](https://github.com/joshlove007/HomePort/pull/405), SH-02, SH-04, SH-08, SH-10, SH-11; contract C29: [OwnWaters #60](https://github.com/joshlove007/OwnWaters/pull/60); Dock 1.7: [OwnWaters-Dock #10](https://github.com/joshlove007/OwnWaters-Dock/pull/10)) [M1] [M2]
- [ ] (docked) Long page titles and names stay readable, and the certificates and speed test pages write dates like the rest ([HomePort #418](https://github.com/joshlove007/HomePort/pull/418), the rest of SH-41 and SH-43) [M2]
- [ ] Fewer database reads on Account, Users and other pages that do many (built, waits for [#396](https://github.com/joshlove007/HomePort/pull/396))
- [ ] One way in while stored settings can't be read ([#396](https://github.com/joshlove007/HomePort/pull/396))
- [ ] Drag to first place with a finger, no empty pane after Try again, and long addresses on the Gate page ([#410](https://github.com/joshlove007/HomePort/pull/410))
- [ ] One alert when SHIP refuses the secret from Connect SHIP ([#414](https://github.com/joshlove007/HomePort/pull/414))
- [ ] Gate apps: the "Confirm it's you" question says what opens ([#415](https://github.com/joshlove007/HomePort/pull/415))

## Next (before suite v1)
- [ ] Logbook: add `io.rigging.*` test vectors to `docs/vectors/`, from one real example per type that Rigging sends, with example names [S]
- [ ] Turn off LDAP password sign-in once SHIP is linked, so HomePort holds no directory credential (while HomePort follows SHIP, people already sign in with SHIP only, [#308](https://github.com/joshlove007/HomePort/pull/308); still to decide: whether the directory's lookup account can go too) [M1]
- [ ] Profile photos from SHIP for people who sign in through SHIP: end-to-end check with SHIP (HomePort's side is done: AvatarSync caches SHIP's `picture` at sign-in) [M1]
- [ ] Read "recovery set up" and "MFA enrolled" from SHIP's claims for the user badges (the password expiry reminder is done, [#224](https://github.com/joshlove007/HomePort/pull/224)) [M1]
- [ ] SHIP surfaces and status on Account, Security and the Users list: end-to-end check with SHIP (HomePort's side is done, [#175](https://github.com/joshlove007/HomePort/pull/175), [#178](https://github.com/joshlove007/HomePort/pull/178), [#315](https://github.com/joshlove007/HomePort/pull/315)) [M2]
- [ ] Gated docking for Rigging, with its sections, badges and search in HomePort's menu: end-to-end check (HomePort's side is done, [#199](https://github.com/joshlove007/HomePort/pull/199), [#203](https://github.com/joshlove007/HomePort/pull/203)) [M2]
- [ ] Add app opens Rigging's rig form in place: end-to-end check once Rigging declares the `rigging.wire` surface (HomePort's side is done, [#222](https://github.com/joshlove007/HomePort/pull/222)) [M2]
- [ ] Rigging's DNS and certificate status next to the wildcard self-check in the tab editor (waits on Rigging) [M2]
- [ ] Gate pages show Rigging's "reachable another way" flag for each app (waits on Rigging)
- [ ] The gate API for Rigging: the contract is agreed ([#296](https://github.com/joshlove007/HomePort/pull/296)), building it is next ([#276](https://github.com/joshlove007/HomePort/issues/276), section 8)
- [ ] Admin API: the address and network settings, the last part of [#280](https://github.com/joshlove007/HomePort/issues/280)
- [ ] Decide whether announcements need a stable by-key route in the admin API (from [#198](https://github.com/joshlove007/HomePort/pull/198))
- [ ] Try "Confirm with your provider" against a real Entra tenant ([#258](https://github.com/joshlove007/HomePort/issues/258))

### Docked: SHIP and HomePort as one app, still open
From a UX review of SHIP docked in HomePort. SH numbers are its findings; S, M and L are the size. What HomePort could do alone is done or under "Now", so each of these waits for something.

Waits for SHIP:
- [ ] (docked) Cards say when they ask something (`dock:dialog`), so HomePort can dim its buttons (S, SHIP's half of SH-31; HomePort's half: [HomePort #406](https://github.com/joshlove007/HomePort/pull/406)) [M2]
- [ ] (docked) Search finds SHIP's people too, when that's allowed: SHIP offers it while pairing (M, SH-37; HomePort's own people: [HomePort #382](https://github.com/joshlove007/HomePort/pull/382)) [M2]
- [ ] (docked) One short "Sign in to SHIP" for the whole page, never a sign-in form under somebody else's name: a card that only says it needs a sign-in (M, SH-38) [M1]
- [ ] (docked) Setting up an authenticator in SHIP during the sign-in and coming back: end-to-end check with SHIP (S, SH-27; HomePort's half: [HomePort #378](https://github.com/joshlove007/HomePort/pull/378)) [M1]

Waits for the Dock spec:
- [ ] (docked) Escape closes a card from inside SHIP's part too: there's no message for it yet (S, the rest of SH-45) [M2]
- [ ] (docked) SHIP hears that it was undocked (S, the rest of SH-42) [M2]
- [ ] (docked) One SHIP frame for all the cards on a page: says who a card is showing (M, the rest of SH-16) [M2]
- [ ] (docked) The same `color-scheme` on card frames, written down for every host (S, SH-47; HomePort does it: [HomePort #386](https://github.com/joshlove007/HomePort/pull/386)) [M2]

Waits for a decision or a design:
- [ ] (docked) One confirm holds for a while in both apps, by the suite's "Confirm it's you" standard, once the suite decides whether it may (M, HomePort's half of SH-30; HomePort's own setting: [HomePort #362](https://github.com/joshlove007/HomePort/pull/362)) [M2]
- [ ] (docked) One Admin, one Users list, one set of words, and a simple "Add a person" that opens in place (L, waits for Josh, SH-20, SH-21, SH-34; first step: [HomePort #370](https://github.com/joshlove007/HomePort/pull/370); both apps) [M2]
- [ ] (docked) One Security page without boxes in boxes, one way to change the password, and a clear answer to which two-factor code counts (M, design first, SH-23; both apps) [M2]

## Later (after suite v1)
- [ ] The gate as a full reverse proxy, the rest ([#276](https://github.com/joshlove007/HomePort/issues/276)): several host names and redirects per app, path rewriting, several backends, rate limits, traffic per app, TCP and UDP, and updates without downtime
- [ ] The optional parts of Dock 1.3: passkeys inside the frame, and sign-in in the tab chosen from the app's `fullApp` report ([#266](https://github.com/joshlove007/HomePort/issues/266))
- [ ] Tab dots: Off for a container that was stopped on purpose (needs a contract with Rigging)
- [ ] Settings: basic and advanced, one way to save, and search inside them
- [ ] People change their own email address
- [ ] Further translations beyond the i18n scaffolding
- [ ] Dock helper script for third-party apps and a "Test a docked app" page
- [ ] Signed webhooks for other HomePort events, after the Logbook
- [ ] Personal favourites, per-user tab order and group boards
- [ ] Passkeys for local sign-in and admin step-up
- [ ] Access requests with owner approval
- [ ] HomePort SSO plugin for Jellyfin: refresh a stale server address on older hand-offs, with the next plugin release

## Waiting on Josh (decisions or reviews)
- [ ] Rename "Gate" to "App access", then rework the page (apps first, a wildcard checklist, import in the side panel with a reason when Apply is disabled, a phone layout)
- [ ] Multi-domain directories: refuse a `DOMAIN\name` from another domain, or send it to that domain's controller
- [ ] Jackett and Prowlarr "send": Co-Admins and Admins, or Admins only
- [ ] Organizr parity freeze: confirm it covers invite provisioning and the Plex, Jellyfin, Emby and FTP sign-in backends
- [ ] Product choices: a WebAuthn package for passkeys, and the UI design for favourites and group boards
- [ ] Bigger redesigns from the UX review: one place for an app, setup steps that do the work, pairing the suite with one code, and Rigging doing the steps on the host
- [ ] Update notices: should a same-commit image rebuild count as an update ([#179](https://github.com/joshlove007/HomePort/pull/179))
- [ ] Should the Organizr-compatible forward-auth routes also take `app=`, so an app's rules replace the group check there? `/auth/check?app=` already does this, so it may not be worth it (from [#192](https://github.com/joshlove007/HomePort/pull/192))

## Done recently
- [x] (docked) Open a person in Users with the keyboard, and small fixes on the people and SHIP pages: cards that fit a phone, numbered setup steps, a font that loads sooner ([HomePort #403](https://github.com/joshlove007/HomePort/pull/403), HomePort's half of SH-45) [M2]
- [x] (docked) While SHIP asks something inside a card, HomePort dims its own buttons, by Dock 1.8's `dock:dialog` ([HomePort #406](https://github.com/joshlove007/HomePort/pull/406), HomePort's half of SH-31) [M2]
- [x] (docked) A new link from a docked app waits until the card it belongs to is allowed, also when an Admin leaves that card unticked (Dock 1.8.1, §11.5, [HomePort #407](https://github.com/joshlove007/HomePort/pull/407)) [M2]
- [x] One editor opens at a time, however often its button is pressed ([#412](https://github.com/joshlove007/HomePort/pull/412))
- [x] Logbook: contract 1.1, the "security weakened" event checked exactly with test vectors, "Rigging disconnected itself" when its token revokes itself, and loss reports and weakened settings as sentences ([#399](https://github.com/joshlove007/HomePort/pull/399), [#400](https://github.com/joshlove007/HomePort/pull/400), [#404](https://github.com/joshlove007/HomePort/pull/404), [#411](https://github.com/joshlove007/HomePort/pull/411))
- [x] Gate: every spelling of a path is tested against the rules ([#402](https://github.com/joshlove007/HomePort/pull/402))
- [x] Security alerts: the ones no switch turns off have places of their own in the queue, and so do those about new admins and lowered protection ([#409](https://github.com/joshlove007/HomePort/pull/409), [#413](https://github.com/joshlove007/HomePort/pull/413))
- [x] Old entries are also cleaned up on a server that's rarely on ([#416](https://github.com/joshlove007/HomePort/pull/416))
- [x] (docked) Docking SHIP doesn't lose your work: a failed Finish keeps the pairing, "Docked" always shows, Cancel brings back what was filled in, and "Needs setup" instead of "Problem" ([HomePort #372](https://github.com/joshlove007/HomePort/pull/372), SH-03, SH-05, SH-06, SH-09) [M2]
- [x] (docked) A person, Profile and Security show at once from what HomePort knows, and SHIP's card follows without moving the page ([HomePort #375](https://github.com/joshlove007/HomePort/pull/375), SH-16, HomePort's half of SH-26) [M2]
- [x] (docked) Signing out covers both apps ([HomePort #373](https://github.com/joshlove007/HomePort/pull/373), HomePort's half of SH-14; SHIP's half: [SHIP #486](https://github.com/joshlove007/SHIP/pull/486)) [M1]
- [x] (docked) HomePort and SHIP agree on what one site is, so pairing only asks when the two really differ ([HomePort #374](https://github.com/joshlove007/HomePort/pull/374), SH-07; SHIP's half: [SHIP #482](https://github.com/joshlove007/SHIP/pull/482), SH-01) [M2]
- [x] (docked) Users, Groups and Account read as one app, without "that's in SHIP" everywhere ([HomePort #370](https://github.com/joshlove007/HomePort/pull/370), first step for SH-20 and SH-34) [M2]
- [x] (docked) Plain text for every standard sign-in error, and setting up an authenticator in SHIP during the sign-in ([HomePort #378](https://github.com/joshlove007/HomePort/pull/378), SH-28, HomePort's half of SH-27) [M1]
- [x] (docked) Cards fit better: the row behind a card is up to date after a change, the right background, fields a person from SHIP can't use are hidden, a SHIP column that fits at 1280 px, one date style on the account pages and shorter titles ([HomePort #386](https://github.com/joshlove007/HomePort/pull/386), [HomePort #391](https://github.com/joshlove007/HomePort/pull/391), [HomePort #392](https://github.com/joshlove007/HomePort/pull/392), SH-32, SH-33, SH-35, SH-41, SH-43, SH-47) [M2]
- [x] (docked) "Users and groups from SHIP": a way back after making the Local account, each message once, and the changes for you first in the preview ([HomePort #386](https://github.com/joshlove007/HomePort/pull/386), SH-13) [M2]
- [x] (docked) One warning when SHIP offers no second factor, not "No MFA" on everybody ([HomePort #383](https://github.com/joshlove007/HomePort/pull/383), HomePort's half of SH-19; contract C12 `mfaAvailable`, [OwnWaters #62](https://github.com/joshlove007/OwnWaters/pull/62); SHIP's half: [SHIP #494](https://github.com/joshlove007/SHIP/pull/494)) [M2]
- [x] (docked) "Pair again" for Admins when SHIP no longer knows HomePort, and a question before undocking that says what stops working ([HomePort #379](https://github.com/joshlove007/HomePort/pull/379), SH-39, SH-42) [M2]
- [x] (docked) Ctrl+K finds HomePort's people, for Admins and Co-Admins ([HomePort #382](https://github.com/joshlove007/HomePort/pull/382), HomePort's half of SH-37) [M2]
- [x] (docked) Using HomePort keeps the SHIP sign-in alive, once it's turned on in SHIP ([HomePort #380](https://github.com/joshlove007/HomePort/pull/380), [HomePort #394](https://github.com/joshlove007/HomePort/pull/394), HomePort's half of SH-15; contract C30: [OwnWaters #64](https://github.com/joshlove007/OwnWaters/pull/64)) [M1]
- [x] Dock 1.4, host side: SHIP's group card, and links to an app's own pages for people, groups and connected apps ([#350](https://github.com/joshlove007/HomePort/pull/350)) [M2]
- [x] Link your own sign-in on the Account page ([#304](https://github.com/joshlove007/HomePort/pull/304))
- [x] Admin API: change settings by area, with sign-in last ([#330](https://github.com/joshlove007/HomePort/pull/330), [#341](https://github.com/joshlove007/HomePort/pull/341), [#367](https://github.com/joshlove007/HomePort/pull/367))
- [x] The rest of the UX review: docking an app ([#343](https://github.com/joshlove007/HomePort/pull/343)), seeing and reaching things ([#344](https://github.com/joshlove007/HomePort/pull/344)), first run, invites and user names ([#342](https://github.com/joshlove007/HomePort/pull/342)), pictures and wording ([#346](https://github.com/joshlove007/HomePort/pull/346)), confirming it's you ([#355](https://github.com/joshlove007/HomePort/pull/355)), and small helpers ([#349](https://github.com/joshlove007/HomePort/pull/349), [#352](https://github.com/joshlove007/HomePort/pull/352))
- [x] The gate's cards fit a phone, with long statuses on more lines ([#401](https://github.com/joshlove007/HomePort/pull/401))
- [x] The suite's shared look, from the library, with the `--hp-` variables kept for people's custom CSS ([#351](https://github.com/joshlove007/HomePort/pull/351), [#358](https://github.com/joshlove007/HomePort/pull/358))
- [x] (docked) Cards and tabs try again by themselves after SHIP restarts, and say so in plain words ([HomePort #364](https://github.com/joshlove007/HomePort/pull/364)) [M2]
- [x] (docked) "Confirm it's you" is a small box on the page that carries on where you were, once every 8 hours or as set per kind of change ([HomePort #362](https://github.com/joshlove007/HomePort/pull/362), SH-25)
- [x] Users and groups from SHIP, off until an Admin turns it on: a preview, a local copy kept up to date, account rules, a checklist to turn it on and off, SHIP's cards inside HomePort, and SHIP's second step for someone who lost their HomePort code ([#297](https://github.com/joshlove007/HomePort/pull/297), [#306](https://github.com/joshlove007/HomePort/pull/306), [#307](https://github.com/joshlove007/HomePort/pull/307), [#308](https://github.com/joshlove007/HomePort/pull/308), [#312](https://github.com/joshlove007/HomePort/pull/312), [#315](https://github.com/joshlove007/HomePort/pull/315), [#317](https://github.com/joshlove007/HomePort/pull/317), [#322](https://github.com/joshlove007/HomePort/pull/322), [#328](https://github.com/joshlove007/HomePort/pull/328)) [M1]
- [x] Confirming it's you before sensitive changes: the second factor is optional, single sign-on with a second step counts, a half-filled form stays, and it now covers two-factor set-up, account sign-in details and the sign-in settings ([#260](https://github.com/joshlove007/HomePort/pull/260), [#263](https://github.com/joshlove007/HomePort/pull/263), [#267](https://github.com/joshlove007/HomePort/pull/267), [#299](https://github.com/joshlove007/HomePort/pull/299), [#318](https://github.com/joshlove007/HomePort/pull/318), [#321](https://github.com/joshlove007/HomePort/pull/321), [#327](https://github.com/joshlove007/HomePort/pull/327))
- [x] Confirming it's you covers more admin settings, app sign-on, imports, exports and restores, tabs that lead to a new site and the gate's header rules, and Admins are told when a provider doesn't say when people signed in ([#329](https://github.com/joshlove007/HomePort/pull/329), [#334](https://github.com/joshlove007/HomePort/pull/334), [#335](https://github.com/joshlove007/HomePort/pull/335), [#336](https://github.com/joshlove007/HomePort/pull/336), [#331](https://github.com/joshlove007/HomePort/pull/331))
- [x] Homepage: HomePort says so when no tab shows it, with one click to fix it, and a widget is only OK once its app has answered ([#332](https://github.com/joshlove007/HomePort/pull/332))
- [x] Backups: restore from the ones HomePort makes itself, and a restart button that waits for HomePort to come back ([#333](https://github.com/joshlove007/HomePort/pull/333))
- [x] The suite glossary's words, and up/down dots that don't rely on colour alone ([#316](https://github.com/joshlove007/HomePort/pull/316))
- [x] People's names and backup passwords with accents work the same everywhere (the gate comes later), and web addresses with a host name that isn't valid are refused ([#337](https://github.com/joshlove007/HomePort/pull/337), [#338](https://github.com/joshlove007/HomePort/pull/338), [#339](https://github.com/joshlove007/HomePort/pull/339), [#340](https://github.com/joshlove007/HomePort/pull/340))
- [x] The error bar on admin pages lies above the menu and dialogs ([#310](https://github.com/joshlove007/HomePort/pull/310)), and updates of MudBlazor, QRCoder and Microsoft.IdentityModel ([#326](https://github.com/joshlove007/HomePort/pull/326))
- [x] HTTPS from HomePort itself, off until an Admin turns it on, with a check of everything HomePort connects to ([#311](https://github.com/joshlove007/HomePort/pull/311), [#319](https://github.com/joshlove007/HomePort/pull/319), [#323](https://github.com/joshlove007/HomePort/pull/323))
- [x] Certificates: HomePort keeps its own, chooses which address uses which, and has an API for Rigging to get and renew them (C26, [#288](https://github.com/joshlove007/HomePort/pull/288), [#302](https://github.com/joshlove007/HomePort/pull/302), [#305](https://github.com/joshlove007/HomePort/pull/305))
- [x] The gate as a reverse proxy, first steps: WebSockets and streaming proven by tests, custom headers per app with secret values, origin checks, and open connections that end when someone signs out or loses access ([#282](https://github.com/joshlove007/HomePort/pull/282), [#286](https://github.com/joshlove007/HomePort/pull/286), [#290](https://github.com/joshlove007/HomePort/pull/290), [#291](https://github.com/joshlove007/HomePort/pull/291), [#298](https://github.com/joshlove007/HomePort/pull/298), [#300](https://github.com/joshlove007/HomePort/pull/300))
- [x] Address and network settings on an admin page ([#285](https://github.com/joshlove007/HomePort/pull/285))
- [x] Dock 1.3 host rules, and section icons with a setting to hide them ([#287](https://github.com/joshlove007/HomePort/pull/287), [#293](https://github.com/joshlove007/HomePort/pull/293))
- [x] Docked apps: every section that fits is shown, and the keyboard keeps its place when one opens ([#294](https://github.com/joshlove007/HomePort/pull/294), [#320](https://github.com/joshlove007/HomePort/pull/320))
- [x] Up/down dots on tabs, and gated apps on the start page and in the launcher without a tab ([#284](https://github.com/joshlove007/HomePort/pull/284), [#303](https://github.com/joshlove007/HomePort/pull/303))
- [x] Signing in from a gated app's address and inside docked tabs ([#283](https://github.com/joshlove007/HomePort/pull/283))
- [x] Import from Organizr leaves HomePort's own accounts, tabs, bookmarks and groups alone ([#289](https://github.com/joshlove007/HomePort/pull/289), [#295](https://github.com/joshlove007/HomePort/pull/295))
- [x] First fixes from the UX review: invites, stale admin lists, bad tab addresses, refused switches, the Users table and page titles ([#268](https://github.com/joshlove007/HomePort/pull/268), [#272](https://github.com/joshlove007/HomePort/pull/272), [#273](https://github.com/joshlove007/HomePort/pull/273), [#275](https://github.com/joshlove007/HomePort/pull/275))
- [x] Accessibility pass and i18n scaffolding, with the header, launcher and skip links in French ([#205](https://github.com/joshlove007/HomePort/pull/205), [#206](https://github.com/joshlove007/HomePort/pull/206), [#245](https://github.com/joshlove007/HomePort/pull/245), [#269](https://github.com/joshlove007/HomePort/pull/269), [#271](https://github.com/joshlove007/HomePort/pull/271))
- [x] Pages no longer fail when the database is slow or someone clicks on early ([#309](https://github.com/joshlove007/HomePort/pull/309), [#314](https://github.com/joshlove007/HomePort/pull/314))
- [x] Security alerts: urgent ones go before waiting retries, and a channel that hangs no longer holds up the others ([#313](https://github.com/joshlove007/HomePort/pull/313), [#324](https://github.com/joshlove007/HomePort/pull/324))
- [x] API tokens: compact rows and editable pages, service tokens that never expire within network limits, and revoked tokens that stay revoked after a restore ([#255](https://github.com/joshlove007/HomePort/pull/255), [#270](https://github.com/joshlove007/HomePort/pull/270), [#274](https://github.com/joshlove007/HomePort/pull/274), [#301](https://github.com/joshlove007/HomePort/pull/301))
- [x] Rigging can apply its own changes without approval, once an Admin allows it ([#254](https://github.com/joshlove007/HomePort/pull/254))
- [x] Portal-mode API, and the unused navigation preference hidden in front door only mode ([#212](https://github.com/joshlove007/HomePort/pull/212), [#213](https://github.com/joshlove007/HomePort/pull/213))
- [x] The design tokens page points to OwnWaters ([#325](https://github.com/joshlove007/HomePort/pull/325))
- [x] Example names in docs and tests, with a check for private names ([#281](https://github.com/joshlove007/HomePort/pull/281))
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
