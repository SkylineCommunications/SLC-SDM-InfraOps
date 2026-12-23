# ITM-008: Asset and Asset Class transition rules

| Field | Value |
|---|---|
| Status | Done |
| Parent track | [TRK-001](../tracks/TRK-001-sdm-unit-testing.md) |
| Spec | none |
| Collaboration | 310997 |
| Assignee | Tomás Martins |
| Created | 2026-11-26 |
| Links | [ITM-007](ITM-007-transition-guard-hardening.md), CAN-003 V8 |
| Review follow-up | 304004 |

## Problem

The transition guard from ITM-005/006/007 had no rules. Two transitions need a database-backed check:

- deprecating an Asset Class that assets still use;
- disposing an Asset that still holds other assets.

## Solution

- `AssetClassValidator.ValidateTransitionRules`:
  - applies when the target state is Deprecated;
  - fails if any non-Disposed asset uses the class;
  - uses the existing `SdmEntityLoader.HasNonDisposedAssetsForAssetClasses`, which counts without loading assets.
- `AssetValidator.ValidateTransitionRules`:
  - applies when the target state is Disposed;
  - fails if any asset is currently placed in its holders (`Location.ParentAsset`) or moving into one (`DestinationLocation.ParentAsset`);
  - uses the new `SdmEntityLoader.HasChildAssets`, which also only counts.
- Both rules run on `TransitionTo`, which throws on failure, and on the public `ValidateTransition`, which returns a result instead.

## Acceptance criteria

1. Deprecating an Asset Class used by a non-Disposed asset throws `ValidationException`, and the state is unchanged.
2. Deprecating an Asset Class whose only assets are Disposed succeeds.
3. Disposing an Asset that has a child in a holder throws `AssetTransitionValidationException`, the state is unchanged, and `ValidateTransition` returns invalid.
4. Disposing an Asset with no children succeeds.
5. Disposing an Asset with an incoming child is blocked and leaves the parent state unchanged.
6. Missing Asset repositories or parent identifiers fail closed instead of returning "no children".
7. `dotnet build` and `dotnet test` on `SLC-SDM-InfraOps.slnx` are green.

## Review follow-up (2026-12-02)

- `HasChildAssets` combines `Location.ParentAsset` and `DestinationLocation.ParentAsset` in one count query.
- `HasChildAssets` returns `true` only for actual matches. It rejects a missing identifier or unavailable repository rather than reporting a match. The validators turn missing query context into a specific validation failure before calling the loader. Empty Asset Class ID lists still mean there is nothing to check.
- Tests distinguish no matching children from missing query context, verify the UI failure messages, and cover incoming child references.

Full solution build and test results are recorded in [ITM-007](ITM-007-transition-guard-hardening.md#review-follow-up-2026-12-02).

## Shelf branch merge follow-up (304004)

**Status: Done.** Both validators use the shared transition flow. A Shelf with a placed child still cannot transition to `NotAvailable`; the general disposal rule covers placed and incoming children for all assets, including Shelves.

Verification: `dotnet build .\SLC-SDM-InfraOps.slnx --no-restore` succeeded. `dotnet test .\SLC-SDM-InfraOps.slnx --no-build --no-restore` reported 2,585 passed, 12 skipped, 0 failed.

## Shelf concept merge with `custom/HIS` (310997, PR #47)

**Status: Done.** Placement validation keeps the Shelf rules on top of the batched class and device type loading from `custom/HIS`. Loaded parent assets are part of that preload, because the Shelf checks read the parent's class and device type. Tests from both branches are kept.

Verification: `dotnet build .\SLC-SDM-InfraOps.slnx` succeeded. `dotnet test .\SLC-SDM-InfraOps.slnx --no-build --no-restore` reported 2,731 passed, 12 skipped, 0 failed.

## Out of scope

- New rules for other target states or other entities.
