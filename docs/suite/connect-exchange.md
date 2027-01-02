# Connect SHIP (C29)

Version 1. Owner: SHIP (it grants). User: HomePort (it asks). Written by HomePort.

One **Connect SHIP** in HomePort sets up docking, sign-in and people together. An admin approves once in HomePort and once
in SHIP, and copies nothing between the two. This page is the whole contract for it: what travels, what **Allow** grants,
the exact answers when something is wrong, and how to undo it.

It builds on contracts that stay as they are: the [Dock protocol](https://github.com/joshlove007/OwnWaters-Dock) from
revision 1.7.0 (C1, the pairing), the [sign-in profile](sign-in-profile.md) (C10), SHIP's OIDC provider (C11) and the
directory feed (C24). A Dock pairing carries no secret, on purpose. That stays true: this is a **separate, optional part**
next to the pairing, and other Dock apps and hosts need none of it.

MUST, SHOULD and MAY are as in RFC 2119. Status: a contract, not built yet in either app.

| Word | Means |
|---|---|
| **Portal** | HomePort, by its exact origin, for example `https://home.example.com`. The same value as Dock's `host_origin` |
| **SHIP's address** | The origin the admin typed and saw in HomePort, for example `https://ship.example.com` |
| **The registration** | HomePort's sign-in client in SHIP (C11): its client ID, addresses, scopes and secret |
| **The attempt** | One press of **Continue to SHIP**: one SHIP address, one Dock `state`, one verifier, at most one code |
| **Same site** | Dock §13.1's list rule, decided by each app for itself. "Not known" counts as no |

## 1. The steps

1. HomePort's admin enters SHIP's address, chooses what to connect, confirms it's them and presses **Continue to SHIP**.
2. HomePort makes a **verifier** and keeps it on its server. It opens SHIP's pairing page at the top level, with the Dock
   parameters and the ones in §3.
3. A SHIP admin sees one page with everything HomePort asked for, changes what they like, and presses **Allow**. SHIP
   asks them to confirm it's them.
4. SHIP sends the browser back with the Dock return and a **one-time code**.
5. HomePort's server swaps the code and the verifier for the sign-in secret, directly with SHIP's server (§5).
6. HomePort runs Dock's own check, saves the docked tab, turns on sign-in, and reads the people (§6).

The code alone is worth nothing: it needs the verifier, which never leaves HomePort's server until step 5.

## 2. When it may be used

HomePort MUST ask for the sign-in and people parts, and SHIP MUST grant them, only when all of these hold. Each app
checks for itself what it can tell, and never takes the other's word:

- Both addresses are https.
- They're on the same site. Dock §13.1 says how to date the suffix list, that it's outdated after 365 days or
  without a date, and that the app warns its admin from 180 days on.
- SHIP runs with its broker. Without it (direct LDAP mode) SHIP can't sign people in to other apps, so only docking is possible.
- SHIP was opened at its own public address, the one its issuer uses, and any issuer already set is exactly that.

When one doesn't hold, **docking alone still works**: SHIP's page leaves the other parts out, says why in one plain
sentence, and answers as §4 says. For a portal on another site it also warns, as Dock asks. An admin who wants sign-in or
people anyway sets them up by hand in both apps' detailed settings, as before this contract.

**How HomePort knows SHIP supports it** (added 2027-01-01). A SHIP that speaks version 1 MUST list it in its OpenID
discovery document as `"ownwaters_connect_versions_supported": [1]`, and only while its exchange (§5) is live; in
direct LDAP mode it lists nothing. Before it offers Connect, HomePort reads `/.well-known/openid-configuration` from
SHIP's address, the one the admin typed, under the same rules as the exchange call (§5, "HomePort MUST"): https with the
certificate checked, no redirects followed, no cookies or credentials, none of the addresses Dock §11.4 refuses, at most
64 KiB and 15 seconds. It offers Connect only when that member is a list that holds `1`.
- Without the member, or with a list that lacks `1`, HomePort treats SHIP as an older one (§13) and offers docking alone.
  It never probes the exchange to find out.
- When the read gets no answer, HomePort says it couldn't reach SHIP and offers Try again, with docking alone meanwhile.
- This read only decides whether Connect is offered. HomePort takes nothing else from it: not the issuer, not an address,
  not what §2's checks decide. It never stands in for the discovery read and issuer check after the exchange (§5), which
  always happen.

## 3. What HomePort sends

HomePort adds these to Dock's pairing start (Dock §10.2). A SHIP that doesn't know them ignores them and pairs as usual.

| Parameter | Value |
|---|---|
| `connect_version` | `1` |
| `connect_want` | `sign-in`, or `sign-in people` (separated by one space). People can't be asked for alone: the feed uses the sign-in registration (C24). SHIP ignores words it doesn't know |
| `connect_challenge` | `BASE64URL(SHA256(ASCII(verifier)))` without padding: 43 characters. Always S256, there is no other method |
| `connect_callback` | The path of HomePort's sign-in callback, for example `/api/v2/oidc/ship/callback` |
| `connect_signed_out` | The path SHIP may send people to after signing out, for example `/signed-out` |
| `connect_logout` | The path of HomePort's back-channel logout, for example `/api/v2/oidc/ship/backchannel-logout` |

- **The verifier** is 43 to 128 characters from `A-Z a-z 0-9 - . _ ~`, with at least 256 random bits (C10 §3), new for
  every attempt. It MUST NOT go through the browser in any form: not in an address, page, cookie, script or message.
  HomePort keeps it with the attempt, bound to the same admin, session, SHIP address and `state`, for as long as the
  attempt lives, and never logs it.
- **The three paths** are paths only, 1 to 200 characters. They start with `/`, have no `//`, and use only
  `A-Z a-z 0-9 - . _ ~ /`, with no segment that is `.` or `..`. So there's no scheme, host, query, fragment or percent
  sign. Unlike Dock's `host_tab`, which is only a hint, SHIP registers these. It joins them to `host_origin` itself, so
  HomePort can't name another site. HomePort's own sign-in MUST use exactly these three addresses. If HomePort's sign-in
  would run at another origin than `host_origin`, HomePort doesn't ask.
- Each parameter is sent once. If one is missing, sent twice or breaks its rule, SHIP treats the sign-in and people parts as
  not possible, answers `connect_result=error`, and can still pair.
- SHIP carries all of them through its own sign-in, and checks them again when the admin answers.
- With `gated=1` SHIP answers as Dock says, `result=denied`, with no `connect_*`.

## 4. SHIP's page and Allow

### The page

SHIP shows **one page** for the docking and this contract together. It MUST:

- follow every Dock rule for an approval page: top level, never framed, a signed-in SHIP admin, a POST protected against
  cross-site requests;
- show the portal's address as the most prominent thing on it;
- show each of these on its own line: docking and what it may do, who may sign in, which groups HomePort may read,
  whether HomePort may read people, both sign-out directions, and Dock's wish for everything. Each can be changed, and
  all but docking can be left out. Without docking the answer is Dock's `denied`;
- say what will change when a registration already exists (§8);
- never call signing out of both "on" while SHIP can't yet send back-channel logout. It then says what does work.

**Allow always asks to confirm it's them,** whatever SHIP's "Confirm it's you" setting says. It's one of the flows with a
confirmation of their own that the [standard](confirm-its-you.md) allows. A confirm or sign-in made on SHIP **after this
request arrived** counts, so nobody is asked twice; an older one never does. Looking at the page changes nothing.

### What Allow grants

This list is closed. SHIP MUST grant nothing outside it, whatever the request says:

| Part | Exactly |
|---|---|
| Docking | The Dock pairing the admin approved, as Dock says |
| Sign-in | One confidential registration, with exactly `connect_callback`, `connect_signed_out` and `connect_logout` on the portal's origin, the scopes `openid`, `profile`, `email` and, only with at least one group chosen, `groups`; who may sign in and which groups HomePort may see, as the admin left them. An existing registration also keeps what §8 says |
| People | Read-only `ship.directory.read` for that same registration (C24). Only with at least one group chosen |
| The issuer | Set to SHIP's own public address when none was set. Never changed when one was |

- It never grants a write to the directory, SHIP's settings or anyone's account, an admin role in either app, or
  anything about another app's registration.
- SHIP suggests groups, and the admin decides. SHIP never adds a group by itself later.
- **Who becomes Admin in HomePort isn't part of this.** HomePort asks it separately, with the names, and never picks the
  group (§6).
- Docking counts at Allow. **Sign-in and people count only once the exchange succeeds.** Until then SHIP keeps what the
  admin approved as a pending approval, and there's no new secret, no changed registration and no feed. If the exchange
  never comes, the pending approval is dropped and everything is as it was.
- The pending approval is **fixed at Allow**. It's kept and applied by the part of SHIP that owns the app registry (the
  broker), not by the web tier's say-so, so nothing sent at the exchange can add to it.

