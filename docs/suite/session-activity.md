# C30 Using a portal keeps the SHIP sign-in alive (version 1)

A person who signed in to HomePort with SHIP and keeps using HomePort shouldn't be signed out of SHIP for being idle.
HomePort tells SHIP, server to server, which of its SHIP sessions a person actually used. SHIP then moves only the idle
timer of those sessions. Josh asked for it (SH-15, 2026-12-31).

MUST, SHOULD and MAY are as in RFC 2119. Status: a contract, not built yet in either app.

## 1. What it changes and what it never changes

- It moves a SHIP session's **idle timer** only (SHIP's idle limit, 30 minutes by default).
- It **never** counts as a "Confirm it's you" ([confirm-its-you.md](confirm-its-you.md)), never counts as a sign-in and
  never makes a sign-in look recent.
- It **never** moves a session past its absolute end (SHIP's session lifetime, 8 hours by default), and never brings back
  a session that has ended, for any reason.
- It gives HomePort nothing: no token, no claim, no answer about the session.

## 2. Which sessions

- Only a person who signed in to HomePort **with SHIP**, through HomePort's own SHIP sign-in client (C11).
- The session is named by the `sid` in the ID token SHIP gave HomePort at that sign-in, the same `sid` as in
  back-channel logout.
- SHIP MUST move a session only when that `sid` is a live SHIP session **and** SHIP issued an ID token with that `sid` to
  the **same client** that makes the call. A `sid` SHIP gave another app, or none, is ignored. One app can never keep
  another app's sessions alive.
- Every SHIP sign-in makes a new session with a new `sid`. When another person signs in to SHIP in the same browser, SHIP
  MUST treat the earlier session as ended: its `sid` moves nothing from then on. When the same person signs in again, the
  earlier `sid` is linked, as below.
  - **Another person:** SHIP sends back-channel logout for the earlier session as usual (C11), so the portal ends the
    earlier person's session there too.
  - **The same person** (the same `sub`): SHIP MUST NOT send a logout token for the earlier session. Signing in to SHIP
    again, for example inside a docked card after SHIP's own idle limit, never signs that person out of the portal.
    Instead SHIP MUST keep the earlier `sid` **linked** to the new session, and the new one to the next, so several
    sign-ins in a row make one chain. A linked `sid` counts as the newest session of its chain: this call moves that
    session's idle timer, within its own limits. When that session really ends (signed out, ended by an admin, the account
    blocked or removed), SHIP sends each client a logout token for every `sid` of the chain it gave that client. An idle or
    absolute end stays as today, with no token, and doesn't break the chain: when the same person signs in again in that
    browser, the new session takes over every earlier `sid`. The chain is dropped when a session really ends or another
    person signs in. Otherwise SHIP may drop the chain only once every session in it has reached its absolute end,
    and no sooner than 30 days after its last sign-in (a portal's own
    session can last days without use).

## 3. The call

```
POST {SHIP}/api/session/v1/activity
Authorization: Bearer <access token>
Content-Type: application/json

{ "version": 1, "sessions": [ { "sid": "…", "at": "2027-01-01T12:00:00Z" } ] }
```

- The token is HomePort's own confidential client, `client_credentials`, scope `ship.session.activity`. The scope is
  **off by default** and turned on per client in SHIP's UI. C29's Connect may turn it on, shown on SHIP's approval page.
- `at` is when the person last made a request (§4), in UTC. SHIP uses the later of the session's current last activity and
  `at`, but never a time after its own clock or more than 5 minutes before it. An `at` older than that moves nothing.
- At most 100 sessions per call. With more, HomePort splits one round into several calls (§4). A `sid` that comes twice counts once, with its latest `at`.

| Case | Answer |
|---|---|
| Accepted (whatever was moved, ignored or unknown) | `204`, no body |
| Not JSON as above, over 100 sessions, or over 32 KiB | `400` `{ "error": "invalid_request" }` |
| `version` isn't `1` | `400` `{ "error": "unsupported_version" }` |
| No token, a bad one, or one without the scope | `401` or `403`, as for the directory feed (C24) |
| Turned off in SHIP, or SHIP in direct LDAP mode | `404` |
| More than 20 calls a minute from that client | `429` with `Retry-After` in seconds |
| SHIP can't read its sessions now | `503` with `Retry-After` |

