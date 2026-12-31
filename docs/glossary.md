# OwnWaters glossary

The words every OwnWaters app uses for the same things, so a person moving between HomePort, SHIP and Rigging never
has to translate. Decided by Josh on 2026-12-30, from the [UX cohesion review](CohesionFindings.md) (decisions D1, D2
and D4). Each app's UI rules link here. When an app needs a new word for a shared idea, add it here first.

## What Rigging does to an app (D1)

| Use | Not | Notes |
| --- | --- | --- |
| **Rig** (verb): "Rig this app", "Rig Immich", "Rig again" | Wire, Connect, Set up | Rigging sets up an app's address, DNS, certificate, proxy route, access rule and tab in one go |
| **Unrig**: "Unrig Immich" | Unwire, Disconnect | Undoes what rigging set up |
| **Rigged** (state): "Rigged", "Not rigged" | Wired | |
| HomePort's tab editor button: **Rig it with Rigging** | Wire it with Rigging | |

Rigging keeps the `/rig` route and redirects `/wire` to it. Two things keep the old word: the Dock surface token
`rigging.wire`, which code depends on, and, in prose about the whole suite, "wiring" as a plain noun and "wire in" for connecting existing apps ("we wire
them in; we don't rebuild them"). Anything Rigging itself does to an app is always rig, unrig or rigged. Contract C7's title becomes "Rig this app" in the registry
(changed with this glossary) and in Rigging's docs when they're next edited.

## Apps and tabs

| Use | Means |
| --- | --- |
| **App** | The thing that runs: a container or compose project, or a web app on another machine |
| **Tab** | An app's entry in HomePort's menu. One app can have one tab |
| **Apps** (HomePort's launcher) | Allowed as the launcher's button, because that's what people open |

## Access modes (D2)

The five ways an app can be reached. Every app shows these names; HomePort's internal mode ids stay as they are.

| Name | HomePort mode id | What it means |
| --- | --- | --- |
| **Everyone signs in** | `Gate` | Every visit needs a sign-in |
| **No sign-in at home, sign-in from outside** | `Lan` | Home network skips sign-in; everyone else signs in |
| **Only from home, no sign-in** | `LanOnly` | Only the home network gets in, without sign-in; everyone else is refused |
| **Sign-in only on some paths** | `Paths` | Chosen paths need sign-in, the rest are open |
| **Anyone on the internet, no sign-in** | `Open` | No sign-in for the app as a whole; HomePort routes it, and only path rules can still ask for sign-in |

Fields that set them, on HomePort's gate items and Rigging's rig form. HomePort's tab editor keeps its own
**Address** field, which is the tab's URL, not an access setting.

| Use | Not |
| --- | --- |
| **Web address** | Address, Host |
| **Where the app listens** | Backend URL |
| **Sign-in** (the mode above) | Mode |
| **Who gets in** | Who can open it, Which group |

## Status words (D4)

Connections, checks and health use exactly four words, each with its own colour from the shared tokens and a dot, so
meaning never depends on colour alone. A page may add a detail after a dot ("OK · 200") but keeps the word and colour.

| Word | Colour | Use it for |
| --- | --- | --- |
| **Off** | Grey | Turned off on purpose |
| **Needs setup** | Amber | On, but something it needs isn't configured yet |
| **OK** | Green | Working |
| **Problem** | Red | Broken and needs a person |

A state that may fix itself, such as an agent that dropped its connection, uses the amber colour with its own exact
label (for example "Reconnecting"), never "Needs setup", because nothing needs configuring. A state nobody knows yet
shows a dash, never a fifth word such as "Unknown".

Container states are their own documented set, shown only for containers: **Running**, **Stopped**, **Restarting**.

Health checks (whether an app answers, contract C25) use the same four words, as HomePort's gate page already
does: **OK** with the status code when the app answered ("OK · 200"), **Problem** with the reason when it didn't,
**Off** when the app is turned off or in maintenance, and a dash before the first check. "Up" and "Down" may be
used as exact labels on OK and Problem where a page needs them; the colour stays. A dot, such as a later health dot on
tabs, uses the same colours plus a shape (filled for OK, a ring for Problem), so colour is never the only sign.

## Sign-in and safety

| Use | Not |
| --- | --- |
| **Sign in**, **Sign out**, **sign-in** (noun) | Log in, Log out, Login |
| **Local account**, with one sentence on when to use it | Break-glass account (in the UI; docs may explain the term) |
| **User name or email** | User name alone, when both work |
| **Two-factor code** | Authenticator code |
| **Remember me** | Remember me for N days (put the length in help text) |
| **Confirm it's you** (step-up before a sensitive action) | Re-authenticate |
| **Plan** (changes waiting for approval) | Change set, request |

## Actions and settings

| Use | When |
| --- | --- |
| **Delete** | The thing is gone for good |
| **Remove** | The thing itself lives on (a host, a connection, a member) |
| **System / Light / Dark** | The theme choice, everywhere, sign-in pages included |
| **Sign-in, Access, System** | Settings group names, where the meaning is the same in each app. The audit log sits under System |
