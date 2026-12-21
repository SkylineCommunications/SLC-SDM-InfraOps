# ITM-010: Asset ID allocation as middleware

| Field | Value |
|---|---|
| Status | Done (uncommitted, 2026-12-18) |
| Parent track | [TRK-003](../tracks/TRK-003-his-pr34-review-fixes.md) |
| Spec | none |
| Collaboration | 316390 (review remarks from 314051) |
| Assignee | Rafael Abranches |
| Created | 2026-12-18 |
| Links | CAN-003 §4, `JobIdAllocationMiddleware` |
| Findings | #5 |
| Decisions | D3 = allocate only when auto-ID is on and no Asset ID was provided (a provided ID is kept); D4 = remove `GenerateNextAssetId`; CAN-003 change approved (TRK-003) |

## Problem

`AssetIdGenerator.GenerateNextAssetId` is a public helper that reserves a number on every call:

- cancelling, regenerating or changing the class in a wizard burns numbers;
- every consumer (InfraOps Create, Duplicate, UDAPI) has to remember to call it;
- settings are read with `FirstOrDefault` and written with `CreateOrUpdate`;
- CAN-003 does not describe it.

## Solution

Mirror Plan & Build's `JobIdAllocationMiddleware`:

- New internal `Middleware/AssetIdAllocationMiddleware : IBulkRepositoryMiddleware<Asset>`. It acts on single create, bulk create, and the `IsNew` subset of create-or-update. Update, delete, read and count pass through.
- Rules for each new asset:

  | Auto-ID | Asset ID supplied | Result |
  |---|---|---|
  | on | empty | allocate `{Class}-{seq}` |
  | on | set | unchanged: the provided ID is kept, no counter change |
  | off | empty | unchanged; existing validation fails ("Asset ID cannot be empty or whitespace.") |
  | off | set | unchanged (today's behavior) |

- In a bulk, if any asset fails, nothing is allocated and the counter is not advanced.
- The prefix is the name of the asset's Asset Class, read through the Asset Class repository (one read per distinct class in a bulk).
- Register it in `AssetManagementApiHelper` after the identifier middleware and before `AssetValidationMiddleware`, so validation (including uniqueness) sees the allocated ID.
- `AssetIdGenerator`:
  - remove `GenerateNextAssetId` (D4);
  - add internal `AllocateNextAssetId`, which reserves and is used only by the middleware;
  - add public `PeekNextAssetId(className)`, a non-reserving preview for UIs that writes no settings and is not guaranteed;
  - keep `IsAutoAssetIdEnabled` public, so UIs can hide the ID field;
  - read settings with `SingleOrDefault` and write them with `Update`.
- In the same commit, add to CAN-003: "Asset-ID allocation" in the domain-layer slot of the Assets row (§4), and a line next to Job-ID allocation in the domain-layer table.

## Risks

- Breaking change: the 3 InfraOps call sites (Create, Duplicate, UDAPI) must drop `GenerateNextAssetId` in the same InfraOps change that bumps SDM. Duplicate must clear the copied Asset ID when it wants a generated one.
- Imports that carry Asset IDs keep them; the free-ID search skips IDs already in use.

## Acceptance criteria

1. Auto-ID on, empty Asset ID: create stores `{Class}-{seq}` and advances the counter once.
2. Auto-ID on, Asset ID set: the provided ID is kept and the counter is unchanged.
3. Auto-ID off, empty Asset ID: create fails through the existing validation and no settings are written.
4. Auto-ID off, Asset ID set: create succeeds unchanged.
5. Updates never allocate.
6. Bulk create and the new subset of create-or-update allocate one distinct ID per new asset without an ID; provided IDs are kept; an item without a usable Asset Class fails the bulk and leaves the counter unchanged.
7. `PeekNextAssetId` returns the next free ID without changing the counter, so two calls return the same ID.
8. More than one settings instance makes allocation fail (`SingleOrDefault`).
9. CAN-003 matches the code.
10. `dotnet build` and `dotnet test` on `SLC-SDM-InfraOps.slnx` are green.

## Out of scope

- InfraOps call-site migration (TRK-003, waiting for the solution branch).
- The search algorithm and the lock (ITM-011).

## Result (2026-12-18)

- Internal `AllocateAssetIds(api, classNames)` instead of a single-ID `AllocateNextAssetId`. It allocates a whole bulk under one lock, with one settings read and one settings `Update`.
- Failures use the validation exception types: `ValidationResult.ToException()` for a single create, `BulkValidationException<Asset>` for bulk.
- An Asset Class that is missing, or whose name has no letters or digits, fails on the Asset Class field.
- CAN-003 §4 and §7 updated.
- `AssetIdGeneratorTests` rewritten: 16 tests covering AC1–AC8.
- D3 revised the same day: a supplied Asset ID is kept instead of rejected.
