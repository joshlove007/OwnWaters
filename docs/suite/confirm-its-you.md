# Confirm it's you (suite standard)

Version 1. Applies to HomePort, SHIP and Rigging, and to anything built on the shared library.

People were asked to sign in again far too often. This standard replaces each app's own rules with one setting, the
same words in every app, and a confirm that never leaves the page.

## The setting

Every app has one install-wide setting, shown to Admins only:

**Confirm it's you before sensitive changes**: a switch, plus a number of hours when it's on.

| Setting | Meaning |
|---|---|
| **On, every N hours** (default, N = 8) | Asks when N hours have passed since the person last confirmed. N is a whole number from 1 to 24. |
| **Off** | Never asks after sign-in, except where the Dock's visibility fallback requires it (see Docked). |

- The window starts at a confirm and doesn't move until the next one. Saves, page loads, clicks and background polls
  don't extend it.
- A sign-in where the person entered a second factor at that sign-in counts as a confirm and starts the window,
  counted from the real sign-in time (`auth_time`), not from when a remembered session comes back. A password-only
  sign-in doesn't, and neither does one where a remembered device skipped the factor. For SHIP and other OIDC
  providers such as Microsoft Entra, it counts only when `amr` contains `mfa` (C10 1.2). Groups set to **Every time**
  still ask.
- The window never outlives the sign-in session, which keeps its own absolute limit. Signing out, or the session
  ending, starts over.
- A bulk action or a multi-step flow asks at most once, at its start.
- New installs default to **On, every 8 hours**. An upgrade also starts at **On, every 8 hours**, with every group at
  its default, whatever the app had before. An Admin who wants Off or a longer N sets it afterwards, and that asks once.

### Per group of actions

Each app splits its sensitive actions into named groups (for example "Users and groups", "Sign-in settings",
"Certificates", "Recovery"). Each group has its own choice:

| Choice | Meaning |
|---|---|
| **Follow the setting** | Uses the switch and hours above. |
| **Every time** | Asks before every action in the group. |
| **Don't ask** | Never asks for this group, even when the setting is on. |

- Every group starts at **Follow the setting**, except the groups that always asked for a fresh code before this
  standard. Those start at **Every time**, and can be changed like the rest.
- An app may keep one or two flows with their own confirmation that isn't part of this setting, where the confirm
  protects something else (for example linking a sign-in, which proves the person owns the other account). Each app
  lists those in its own docs.

### Stronger and weaker

For the setting: On with a smaller N, then a larger N, then Off. For a group: **Every time**, then **Follow the
setting**, then **Don't ask**.

- Any change to a weaker choice, for the setting or for a group, asks once at that moment even when nothing else would
  ask, and is audited with who made it.
- Only a person in a signed-in session can weaken it. API and service tokens can't change it.
- An import or a backup restore never weakens it: for the setting and for each group, the app keeps the stronger of
  its current choice and the restored one, and says so.

## Who it applies to

- The setting governs people's signed-in sessions in the app's own pages, and the confirm that HomePort's admin API
  accepts in a request body from such a session.
- API and service tokens don't confirm. What they can do is set by their scopes and the owner's opt-ins (for example
  C23), not by this setting.

## When it asks

- An inline dialog over the current page asks for the authenticator code or a passkey tap. There is no redirect to a
  sign-in page, and the action carries on as soon as the confirm succeeds. A cancel leaves the page as it was.
- Recovery codes work in the dialog for people who have no other factor at hand.
- A local account with no second factor confirms with its current password. Apps that require a second factor for the
  action keep requiring it.
- "Needs a second step" means the action is refused for somebody who has none. There, a provider whose answer is unclear
  is refused. Elsewhere, a provider that answers a fresh sign-in without `mfa` or an agreed `acr` counts like having
  none, but only if it's the person's only one. "Can't be reached" or "changed since sign-in" is never the same as none.
- An account with its own second factor in the app confirms with that factor, wherever it signs in from.
- Every other account signed in to the app through SHIP confirms with a small SHIP window, described next. It has no
  local password to use.