### The return

SHIP answers with Dock's return, and adds `connect_result` exactly when the start carried `connect_version` and Dock's
`result` is `allowed`:

| `connect_result` | Means | `connect_code` | HomePort says |
|---|---|---|---|
| `allowed` | Approved. Swap the code now | Yes | (goes on) |
| `declined` | The admin allowed docking only | No | Docked. SHIP's admin left sign-in and people out |
| `no-broker` | SHIP runs without its broker | No | Docked. Sign-in and people need the SHIP broker |
| `other-site` | Not both https on the same site, or not known | No | Docked. The two addresses aren't on the same site |
| `wrong-address` | SHIP wasn't opened at its public address, or its issuer is another one | No | Docked. Use the address SHIP shows in its settings |
| `unsupported` | SHIP doesn't speak this `connect_version` | No | Docked. Update SHIP or HomePort |
| `error` | Anything else | No | Docked. SHIP couldn't set up sign-in. Try again |

- When several apply, SHIP uses the first of: `unsupported`, `no-broker`, `wrong-address`, `other-site`, `error`, `declined`.
- **With `allowed`, and only then, SHIP also sends `connect_issuer`:** its issuer, exactly as in its discovery document and
  ID tokens, URL encoded, for example `connect_issuer=https%3A%2F%2Fship.example.com`. SHIP takes it from its own
  settings, never from the request.