- SHIP never says which `sid` was live, moved or unknown. Every answer is `application/json` or empty, with
  `Cache-Control: no-store`, no cookie, no CORS header and never a redirect.

## 4. What HomePort MUST do

- **Count only requests a person made in HomePort itself:** a page load or navigation, a click, a form, a search they typed. Never a
  background read: badges, status, a poll, a read prompted by `dock:changes`, a heartbeat, a keep-alive, a prefetch, or
  anything a page does on a timer, also in a tab nobody is looking at. An open HomePort page MUST NOT keep SHIP signed in by
  itself. Clicks inside a docked app's frame don't count here: SHIP sees those in its own frames.
- A session behind HomePort's lock screen sends nothing, and nothing done on the lock screen counts.
- Send only for people signed in to HomePort with SHIP, and only the `sid` of that HomePort session.
- Batch: at most one round a minute, and only for sessions with a person's request since the last round. A round with
  more than 100 sessions is split into calls of at most 100, sent one after another.
- Stop sending for a `sid` as soon as its HomePort session ends, or SHIP's back-channel logout names it.
- On `401`, get one new token and try once more; if that is refused too, wait as for `503`.
- On `429` or `503`, wait for `Retry-After`; drop activity older than 5 minutes rather than send it late. On `403` or `404`, stop
  sending and try again only after an admin changes the connection in HomePort, HomePort restarts, or at most once an
  hour. Never every minute. Never retry a `400`.
- Never log a `sid` together with the token.

## 5. Why this is safe enough

A HomePort that was taken over could keep a person's SHIP session open, up to its absolute end, while that person is
away. It can't sign them in anywhere, confirm anything, see anything in SHIP or make a session last longer than SHIP's
own limit. A person who signs out of SHIP, or whose session SHIP ends, isn't affected by the call at all.

## 6. Audit

- SHIP records turning the scope on or off for a client, with who did it.
- SHIP doesn't audit each accepted call. It logs refused calls (`400`, `401`, `403`, `429`), counted together.

## 7. Tests

**SHIP**

| # | Test |
|---|---|
| S1 | A live session whose `sid` SHIP gave this client moves its idle timer to `at`, and no further than now |
| S2 | A `sid` SHIP gave another client, an unknown one, and an ended one move nothing, with the same `204` |
| S3 | The session never lasts past its absolute end, whatever the calls say |
| S4 | A moved session still asks "Confirm it's you" exactly as before, and its sign-in time is unchanged |
| S5 | An `at` in the future counts as now; one more than 5 minutes old moves nothing |
| S6 | Without the scope: `403`. Turned off: `404`. Over 20 calls a minute: `429` |
| S7 | No answer says which `sid` was live |
| S8 | After another person signs in to SHIP in the same browser, the earlier `sid` moves nothing and a logout token is sent for it |
| S9 | After the same person signs in again, no logout token is sent for the earlier `sid`, and it now moves the new session |
| S10 | The same person signs in to SHIP (A), again (B), B reaches the idle limit, they sign in again (C), then sign out or an admin ends the session: every client gets a logout token for each of A, B and C it was given |

**HomePort**

| # | Test |
|---|---|
| P1 | A page left open with badges and status updating for an hour sends nothing |
| P2 | A click sends that session's `sid` within a minute, once |
| P3 | A person signed in another way sends nothing |
| P4 | After sign-out or back-channel logout, that `sid` is never sent again |
| P5 | `429` and `503` wait for `Retry-After`; activity older than 5 minutes is dropped |
| P6 | `403` or `404` stops the calls; the next try is at most once an hour |
| P7 | A session behind the lock screen, and clicks inside a docked app's frame, send nothing |
| P8 | 250 active sessions go out as three calls in one round |
| P9 | `401` gets one new token and one more try, then waits as for `503` |

## 8. Versions

- Version 1. Either app may be older: without the call, SHIP's idle limit applies as today.
- SHIP lists the scope and the path in its discovery document's `scopes_supported` only while it serves them.
