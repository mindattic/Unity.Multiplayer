---
layer: release
status: living
---
# Unity.Multiplayer — Release charter

> The one finish line this repo is working toward. Every open ticket in this repo sits under one of the epics
> below, and every epic is part of the milestone. Work that does not fit is out of scope until this milestone is
> reached (owner, 2026-11-27, MAT-T319).

## 1. What this is
The kit for multiplayer Unity 6 games (`com.mindattic.unity.multiplayer`, on Netcode for GameObjects): attribute
RPCs and synced fields, listen or dedicated server from one codebase, join by IP or code, roster, votes, keyed
objects, bots, a test kit, the `mp-host` deploy CLI and the New Game wizard.

## 2. The milestone: Unity.Multiplayer 3 {#milestone}
- **Milestone:** MS-37, "Unity.Multiplayer 3: the Relay release its games build on"
- **Published means:** a local UPM package consumed by `file:` path from the sibling checkout, with its docs site
  at [mindattic.github.io/Unity.Multiplayer](https://mindattic.github.io/Unity.Multiplayer/). The games that
  consume it today: Unity.Cursory, Unity.Rea.Chain, Unity.Rea.Hare, Unity.Rea.Incognito, Unity.Rea.Overworld,
  Unity.Rea.ProjectVania, Unity.Rea.QuickDuel and Unity.Rea.Ricochet.
- **The natural stopping point:** 2.0.0 shipped the one-stop kit; the CHANGELOG's `[Unreleased]` section already
  holds the next coherent release (Unity Relay for a home host, the Multiplayer-ready standard, the test-kit define
  fix, seat and bot fixes). Cutting it as whole-number release 3 (HOUSE-LAW-1), with every consumer compiling,
  gives the games one stable version to build on.

## 3. Done when (acceptance checks)
1. build — the repo's .NET projects (src, server, tests) build clean on main.
2. exists — `unity/com.mindattic.unity.multiplayer/package.json` is 3.0.0 and CHANGELOG.md has a `[3]` section.
3. signoff — Unity.Cursory on release 3: host, join by code, play a level together.

## 4. Epics, in priority order
| Priority | Epic (ticket) | What it delivers | Features |
|---|---|---|---|
| 900 | UM-T97 Stable kit | Bug-hunted; every consumer compiles | UM-T99 Bug hunt (990): UM-T94 · UM-T100 Consumers compile (980): UM-T103 |
| 800 | UM-T98 Release 3 | Version 3 cut with current docs | UM-T101 Version and changelog (890): UM-T104 · UM-T102 Docs for release 3 (880): UM-T105 (docs/ on the wiki; the GitHub Page is the brochure) |

Order: UM-T104 (cut release 3) requires UM-T94 and UM-T103; UM-T105 (publish docs) requires UM-T104.

## 5. Out of scope (not before this milestone)
Release 3 finishes the kit: nothing is deferred to a later milestone. What the kit will never do (other
transports or backends than NGO, matchmaking or hosting providers beyond the ones it has, kit features no game asked
for) is listed once, with its reason, in [SPEC.md §2.2](SPEC.md#22-never-in-the-product).

## 6. Current verified state
v2.0.0 (the New Game wizard and template, the kit docs) plus the `[Unreleased]` work listed in CHANGELOG.md:
Unity Relay join codes for a home host (67d4f11, UM-T71), the Multiplayer-ready standard (1056d3b, UM-T74), the
clean-checkout compile fix (6ce6f99, UM-T72), host-seat protection (b600fb3, UM-T77), bot join fixes (8da0c85,
UM-T76), SSH and cloud-init fixes (UM-T87 to UM-T89), and the shared run menu (3337fef, MAT-T310).

## 7. Decision record
- 2026-11-27 — charter drafted from README/BIBLE/CHANGELOG/tickets (CUR-T36). Legion vote: **Approve**, plurality
  quorum, 9 of 9; no dissent.
- Triage: 1 open → done 0, duplicate 0, wont-do 0, kept 1 (UM-T94); new tasks 3 (UM-T103 to UM-T105).
- 2026-11-30 — MAT-T360 consolidation (MAT-T395): 4 open tasks → done 0, superseded 0, wont-do 0, kept 4 (UM-T102
  and UM-T105 reworded: the GitHub Page is the brochure and the docs go to the wiki); spec: built 35, active 4, next
  milestones 0 stories. MS-37 is the finished product.
