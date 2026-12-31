# Confirm it's you (suite standard)

Version 1. Applies to HomePort, SHIP and Rigging, and to anything built on the shared library.

People were asked to sign in again far too often. This standard replaces each app's own rules with one setting, the
same words in every app, and a confirm that never leaves the page.

## The setting

Every app has one install-wide setting, shown to Admins only:

**Confirm it's you before sensitive changes**

| Choice | Meaning |
|---|---|
| **Off** | Never asks. Sensitive changes go through for anyone who is signed in with the right level. |
| **Once per sign-in** | Asks the first time someone makes a sensitive change, then not again until they sign in again. |
| **Every N hours** (default, N = 8) | Asks again once N hours have passed since the last confirm. Activity slides the window. |

- One setting covers every gate in the app, including ones that used to ask every time.
- The window never outlives the sign-in session. Signing out, or the session ending, starts over.
- A bulk action or a multi-step flow asks at most once, at its start.
- New installs default to **Every 8 hours**. An upgrade keeps the person's choice where an app already had a similar one,
  and otherwise starts at the default.

## When it asks

- An inline dialog over the current page asks for the authenticator code or a passkey tap. There is no redirect to a
  sign-in page, and the action carries on as soon as the confirm succeeds. A cancel leaves the page as it was.
- Recovery codes work in the dialog for people who have no other factor at hand.
- An account whose second factor lives in SHIP (signed in to HomePort or Rigging with SHIP) gets a small SHIP window
  instead. It's an OIDC request with `max_age=0`, the result goes back to the page that opened it, and the action
  resumes. If the browser blocks the window, the dialog offers a button that opens it.
- Docked, the dialog runs inside the frame. The Dock's framed step-up flow (C1) is used only while the setting is on.
  An app set to Off never starts it.

## What stays, whatever the setting

These guardrails don't bring prompts back in normal use:

1. Changing the setting to Off, or to a weaker choice, asks once at that moment, and the change is audited with who
   made it.
2. The second factor at sign-in is not affected. Off only removes the second ask after sign-in.
3. The audit log records every sensitive change in every mode.
4. Another app's OIDC request to SHIP with `max_age` or `prompt=login` still forces a fresh SHIP sign-in. That is the
   other app's choice, under its own setting.

## Contracts

- **C10 (sign-in profile):** no change. `auth_time`, `max_age` and `prompt=login` keep their meaning.
- **C1 (Dock):** no wire change. The framed step-up flow is simply not started when the app's setting is Off.
- **C23 (trusted Rigging writes):** where C23 says a change passes HomePort's "confirming it's them" check, that check
  follows this setting.
- **C27 (shared library):** the gate, the dialog and the setting move into the library with the "confirming it's you"
  release (lib-v0.3.0 and lib-v0.4.0), so every app gets one implementation.

## Wording

Use these words in every app: the setting name above, the three choices, and in the dialog:

- Title: **Confirm it's you**
- Text: **Enter the code from your authenticator app, or use your passkey.**
- Buttons: **Confirm** and **Cancel**
