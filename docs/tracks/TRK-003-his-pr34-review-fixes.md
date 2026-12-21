# TRK-003: HIS PR #34 review fixes

| Field | Value |
|---|---|
| Status | Active: SDM side done, InfraOps side pending |
| Owner | Rafael Abranches |
| Created | 2026-12-18 |
| Collaboration | [316390](https://collaboration.dataminer.services/task/316390) |
| Branch | `custom/HIS-pr34-review-fixes` (from `custom/HIS` @ `a6f3fa7`, SDM `1.0.2-alpha24-his7`) |

## Goal

Resolve the review findings on [SLC-SDM-InfraOps PR #34](https://github.com/SkylineCommunications/SLC-SDM-InfraOps/pull/34) (including Daniela's remarks from task 314051) on the `custom/HIS` branches. PR #34 is view-only and is never approved.

## Scope

SDM side of the findings in the task attachment `SDM-PR34-HIS-review-findings.md`. Finding numbers (#n) below refer to that file.

## Work-items

| ID | Title | Findings | Status | Depends on |
|---|---|---|---|---|
| [ITM-009](../items/ITM-009-disposed-ignored-in-occupancy.md) | Disposed assets are ignored by location and occupancy queries | #1 (SDM part) | Done | — |
| [ITM-010](../items/ITM-010-asset-id-allocation-middleware.md) | Asset ID allocation as middleware | #5 | Done | — |
| [ITM-011](../items/ITM-011-asset-id-free-search.md) | Asset ID free-ID search in candidate batches, lock limit documented | #6, #7 (SDM part) | Done (with ITM-010) | ITM-010 |
| [ITM-012](../items/ITM-012-pr34-repo-hygiene.md) | Repository hygiene from the PR #34 review | #4, #8, #11, #12, #13 | Done | — |

## Decisions (Rafael, 2026-12-18)

| ID | Question | Decision |
|---|---|---|
| D1 | #1: clear Location on entering Disposed (A) or filter Disposed out of the occupancy queries (B)? | **B.** Location is kept; Disposed assets are ignored in location calculations. |
| D2 | Already-Disposed assets that still hold a location? | **Leave them.** Covered by D1. |
| D3 | When does the allocation middleware assign an Asset ID? | **Only when auto-ID is on and no Asset ID was provided.** A provided Asset ID is always kept (also for imports). Auto-ID off with an empty ID fails through the existing validation. (Revised 2026-12-18; the first version rejected supplied IDs.) |
| D4 | `GenerateNextAssetId`: remove or obsolete? | **Remove.** Nothing in SDM needs it once the middleware allocates; UIs use `PeekNextAssetId`. |
| LCA | Disposed assets in LCA location views | **Approved:** Disposed assets no longer show up at the locations they report. |
| CAN-003 | Asset-ID allocation row | **Approved**; applied together with the ITM-010 code. |

## Outside this repository (waiting for the InfraOps solution branch)

- #2 Submit Transfer transitions before setting the destination (`Field Operations - Interactive - Submit Transfer.cs:221`).
- #3 UDAPI `transitionstatus` / TMF639 cannot enter In Transit on his7 (`custom/HIS` only).
- #7 InfraOps part: make `AssetIdNextSequence` read-only in the LCA settings form. **LCA change: needs owner approval.**
- #10 tmf-v5 `AssetDestinationHelper.TransitionToInTransitAndSave` partial-write error mapping.
- ITM-009 consumer side: Disposed filter in the DOM button rack check, destination picker usage, rack delete guard, and LCA/GQI per-location asset lists.
- **ITM-010 consumer move (breaking, do with the SDM bump):** Create, Duplicate and UDAPI no longer compile against this SDM. They stop calling `GenerateNextAssetId` (removed) and leave Asset ID empty to get a generated one; preview uses `PeekNextAssetId`. Duplicate clears the copied Asset ID.

## Manual actions

- #9 PR #34 description updated 2026-12-18 (Resource removal noted as on `master`; #43–#45 and the In Transit breaking change described; view-only note added).

## Not checked

AFM rack elevation occupancy query; other InfraOps In Transit callers; InfraOps import behavior with auto-ID on (ITM-010 risk); live DataMiner system.
