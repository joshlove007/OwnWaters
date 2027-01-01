# C24 directory feed: the `kind` of a user (revision 1.1)

An additive revision of C24, the SHIP directory feed (SHIP `docs/directory-feed.md`, wire version 1). It lets a consumer tell
people from accounts that software signs in with and from accounts built into the directory, so it can keep its people
lists to people. Test vectors: [directory-feed-kind-vectors.json](directory-feed-kind-vectors.json).

## 1. The field

A `user` item may carry `"kind"`:

| Value | Means |
|---|---|
| `"person"` | A human. |
| `"service"` | An account that software signs in with (a connector, a mailbox that only sends, a Kerberos service account). |
| `"system"` | An account built into the directory, never a person (for example Kerberos ticket accounts). |

- A user item without `kind` is a `"person"`. Feeds from before this revision never send it, and they keep working unchanged.
- A consumer that doesn't know this revision ignores the field (C24 already says consumers ignore fields they don't know).
- A consumer that meets a value it doesn't know treats the account as not a person (as `"service"`), never as a person.
- `kind` is only on `user` items. Groups and tombstones never carry it.

## 2. Snapshots and changes

- A snapshot carries every user's current `kind`, or leaves it out for a person.
- A change of kind is an ordinary change: the user comes again in `changes` as an upsert with the new `kind` (or without
  `kind` when they became a person). A consumer applies it like any other upsert.
- A change of a user's kind, or of SHIP's kind rules (an admin's switch, the mail account, a SHIP upgrade), MUST NOT raise
  the full-resync signal. It moves the cursor only as the ordinary upserts of the users whose kind changed.
- This revision adds no filter and removes nothing from the feed. What a feed already left out before stays left out.

## 3. What a consumer MUST do

1. **`kind` never changes access, sign-in, sync or the group filter.** An account is synced, signs in and gets access exactly
   as it would without the field. `kind` only decides how an account is shown.
2. **Never hide an account that has access.** An account with any access level in the consumer, and any account with an
   admin level (in HomePort: Admin or Co-Admin), stays visible in every list whatever its kind, with its kind shown as a
   label.
3. **Say what's hidden.** Where non-persons are hidden by default, the list says how many are hidden and offers a one-click
   Show.
4. **Tell admins about a kind change on an account with access**, for example in the consumer's activity log.
5. **Never resync because of `kind`.** A consumer applies a kind change as the upsert it is, and never starts a full resync
   because an account's kind changed.
6. **Show every affected account where access changes are previewed or confirmed.** Any list that previews or confirms a
   change of access shows every account it affects, whatever its kind, with no hidden count and no Show button standing in
   for them. That includes C29's "who becomes Admin" question (which HomePort asks as its own step, not on the Allow page), the "who joins when following starts" preview and the "who
   loses access" preview. Otherwise a `servicePrincipalName` or a no-reply address could hide a person exactly where their
   admin rights are approved.

The reason for 1 and 2: whoever can set the directory attributes a producer reads (a `servicePrincipalName`, a description)
could otherwise make a real account look like a service. `kind` is a display hint, never a security boundary.

## 4. What the producer (SHIP) does

SHIP decides `kind` from the directory, first match wins:

1. `"system"`: `isCriticalSystemObject` is TRUE; or the account name starts with `krbtgt_`; or, for directories that don't
   set that attribute, the account's RID is one of the well-known 500 to 504. The one exception is the built-in
   Administrator (RID 500): in small domains it is often a real person's account, so "This is a person" overrides rule 1
   for RID 500 only.
2. `"service"` from SHIP's own knowledge: the account SHIP sends mail with, and any account an admin marked "Not a person"
   in SHIP (unless it is also marked "This is a person": see 6).
   "The account SHIP sends mail with" is the account SHIP signs in to SMTP with, matched exactly: a `user@domain` sign-in
   name against the account's mail address or UPN, and a `DOMAIN\name` or bare name against its account name. It is never
   the From address, so an admin who sends as their own address stays a person.
3. `"service"`: Entra Connect's connector account (a name like `MSOL_` and 12 hexadecimal digits, or the description Entra
   Connect writes on it), or the legacy `AAD_` account the same way.
4. `"service"`: an account with a `servicePrincipalName`.
5. `"service"`: an account whose name, or the local part of its mail address, is exactly `noreply`, `no-reply`,
   `donotreply`, `do-not-reply`, `postmaster` or `mailer-daemon`.
6. `"person"`: everything else, and any account an admin marked "This is a person" in SHIP, which overrides 3 to 5, and
   rule 1 for RID 500 only (never rule 2's mail account, and never rule 1 for any other account). If an account somehow has
   both switches set, "This is a person" wins.

"A mailbox with no first or last name" is deliberately not a rule: home directories often hold real people with only a
display name. SHIP records each admin's "Not a person" and "This is a person" in its audit log.

## 5. Versions

- C24 revision 1.1, wire version 1 (unchanged). Producers and consumers adopt it separately; either side may be older.
- SHIP records the revision in its `docs/integration-contract.md` and `docs/directory-feed.md` when it ships.
