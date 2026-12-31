<p align="center">
  <img src="docs/branding/ownwaters-mark.svg" width="112" alt="OwnWaters">
</p>

<h1 align="center">OwnWaters</h1>

<p align="center"><strong>Your apps. Your hardware. Your cloud.</strong><br>One sign-in. One front door. Open source.</p>

OwnWaters is a family of separate, open-source apps that turn the hardware and apps you already have into your own
cloud. Each app works on its own. Together they feel like one product.

| App | What it does | Repo |
|---|---|---|
| **HomePort** | The front door: portal, launcher and search, a reverse-proxy gate with access rules, alerts and the Logbook, and the host that docks the other apps | [joshlove007/HomePort](https://github.com/joshlove007/HomePort) |
| **SHIP** | Identity: directory self-service, an admin console and helpdesk, two-factor and recovery, and (planned) the suite's sign-in provider | [joshlove007/SHIP](https://github.com/joshlove007/SHIP) |
| **Rigging** | Sets up your cloud and keeps it running: one-click installs from its Library, names, certificates, sign-in and network setup, health and updates. The place to start | [joshlove007/Rigging](https://github.com/joshlove007/Rigging) |

The things specialist tools already do well stay with them: container managers (Arcane first, others through adapters),
password vaults, photo and file apps. OwnWaters wires them in.

## What's in this repo

This repo holds the suite-level docs and the shared library the apps build on. No app itself lives here.

| Doc | What it answers |
|---|---|
| [Vision](docs/vision.md) | What OwnWaters is, who it's for, and the principles every app follows |
| [Feature ownership](docs/ownership.md) | Which app owns each feature, and how standalone copies step aside |
| [Docked and connected](docs/docked.md) | What each app does alone, connected, and docked in HomePort |
| [Contracts](docs/contracts.md) | Every cross-app contract, its owner, version and where it's written down |
| [Sign-in profile](docs/suite/sign-in-profile.md) | How the apps sign people in, with [test vectors](docs/suite/sign-in-vectors.json) each app runs |
| [Roadmap](docs/roadmap.md) | What blocks what on the way to suite v1 |
| [Decisions](docs/decisions.md) | The suite-level decisions, with dates |
| [Todo lists](todo/README.md) | What each app is doing now, next and later, with checkboxes |
| [Branding](docs/branding/README.md) | The family name, mark and words |
| [Shared library](docs/design-common-library.md) | The code HomePort and Rigging share (`src/`, `tests/`): the look first, then sign-in, users and groups |

Rigging's app catalog lives in [joshlove007/OwnWaters-Library](https://github.com/joshlove007/OwnWaters-Library).

The Dock protocol (how an app docks into HomePort) lives in
[joshlove007/OwnWaters-Dock](https://github.com/joshlove007/OwnWaters-Dock).

## Licence

Apache-2.0, like every OwnWaters app. See [LICENSE](LICENSE) and [NOTICE](NOTICE).
