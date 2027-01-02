# SHIP directory feed 1.2: each group's claim values

Status: proposed, 2027-01-02. Owner: SHIP (C24). Consumer: HomePort. Revision 1.2 of the feed in SHIP's
`docs/directory-feed.md` ("Groups"); SHIP adds the same wording there with its code.

## Why

An app maps a SHIP group by the strings the `groups` claim sends (C11). The feed names a group by its directory name. They
can differ: SHIP's claim sends each entry of the client's group filter as its admin typed it (trimmed, with
case-insensitive duplicates dropped and the first spelling kept), such as a distinguished name, or `admins` for the group
`Admins`. An app then can't tell from the feed who is in the group a mapping names.

## The change

- A SHIP at 1.2 or later MUST put `claimValues` on each listed group item in the feed: a list of strings. It holds every string the `groups` claim
  would send to this client for a person who is a member of this group, in the claim's own order. Two filter entries
  can name the same group, such as its name and its distinguished name, so there can be more than one.
- Only on listed groups, never on hidden helper groups. It describes the group, not any one person.
- An empty list means the claim sends nothing for this group to this client. A missing member means unknown, such as from
  a SHIP before 1.2, never "sends nothing".
- The claim itself doesn't change.
- SHIP derives `claimValues` from the same membership test its claim uses, on every way it reads the directory, so the two
  can't drift apart. A group that test never reports gets an empty `claimValues`: on Windows, for example, a distribution group,
  because the account's token holds only security groups. The feed may still list such a group and its members, but no
  claim string ties to it.
- SHIP MUST end every cursor with `410 filter_changed` whenever any group's `claimValues` for this client would change,
  so a consumer never keeps values from an older filter. Since 1.2 that includes a change of case, spelling or order in
  the filter: SHIP judges a filter change on its entries as typed and in order, not only on the groups they resolve to.
  The fresh snapshot brings the new values.

- Every group the claim can send to a client is a listed group in that client's feed, with its `claimValues`.
- The feed says whether its group lists match sign-in completely: a top-level `claimValuesComplete`, `true` or `false`, on
  every snapshot and every page of changes. `true` is a promise that, among the people this client's sign-in accepts,
  each listed group with a non-empty `claimValues` has as members exactly those the claim's membership test counts for it, nested and primary
  membership included. Who is listed doesn't change: a disabled or locked person stays listed as C24 1 says (for example with `enabled: false`). People this client's sign-in doesn't accept, listed or not, just aren't part of the promise. SHIP sends `false` whenever it
  can't rule out that the test counts, for a listed group with a non-empty `claimValues`, someone this client's sign-in accepts whom the feed doesn't list under that group, and on any way of reading the directory whose test
  hasn't been checked against the feed. Missing means `false`.
- A consumer uses the value from the latest snapshot or page it read.
- When the value would change, SHIP ends every cursor with `410 filter_changed`, so a consumer reads it again from a fresh
  snapshot.

## What a consumer does

- Judge a mapping the way sign-in does. A mapping key (the group an app's role table names) applies to a feed group
  when it matches one of that group's `claimValues` by the sign-in profile's comparison (C10 §2.5: ASCII-only
  case-insensitive, nothing else), exactly as it would match that string in a `groups` claim. So the people shown for a
  mapping are the people sign-in would give its role to.
- `claimValues` themselves are kept as sent. Never compare them by Unicode case folding, a culture-aware comparer or
  trimming, never by the group's directory name, never by guessing.
- A group whose `claimValues` is missing (unknown) or empty matches no claim string, and its members are never shown as getting a
  role through one.
- A string that no group's `claimValues` holds matches no group. HomePort keeps a held mapping for it waiting and says why
  (C29 §6).
- While `claimValuesComplete` isn't `true`, a consumer may show the people it knows about, but MUST NOT let an Admin
  allow a held mapping on the strength of that list. HomePort keeps it waiting and says why (C29 §6).
- Even while it is `true`, a consumer lets an Admin allow a held mapping only once its own copy is whole and current: it
  has read a full snapshot to its end, then the changes after it up to an answer with `more: false`, and every member of the groups
  the mapping matches refers to a person it holds. Until then the mapping keeps waiting.
- Groups with an empty or missing `claimValues` never hold a mapping back: only the groups a mapping matches count.
- A consumer that doesn't know the member ignores it, as with any unknown member. This is a minor revision.
