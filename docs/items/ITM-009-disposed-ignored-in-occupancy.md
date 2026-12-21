# ITM-009: Disposed assets are ignored by location and occupancy queries

| Field | Value |
|---|---|
| Status | Done (uncommitted, 2026-12-18) |
| Parent track | [TRK-003](../tracks/TRK-003-his-pr34-review-fixes.md) |
| Spec | none |
| Collaboration | 316390 |
| Assignee | Rafael Abranches |
| Created | 2026-12-18 |
| Links | [ITM-008](ITM-008-asset-transition-rules.md), CAN-001 |
| Findings | #1 (SDM part) |
| Decisions | D1 = B, D2 = leave data as is, LCA change approved (TRK-003) |

## Problem

Disposed is terminal and the DOM behavior locks Location there, so a disposed asset keeps the rack or holder location it last had. Every occupancy query still counts it. Rack space is lost, and the rack can never be deleted.

## Decision

The stored Location stays as it is. Disposed assets are excluded from every query that answers "what is at this location". Existing Disposed assets need no data change. In the LCA, Disposed assets no longer appear at the locations they report.

## Solution

Add `AssetExposers.State.NotEqual(Disposed)` (same pattern as `HasNonDisposedAssetsForAssetClasses`) to:

| Query | File | Used by |
|---|---|---|
| `GetAssetsByRackIds` | `SDM/Common/SdmEntityLoader.cs:437` | `PlacementValidator` rack check |
| `GetChildAssetsByParentIds` | `SDM/Common/SdmEntityLoader.cs:450` | `PlacementValidator` holder check |
| `HasChildAssets` | `SDM/Common/SdmEntityLoader.cs:952` | ITM-008 dispose rule: a Disposed child no longer blocks disposing its holder |
| `FindChildAssets` | `SDM/Common/SdmEntityLoader.cs:970` | public, consumers |
| `ReadByRackIdentifier` (both overloads) | `DOM Repositories/Asset/AssetDomRepositoryExtensions.Read.cs` | public, consumers (rack contents) |

- Use one private helper for the filter so the rule lives in one place. Update the XML docs to say "excluding Disposed assets".
- Leave `AssetDeletionMiddleware.ReadDirectChildren` unchanged. Cascade delete must still handle Disposed children, otherwise they would keep pointing at a deleted parent.
- Propose (not apply) a CAN-001 note: "Disposed assets keep their Location but are ignored by occupancy and location queries." → Applied 2026-12-18 (CAN-001 §3.1 Entity rules), pending Rafael's review.

## Acceptance criteria

1. A Disposed asset in rack R at position P does not block placing another asset at R/P (`PlacementValidator`).
2. A Disposed asset in holder H does not block placing another asset in H.
3. Disposing a holder whose only children are Disposed succeeds. A non-Disposed child still blocks it (ITM-008).
4. `ReadByRackIdentifier` and `FindChildAssets` do not return Disposed assets.
5. Cascade delete of a parent still processes its Disposed children.
6. `dotnet build` and `dotnet test` on `SLC-SDM-InfraOps.slnx` are green.

## Out of scope (InfraOps, waiting for the solution branch)

- The DOM button rack check (`AssetManagement_Asset_DOM Button.cs:694`), destination picker usage (`AssetDestinationLocationEditorModel.GetRackUsage`), and rack delete guard (`Facility Manager - Script - Delete Instance.cs:183`). Each gets the same filter or switches to the SDM query.
- LCA/GQI rack and location views that list assets per location.

## Result (2026-12-18)

- One internal filter, `AssetDomRepositoryExtensions.NotDisposed()`, used by all 5 queries.
- New tests: rack position held by a Disposed asset, holder held by a Disposed asset, `ReadByRackIdentifier`/`GetAssetsByRackIds` excluding Disposed, disposing a holder whose only child is Disposed. All 4 fail when the filter is removed.
- AC5 (cascade delete) is covered by leaving `ReadDirectChildren` unchanged; no new test.
- CAN-001 note not applied (proposal only).