- With Dock's `denied` or `error` there are no `connect_*` parameters, and nothing was approved.
- HomePort treats a missing `connect_result` as a SHIP without this contract ("Docked. Update SHIP to connect sign-in and
  people"), and an unknown one, or `allowed` without a code, as `error`.

**The code** is 43 characters of base64url: 256 random bits, new for every Allow. SHIP keeps only its SHA-256, with
its own issuer, the challenge, the portal's origin and the pending approval. It MUST live **2 minutes at most** from the moment SHIP
makes it, right after the confirm, whatever the pairing's own 10 minutes say, and works once. A new Allow for the same portal, unpairing it, or Disconnect (§9) ends any
earlier code and pending approval for it. SHIP keeps no code across a restart.

HomePort accepts the return as Dock §10.4 says: the same admin and session, a live `state`, once. A code without that is
ignored. The `state` alone picks the attempt, and with it the SHIP address and the verifier.

**Which SHIP answered** (the mix-up defence of RFC 9207). Before it does anything else with an `allowed` return, HomePort
MUST check that `connect_issuer` is there once and is exactly the SHIP address of **that attempt**, compared as strings after
URL decoding. If it isn't, HomePort MUST NOT make the exchange, with any SHIP. It drops the code and the verifier, ends
the whole attempt with nothing saved, the docking included, audits it and says "The answer came from another SHIP". Without this, a
SHIP that an admin was tricked into could pass the browser on to the real one, and be handed the real one's code together with
the verifier.

The page it arrives on sends `Referrer-Policy: no-referrer` and `Cache-Control: no-store`, and HomePort takes the
code out of the address bar at once. Neither app writes the code to a log, access logs included.

## 5. The exchange

HomePort's server makes this call as soon as the browser is back, before anything else, because the code is short-lived.

```http
POST /api/connect/v1/exchange HTTP/1.1
Host: ship.example.com
Content-Type: application/json
Accept: application/json

{ "version": 1, "code": "<connect_code>", "verifier": "<verifier>", "portal": "https://home.example.com" }
```

### HomePort MUST

- Make the call only after the `connect_issuer` check in §4.
- Call only SHIP's address, the one the admin typed and saw, kept with the attempt. Never an address from the return, the
  manifest or an answer.
- Use https with the certificate checked, follow **no redirects**, send no cookies or other credentials, and refuse the
  addresses Dock §11.4 refuses.
- Read at most 64 KiB, and give up after 15 seconds in all.
- **Send it once.** Its HTTP client MUST NOT repeat it by itself. §7 lists the only cases in which HomePort may send the same
  code again.

### SHIP checks, in this order

The body is a JSON object of at most 8 KiB with those four members, each once, `version` a number and the rest strings.
SHIP ignores members it doesn't know.

| # | When | Answer | The code afterwards |
|---|---|---|---|
| 1 | This address sent too many refused calls (below) | `429` `rate_limited`, with `Retry-After` in seconds | As it was |
| 2 | Not a JSON object as above, or too large | `400` `invalid_request` | As it was |
| 3 | `version` isn't `1` | `400` `unsupported_version` | As it was |
| 4 | The code **was already used** and the verifier is right, also after its 2 minutes and whatever `portal` says | `400` `already_used` | Used. **The secret it gave is revoked** |
| 5 | The code is unknown or has expired, it was made under another issuer than SHIP's present one, `portal` isn't exactly the approved one, or the **verifier is wrong**, also for a used code | `400` `invalid_grant` | As it was |
| 6 | What Allow was based on changed since: the approving person is no longer a SHIP admin, or the registration or issuer was edited | `409` `changed` | Used up. Nothing is applied |
| 7 | SHIP can't finish now, and is sure it applied nothing | `503` `temporarily_unavailable`, with `Retry-After` in seconds | As it was |
| 8 | SHIP can't tell whether it applied it | `500` `server_error` | Used up |
| 9 | Otherwise | `200` (below) | Used |

- Every refusal is `{ "error": "<the word above>" }` and nothing more. It never says which part of row 5 was wrong.
- Every answer is `application/json` with `Cache-Control: no-store`, sets no cookie, carries no CORS header and is never a
  redirect. The path answers only `POST`. SHIP in direct LDAP mode answers `404`, and SHIP whose broker is only
  away for now answers row 7.
- The verifier is compared by its SHA-256, in constant time.
- **A wrong verifier is only refused and rate-limited.** It never uses the code up, revokes anything or tells the caller
  whether the code exists. Otherwise somebody who saw the code in a browser's history could break the connection.
- **A second use with the right verifier** means somebody else has both values, or HomePort broke the rule above. SHIP
  MUST revoke the secret that code gave, end that registration's feed and access tokens, audit it and raise its security alert. The
  registration itself stays, without a working secret. If that secret was already replaced, the newer one stays.
  SHIP remembers a used code for at least 10 minutes after Allow, and row 4 holds for all of that time, not only for the
  2 minutes in which the code could be used.
- Two calls with the right values at the same moment: exactly one is the first. The other is a second use.
- **Rate limit:** 10 refused calls (rows 2 to 5) a minute from one address. A limit shared by all callers MUST NOT refuse a
  call with a live code and its right verifier. When SHIP sees only a proxy's address for everybody, the limit for that
  address is a shared one.

### The answer

```json
{
  "version": 1,
  "issuer": "https://ship.example.com",
  "portal": "https://home.example.com",
  "client": {
    "id": "homeport",
    "secret": "<new secret>",
    "redirectUri": "https://home.example.com/api/v2/oidc/ship/callback",
    "signedOutUri": "https://home.example.com/signed-out",
    "backChannelLogoutUri": "https://home.example.com/api/v2/oidc/ship/backchannel-logout"
  },
  "scopes": ["openid", "profile", "email", "groups"],
  "people": true,
  "fullApp": true,
  "groups": ["Admins", "Family"]
}
```

| Member | Rule |
|---|---|
| `issuer` | SHIP's issuer, exactly as in its discovery document and ID tokens |
| `portal` | The approved portal's origin |
| `client.id` | SHIP chooses it: `homeport` when that's free, or the existing registration's |
| `client.secret` | **Always new**, made by SHIP for this exchange, at least 256 random bits. SHIP stores only its hash and never shows it again |
| the three addresses | As registered |
| `scopes` | What the registration may ask for at sign-in |
| `people` | `true` when the feed is on for it |
| `fullApp` | Whether everything works inside this portal now, as SHIP stored it (Dock §12.2). Missing or not a boolean means not known, and shows as off |
| `groups` | The names HomePort may see. Empty without the `groups` scope |

SHIP applies the pending approval and the new secret **together or not at all**, and answers `200` only after both are saved. An
older secret of the same registration stops working at that moment, not at Allow.

### HomePort checks the answer

Before it saves anything, HomePort MUST check that: the status is `200` and the type is JSON; `version` is `1`; `issuer` is
exactly SHIP's address; `portal` is exactly its own origin; the three addresses are exactly the ones it asked for;
`scopes` has `openid` and nothing outside `openid`, `profile`, `email` and `groups`; `people` is `false` when it didn't ask
for people; and `client.id` and `client.secret` are there. It ignores members it doesn't know.

It then reads SHIP's discovery document, as for any provider, and its `issuer` MUST be the same too. When that read only
fails to get an answer, HomePort keeps the secret with the attempt, saves nothing else, and repeats the read.

If a check fails, HomePort throws the secret away, changes none of its sign-in settings, audits it and says "SHIP's answer
didn't match". A refusal (not `200`) is handled by §7 instead. When the answer was a `200` that failed any other check
here, or the discovery document's `issuer` differs, HomePort also saves nothing else from the attempt, the docking
included.

HomePort stores the secret as it stores any provider secret. It MUST NOT appear in a page, log, backup in clear text,
API answer or message to the browser.

## 6. What HomePort does with it

- **Sign-in:** turns "Sign in with SHIP" on with the new values, and signing out of both as far as SHIP supports it. The
  other ways to sign in stay as they are.
- **Existing accounts:** Connect MUST NOT turn on linking of existing Admin or Co-Admin accounts, nor any automatic
  linking by a user name or email that isn't verified. When the SHIP is a new one for HomePort, it also turns off such linking
  left from an earlier SHIP. An existing Admin or Co-Admin is linked only by a **separate tick with that person's name**,
  shown with the SHIP account it would belong to, or by that person signed in to HomePort. Nothing is ticked
  beforehand. Until then, a SHIP sign-in that claims the same user name or email gets neither that account nor its rights.
- **People:** on a **new install that has its Local account**, HomePort may start following SHIP's people right away.
  In every other case it reads them, shows who is new, who changes and who would lose access, and waits for a click.
- **Admins:** HomePort asks which SHIP group becomes Admin, lists the people who get it, and needs its own tick. No answer
  means nobody becomes Admin through SHIP. Being linked never makes somebody Admin by itself.
- **Docking:** Dock's own check and grants, exactly as without this contract. "Everything in HomePort" shows as on
  only when Dock's check passed **and SHIP itself says so**, server to server in `fullApp` above, or in its docked tab's own `dock:hello`.
  The `fullApp` in the browser's return can be edited, so it's never enough.
  HomePort MUST NOT treat the `fullApp` in the exchange's answer as wider than what SHIP's Allow page showed its admin
  and what Dock's check allows. It never turns framing on or widens it by itself, and it only decides whether the option
  shows as on. What `dock:hello` may say and do stays as in Dock.
- Each part stands alone. HomePort shows what's done and what isn't, each open part with its own button. The exceptions
  are an answer from another SHIP (§4), a `200` exchange answer that didn't match (§5, P6), `already_used` (§7), and an
  unreadable answer (below): they end the whole attempt. So HomePort saves the docked
  tab from an attempt only once the exchange has its final answer (any outcome HomePort won't retry: a lost answer or a `500` included, and a code whose 2 minutes for sending it again are over with no request still waiting for its answer), or once the attempt has no exchange at all (docking
  alone). Dock's check may run before that; only the saving waits.
- A lost answer means none came complete: the connection ended or timed out, or the body went past 64 KiB (§7's "no
  complete answer" row). An unreadable answer is a `200` or `400` with a JSON type that came complete but can't be read
  in full (broken characters, a member twice, nested too deep). Only those two statuses can carry a success or
  `already_used`, so an unreadable one ends the whole attempt. Any other status, and a body that isn't JSON on a status other than `200`, stays with §7. A `200` that isn't JSON fails §5's first check, so it ends the attempt as §5 says.

## 7. Trying again

What's done stays done, and **Try again** repeats only what's missing.

| What happened | HomePort does |
|---|---|
| The call never reached SHIP: no DNS answer, connection refused, TLS failed before the request was sent | May send the same code again until its 2 minutes are over |
| `429` `rate_limited` or `503` `temporarily_unavailable`, with that exact body | May send the same code again after `Retry-After`, until its 2 minutes are over |
| **No complete answer after the request was sent**, `500`, any other `5xx`, a `429` or `503` without that body (a proxy in between may have sent it), or a redirect | **MUST NOT send that code again.** It may have worked, and a second use revokes. Offers a new Allow |
| `invalid_grant`, `changed` | Offers a new Allow |
| `already_used` | Ends the whole attempt as in §4: nothing from it is saved, the docking included, and a tab docked before this attempt stays. Audits it, raises its security alert, shows SHIP sign-in as **Problem**, and offers a new Allow |
| `invalid_request`, `unsupported_version`, any other `4xx` | Says the two versions don't fit. No automatic retry |
| Dock's check got no usable answer | Repeats only that check, within the 10 minutes. The repeats are read-only and bound to the same browser session (Dock §10.4) |
| Reading the people failed | Repeats only that. The secret is saved, so nothing is asked in SHIP |

- **A new Allow** is a whole new attempt: a new `state`, verifier, challenge and code, and SHIP's page once more, filled
  in with what's approved now. HomePort asks only for the parts still missing. Parts that work are never undone by a failed
  attempt, with one exception: after a lost answer, one that didn't match, or `already_used`, an older secret may already have stopped working. HomePort then says that SHIP
  sign-in needs a new Allow, and the Local account still works.
- **Several attempts at once** stay apart: each has its own `state`, verifier and SHIP address, and a code is only ever
  sent with the verifier and to the address of the attempt its `state` names. Two attempts with the same SHIP: the newer Allow ends the
  older code (§4).
- When the first calls come from two tabs or a double click, HomePort makes sure that only one of them sends the code.

## 8. Connecting when already connected

HomePort looks first at what it has, and offers only what's missing.

**One SHIP at a time.** HomePort is connected to at most one SHIP. When another one is already set up for sign-in or people,
HomePort says which, and asks to disconnect it first. It checks this again right before the exchange: when two attempts with different
SHIPs run at once, the first to get there wins, and the other ends without an exchange. It never replaces one SHIP's
sign-in with another's.

- **Docking works, sign-in doesn't exist or its secret is refused:** asks for `sign-in` (and `people`). The docking part
  of the page is Dock's re-approval (Dock §10.9): it starts from the current approval, and the wish never turns the
  full-app option on by itself.
- **Sign-in works, docking doesn't exist:** a plain Dock pairing, without `connect_*`. The working secret stays.
- **Sign-in works, people are missing:** asks for `sign-in people`. The exchange makes a new secret, as always.
- **Everything works:** says so, and links to the detailed settings.

SHIP looks for the portal's registration in this order: the one it made for exactly this portal through this contract, then one whose
redirect URIs contain exactly the asked callback address. If several fit, the page asks the admin which one, and never guesses. If none
fits, it makes a new one, and never takes over a registration because of its name or client ID.

For an existing registration SHIP MUST:

- start the page from its current values (who may sign in, groups, feed), mark what would be new, and never
  widen a value without showing it;
- keep what this contract doesn't cover, for example "require a second factor" and other addresses an admin added;
- say that the exchange makes a new secret, so anything else that uses the old one stops.

People keep their accounts. SHIP's `sub` doesn't change with the registration, so accounts already linked stay linked.

## 9. Disconnect

Either side can disconnect alone, and neither waits for the other: there's no call between the servers. The other side then sees that it
ended, and MUST cope.

**In HomePort,** **Disconnect SHIP**:

1. MUST refuse while no Admin could sign in without SHIP, and offers to make the Local account.
2. Shows who would lose access, and asks to confirm it's them.
3. Then, in this order: stops following SHIP's people, turns "Sign in with SHIP" off, deletes the secret, and undocks the
   tab. It ends any attempt still open. If one step fails, the ones done stay done, and the page shows what's left with **Try again**.
4. Offers a link to SHIP's page for the rest: `https://<ship>/connect/disconnect?host_origin=<portal>`, at the top level.

**In SHIP,** the page `/connect/disconnect`, and the same action in its settings:

- `host_origin` only chooses which portal the page shows. Opening it changes nothing. It's never framed, needs a signed-in
  SHIP admin, and shows the same "nothing to disconnect" for an unknown or malformed value.
- MUST remove, in **one confirmed and audited step**, all or nothing: the registration with its secret, the feed, both
  sign-out addresses, the Dock pairing, and any code or pending approval for that portal. Tokens already given stop working at once.
- Removes only the registration this contract would use for that portal (§8). If several fit, or other registrations have addresses
  on that portal, it lists them and lets the admin choose.
- The issuer stays, because other apps may use it.
- Always asks to confirm it's them, as Allow does.

**When the other side is gone:** HomePort shows SHIP as **Problem** when SHIP answers `invalid_client` or no longer allows
framing. It MUST NOT delete or disable accounts, or change anybody's level, because of that. SHIP needs nothing from HomePort to
disconnect.

## 10. Starting from SHIP

SHIP may offer **Connect HomePort**. Its admin types HomePort's address, and SHIP opens, at the top level:

`https://<portal>/connect/ship?address=<SHIP's public address, URL encoded>`

- HomePort only fills in the address and shows it large. It contacts nothing and changes nothing before a signed-in Admin
  clicks and confirms it's them, also when it was signed in already.
- HomePort warns when that address isn't on the same site.
- An address that isn't https, or has a path, query, fragment or user name, leaves the box empty. Any other parameter is ignored.
- It carries no code, challenge or secret, and saves no step: the attempt still starts in HomePort, as §1 says.

## 11. What each side audits

Each entry has the time, the person (or "no signed-in person" for the exchange), the other app's origin, and the outcome. **Never** the code,
verifier, challenge, secret or its hash.

| Event | SHIP | HomePort |
|---|---|---|
| Continue to SHIP | | What was asked for |
| Allow, or declined | The pairing, who may sign in, the groups, people yes or no, the full-app option, a new or existing registration | |
| The return | | The `result` and `connect_result` |
| The return named another SHIP, or none (§4) | | The address asked and the one named, **with a security alert** |
| Exchange succeeded | Client ID, the calling address, that a new secret was made and an old one stopped | Client ID, what was turned on |
| Exchange refused | The error word and the calling address. Repeats may be counted together | The error word |
| **Second use** (`already_used`) | Yes, **with a security alert**, and that the secret was revoked | Yes, **with a security alert**, when it gets that answer, or when SHIP starts to refuse a secret HomePort got through this contract |
| The answer didn't match (§5) | | Which check failed |
| An unused code ran out | Yes | Yes, when the attempt ends unfinished |
| Who becomes Admin, following on | | Yes, with the group and the people |
| Disconnect | What was removed | Each step, and who lost access |

An app that sends its events to HomePort's Logbook (C5) sends these too, with the same omissions.

## 12. Conformance

Each row is a test. Two builders who pass their own column fit together.

**SHIP**

| # | Must hold |
|---|---|
| S1 | A start without `connect_version` gives a plain Dock pairing, with no `connect_*` in the return |
| S2 | Each §3 parameter missing, sent twice or malformed gives `connect_result=error`, no code, and docking still works |
| S3 | http, another site, a shared suffix from the list's private section, and a missing, unreadable or outdated list each give `other-site` and no code |
| S4 | In direct LDAP mode: the page says why, `no-broker`, docking works, and the exchange path is `404` |
| S5 | Opened at another address than its issuer's: `wrong-address`, and the issuer isn't changed |
| S6 | Allow asks to confirm with the "Confirm it's you" setting off, and with an older confirm still valid. One made after the request arrived isn't asked for again |
| S7 | After Allow and before the exchange: no new or changed registration, no feed, and an older secret still works |
| S8 | A code is refused with `invalid_grant` once its 2 minutes are over, after a newer Allow, after unpairing, and after a restart |
| S9 | A wrong verifier, a wrong `portal`, an unknown code and an expired code give byte-for-byte the same body and status |
| S10 | After 10 wrong verifiers from one address it answers `429`, and the right verifier from another address still succeeds with the same code |
| S11 | A second use with the right verifier gives `already_used`, and the secret, the feed and its tokens stop working. With a wrong verifier it gives `invalid_grant` and the secret keeps working. Both also hold 3 and 9 minutes after Allow, when the code itself has expired, and with another `portal` |
| S12 | Two correct calls at once: one `200`, one `already_used`, and the secret is revoked |
| S13 | Extra members in the exchange (`scopes`, `groups`, `people`, another callback) change nothing in what's granted |
| S14 | The approving admin loses their rights, or the registration is edited, before the exchange: `409 changed`, and nothing is applied |
| S15 | A failed save gives `503` with nothing applied and the same code still works, or `500` with the code used up |
| S16 | The secret is new in every `200`, only its hash is stored, and the older one stops only then |
| S17 | Without a chosen group: no `groups` scope, and `people` is `false` |
| S18 | An existing registration keeps its second-factor rule and extra addresses. Two that fit make the page ask. One with the ID `homeport` for another address isn't touched |
| S19 | Every exchange answer has `no-store`, no CORS, no cookie and no redirect. No log or audit entry has the code, verifier, secret or hash |
| S20 | Disconnect removes everything in §9 in one step or nothing, always asks to confirm, and opening its page changes nothing |
| S21 | An `allowed` return has `connect_issuer`, exactly the discovery document's issuer and whatever the request says. No other return has it. A code made under one issuer is refused with `invalid_grant` under another |
| S22 | The discovery document lists `ownwaters_connect_versions_supported: [1]` only while the exchange is live, and never in direct LDAP mode |

**HomePort**

| # | Must hold |
|---|---|
| P1 | The verifier appears in no address, page, cookie, log or browser message, and is new for every attempt |
| P2 | The exchange goes only to the typed address. Another address in the return, manifest or answer is never called |
| P3 | A `301`, `302`, `303`, `307` or `308` isn't followed, and the code isn't sent again |
| P4 | A bad certificate stops the call before the code is sent |
| P5 | A return with another session, another admin, a used or an expired `state` never leads to an exchange |
| P6 | A wrong `issuer`, `portal`, address, scope or version, or `people: true` that wasn't asked for: nothing is saved, the secret is dropped, and it's audited |
| P7 | A timeout after the request was sent: the code isn't sent again, also not by the HTTP client, and a new Allow is offered |
| P8 | `503` and `429` with SHIP's own body: sent again only after `Retry-After` and within the 2 minutes |
| P9 | A double click, or the return opened in two tabs, sends the code once |
| P10 | Every `connect_result` in §4, a missing one and an unknown one leave a working docked tab and say why, except the answers that end the whole attempt (§4's other SHIP, P20; a `200` answer that didn't match, P6; `already_used`, P27; and an unreadable answer, P28) |
| P11 | An existing install doesn't start following before the click, and a new one doesn't without its Local account |
| P12 | Nobody becomes Admin without the separate tick, also when a SHIP group is called `Admins` |
| P13 | Working docking or sign-in is still there after a failed attempt for the missing part, except as §7 says, which it explains |
| P14 | A working secret isn't replaced when only docking is missing |
| P15 | Disconnect is refused without another way in, and works while SHIP is down |
| P16 | `invalid_client` from SHIP deletes, disables and demotes nobody |
| P17 | `/connect/ship?address=` contacts and changes nothing before the click and the confirm |
| P18 | The code is gone from the address bar once the page has loaded, and that page has `no-referrer` and `no-store` |
| P19 | Repeating Dock's check changes nothing in SHIP, never sends the code again, and is refused from another browser session, also of the same admin |
| P20 | An `allowed` return with another `connect_issuer`, none, an empty one, two, or one that differs only in case, port or a trailing slash never leads to an exchange. Nothing is saved, and it's audited |
| P21 | Two attempts open at once with SHIP A and SHIP B: B's return carrying A's `state` leads to no call to A or B. Each one's own return works only with its own address and verifier |
| P22 | With SHIP A connected, or an attempt with A that finished first, an attempt with B ends before the exchange and A's sign-in is unchanged |
| P23 | After Connect, a SHIP sign-in with the user name or the email of an existing Admin or Co-Admin gets neither that account nor its rights, also when linking by user name was on for an earlier SHIP. Only the named tick or that person's own linking changes it |
| P24 | A return edited to `fullApp=1` while SHIP has it off never shows "Everything in HomePort" as on |
| P25 | SHIP answers the exchange with `fullApp: true` while Dock's check found that framing is refused: "Everything in HomePort" stays off, and no grant, capability or framed page is added |
| P26 | Connect is offered only when SHIP's discovery document, read from the typed address under §5's rules, lists `1`. A redirect, a missing member or no answer offers docking alone, the exchange path is never called to find out, and nothing from that read is saved or used as the issuer |
| P27 | An exchange answered `already_used` after a `503` retry: no tab, grant or secret from that attempt is saved, a tab docked before the attempt still works, the security alert is raised once, SHIP sign-in shows **Problem**, and a new Allow is offered |
| P28 | A `400` whose JSON has `error` twice, and a `200` with broken characters: no tab, grant or secret from that attempt is saved, and it's audited. A `200` over 64 KiB counts as no complete answer: the code isn't sent again and the docking is saved. A `503` with an HTML page keeps the docking (§7). A `200` with an HTML page saves nothing from the attempt (§5) |

## 13. Older versions, and what's next

- **HomePort with an older SHIP:** SHIP ignores `connect_*`, docking works, and the detailed settings do the rest.
- **The discovery member** (§2) became a MUST for version 1 on 2027-01-01, before either app had built the exchange, so no
  `connect_version` change was needed. From now on such a change would need one.
- **SHIP with an older HomePort:** no `connect_*` is asked for, so none is returned.
- New optional members may appear in either direction, and are ignored by an app that doesn't know them. Anything that changes
  a MUST needs a new `connect_version`.
- The same-site check moves into the shared library later (`OwnWaters.Net.PublicSuffix`). Until then each app has its own
  copy of the list, with Dock §13.1's rules and examples.
- A typed code for a SHIP admin at another computer isn't part of version 1.
