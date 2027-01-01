# OwnWaters todo

The shared docs and contracts in this repo.

## Now (in progress)
- [ ] Per-app todo lists (this folder)

### Docked: SHIP and HomePort as one app, in review
From a UX review of SHIP docked in HomePort. SH numbers are its findings; S, M and L are the size. The most value for the least work comes first.


## Next (before suite v1)
- [ ] Move SHIP's suite sign-in profile and its test vectors here, with history (moved; HomePort and Rigging still to pin this copy) [M0]
- [ ] Draw the remaining lockups as outlined SVGs: logo light and dark, the family line, the social preview
- [ ] Trademark search for OwnWaters, Rigging and Dock before 1.0
- [ ] Public suffix list in the library (a pinned snapshot with its date, updated with releases, including the private section), for same-site checks in HomePort and SHIP
- [ ] Library UI 0.1.2: a palette-to-CSS method, typography in tokens.md, `.ow-status` max-width, status colours for light and dark and for dialogs outside the themed element, a StatusChip "not known yet" state, a public DropZone test trigger, `*::before` in reduced motion
- [ ] Library follow-ups in [#59](https://github.com/joshlove007/OwnWaters/issues/59)
- [ ] Dock: undocking in one action. Today, after Undock in the host, the app keeps trusting the host until someone unpairs it in the app (Dock §10.7 has no back channel). First step: an optional manifest address for the app's list of paired hosts, so the host can link straight there. Then an optional unpair page in the app, where the host sends the admin after undocking and the app's own admin confirms with one click and returns. No new trust and no secret; apps without it keep working as today. Pairs with Disconnect SHIP (C29).

### Docked: SHIP and HomePort as one app, still open
- [ ] (docked) Dock note: hosts set the frame's `color-scheme` to the theme they send (S, SH-47; HomePort fixes its side) [M2]
- [ ] (docked) Dock: a host that undocks an app tells it (S, SH-42; HomePort sends it, SHIP listens) [M2]
- [ ] (docked) Dock: how a host knows that a card is asking something, so it can hide its own buttons (S, SH-29, SH-31; both apps) [M2]
- [ ] (docked) Dock: Escape and the click guard inside a card, checked against what both apps need (S, SH-45, SH-48) [M2]
- [ ] (docked) Dock: a card says who it's showing, so one frame can serve a whole page (M, SH-16; both apps) [M2]
- [ ] (docked) Agree whether a confirm in one app may count in the other, or each app keeps its own (M, SH-30) [M2]

## Later (after suite v1)
- [ ] A one-file install that brings up HomePort, SHIP and Rigging paired (or Rigging's bootstrap, whichever lands first)
- [ ] Decide whether monitoring outgrows HomePort and needs its own app
- [ ] An OwnWaters GitHub organization for the family

## Waiting on a decision
- (none)

## Done recently
- [x] (docked) Contract C30: using a portal keeps the SHIP sign-in alive ([OwnWaters #64](https://github.com/joshlove007/OwnWaters/pull/64), SH-15) [M1]
- [x] (docked) Dock 1.7: a wish for "everything works inside", and the tab's path when pairing ([OwnWaters-Dock #10](https://github.com/joshlove007/OwnWaters-Dock/pull/10), SH-01, SH-10) [M2]
- [x] (docked) Contract C29: Connect SHIP, one approval in each app ([OwnWaters #60](https://github.com/joshlove007/OwnWaters/pull/60), SH-04, SH-11) [M1]
- [x] (docked) Contract C12 says whether anybody can set up a second factor, `mfaAvailable` ([OwnWaters #62](https://github.com/joshlove007/OwnWaters/pull/62), SH-19) [M2]
- [x] Moved the Dock protocol (revision 1.2.0) from HomePort to [OwnWaters-Dock](https://github.com/joshlove007/OwnWaters-Dock) ([OwnWaters-Dock #1](https://github.com/joshlove007/OwnWaters-Dock/pull/1)) [M0]
- [x] Refreshed the docs with Rigging's wider scope, the front door split, front door only mode and the Library repo
- [x] Repo names in links: OwnWaters and OwnWaters-Dock ([#1](https://github.com/joshlove007/OwnWaters/pull/1))
- [x] Vision, feature ownership, docked and connected matrix, contract registry, roadmap and decisions
- [x] Family name, mark and words
- [x] The OwnWaters-Dock repo, ready for the Dock spec