- An account signed in through another provider (for example Microsoft Entra) confirms with a fresh sign-in at that
  provider, the same way: a code flow from the app's server with `prompt=login` or `max_age=0`, checked on `sub` and
  `auth_time`. If the provider can't do that, and the account has no password or second factor in the app, a sign-in to the app in the last 10 minutes counts, so signing out and in again always works. Otherwise the action is refused, never skipped.

### The SHIP window

The window must work even where `window.opener` is cut off by Cross-Origin-Opener-Policy, and from a docked frame on
another site, so the result never travels through the browser:

1. The app's server starts an OIDC authorization code flow with PKCE, `prompt=login` or `max_age=0`, and a `state` and
   `nonce` that belong to this one confirm only.
2. The window opens SHIP at the top level. SHIP's own pages keep their COOP, CSP and framing rules; SHIP never posts
   messages to other origins.
3. SHIP returns to the app's own `redirect_uri`. The app's server redeems the code and completes the confirm only when
   `sub` is the signed-in account's own SHIP identity and `auth_time` is later than the start of this confirm, by the
   app's own clock, with no allowance before it (the sign-in profile's "minus 60 s" doesn't apply here). An `auth_time`
   more than 60 s ahead of now counts as no time; an app may set a smaller cap, never a larger one. The same holds for a fresh sign-in at another provider.
4. The callback page shows "Done, you can close this window". It may post a bare "check now" to the page that opened
   it, with no data, checking the target origin; the page checks `origin` and `source` on anything it receives. The
   page also polls its own server and offers a **Check again** button, so nothing depends on that message.
5. If the browser blocks the window, the dialog offers a button that opens it.

## Docked

- The dialog runs inside the frame.
- Since Dock 1.6.0, a framed sensitive submit follows this setting exactly as at the top level. Being framed never
  removes an ask and need not add one, though an app may ask more.
- The Dock's click guard stays on every framed sensitive submit in every mode (Dock §12.2): the control and its words
  in view, the pointer over the control or focus on it for 500 ms, and no autofocused or default sensitive button.
- When the browser can't prove the frame is visible (no IntersectionObserver v2 `isVisible`, as in Firefox and Safari
  today), every framed sensitive submit asks anew, whatever the setting says. That's a clickjacking protection, not a
  time limit.
- In that case the 10-minute recent sign-in fallback doesn't count, because the person does nothing new. The app
  refuses the framed submit and offers to open the app at the top level, where the usual rules apply. An app may also
  refuse a fresh provider sign-in there and send the person to the top level; a confirm with the app's own second
  factor works framed as usual.

## What stays, whatever the setting

1. Weakening the setting asks once and is audited (see above).
2. The second factor at sign-in is not affected. Off only removes the later asks.
3. The audit log records every sensitive change in every mode.
4. Another app's OIDC request to SHIP with `max_age` or `prompt=login` still forces a fresh SHIP sign-in. That is the
   other app's choice, under its own setting.
5. The Dock's frame guard (see Docked).
6. Linking a sign-in to an account keeps its own confirm. It proves the person owns the other account, not only that
   the browser is theirs.

## Contracts

- **C10 (sign-in profile):** no change. `auth_time`, `max_age` and `prompt=login` keep their meaning.
- **C1 (Dock):** Dock 1.6.0 ([OwnWaters-Dock #9](https://github.com/joshlove007/OwnWaters-Dock/pull/9)) lets framed
  step-up follow this setting, with the click guard and the visibility fallback kept.
- **C23 (trusted Rigging writes):** where C23 says a change passes HomePort's "confirming it's them" check, that check
  follows this setting for people's sessions. Tokens follow their scopes.
- **C27 (shared library):** the gate, the dialog and the setting move into the library with the "confirming it's you"
  releases (lib-v0.3.0 and lib-v0.4.0), so every app ends up with one implementation. Until then, each app keeps its
  gate behind one small interface the library can replace.

## Wording

Use these words in every app: the setting name above, the group choices, and in the dialog:

- Title: **Confirm it's you**
- Text: **Enter the code from your authenticator app, or use your passkey.** For an account without a second factor:
  **Enter your password.**
- Buttons: **Confirm** and **Cancel**
