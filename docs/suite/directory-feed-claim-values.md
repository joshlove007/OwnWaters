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

## What a consumer does

- Match a claim string to a group only by exact, ordinal comparison with a member of `claimValues`, as the claim sends
  it. Never case-insensitively, never by the group's name, never by guessing.
- A group whose `claimValues` is missing (unknown) or empty matches no claim string, and its members are never shown as getting a
  role through one.
- A string that no group's `claimValues` holds matches no group. HomePort keeps a held mapping for it waiting and says why
  (C29 §6).
- A consumer that doesn't know the member ignores it, as with any unknown member. This is a minor revision.
