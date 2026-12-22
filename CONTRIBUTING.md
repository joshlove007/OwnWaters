# Contributing to OwnWaters

This repo holds suite-level docs: the vision, who owns what, the cross-app contracts and the roadmap. Each app's own
design and code live in its repo ([HomePort](https://github.com/joshlove007/HomePort),
[SHIP](https://github.com/joshlove007/SHIP), [Rigging](https://github.com/joshlove007/Rigging)).

## How changes work

- All changes go through pull requests to `main`, with an approving review.
- A change to a **contract** (an entry in [docs/contracts.md](docs/contracts.md)) is made in the owner's repo first.
  This repo then updates the entry: version, doc path and status.
- A change to **ownership** ([docs/ownership.md](docs/ownership.md)) needs the agreement of every app it touches and
  goes in [docs/decisions.md](docs/decisions.md) with its date.
- Plain words, short sentences, no em dashes.

## Clean room

OwnWaters borrows **ideas** from other self-hosting tools, never their code, recipes, text or artwork. Don't read the
source of source-available tools (for example Cosmos Cloud) or of Organizr while writing for this project. Notes in
our own words from using a tool are fine.

## Never commit

Secrets, tokens, keys, real host names and addresses from anyone's setup, or details of anyone's security incidents.
