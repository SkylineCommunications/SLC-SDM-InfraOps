# ITM-011: Asset ID free-ID search in candidate batches, lock limit documented

| Field | Value |
|---|---|
| Status | Done (uncommitted, 2026-12-18) |
| Parent track | [TRK-003](../tracks/TRK-003-his-pr34-review-fixes.md) |
| Spec | none |
| Collaboration | 316390 |
| Assignee | Rafael Abranches |
| Created | 2026-12-18 |
| Links | [ITM-010](ITM-010-asset-id-allocation-middleware.md) |
| Findings | #6, #7 (SDM part) |

## Problem

- **#6:** the free-ID loop runs up to 10,000 serial `Assets.Count` calls while holding the lock. After importing `Rack-0001`…`Rack-3000` with the counter at 1, the first allocation times out.
- **#7:** the lock is per process. Two DMAs, or a settings save with a stale `AssetIdNextSequence`, can hand out the same ID or rewind the counter. DB uniqueness (`AssetValidator.cs:152`) blocks the duplicate save, so the user gets an error, not a duplicate.

## Solution (decided 2026-12-18: policy P1, search C)

- **Numbering policy P1:** the counter only moves up. The next ID is the first unused number at or above the counter. Deleted assets' IDs are never reused. IDs entered by hand or imported above the counter are skipped.
- **Search C, candidate batches:** compose the next 50 candidates from the counter, look them up with one exact-match big-OR query on `AssetId`, and take the first one not returned. Repeat with the next 50 if all are taken. `MaxAttempts` (10,000 candidates) still bounds the loop.
- Rejected: a `Contains`/`StartsWith` read (loads every same-prefix asset on each create), and regex + descending order (string order ranks `Rack-9999` above `Rack-10000`, so it is wrong past the digit width).
- Add on the lock: `// shortcut: per-process lock, two DMAs can pick the same ID (DB uniqueness rejects the save); upgrade to a DOM-level compare-and-swap if multi-DMA allocation becomes common.`

## Acceptance criteria

1. With existing IDs at or above the counter, allocation returns the first unused one. Each query reads at most 50 rows.
2. Existing IDs 0001–0003 and 0007 with the counter at 1 give 0004, 0005, 0006, 0008, and the counter ends at 9.
3. The `shortcut:` comment is on the lock.
4. `dotnet build` and `dotnet test` on `SLC-SDM-InfraOps.slnx` are green.
## Out of scope

- Read-only `AssetIdNextSequence` in the LCA settings form (InfraOps, LCA approval needed).

## Result (2026-12-18)

- Implemented as above (`AssetIdGenerator.Sequence.NextFree`, `ReadByBigOrFilter` with `AssetId.Equal`). In the normal case this is one query returning 0 rows.
- Tests: `Create_AutoIdEnabled_IdsAboveCounter_AreSkippedAndCounterOnlyGoesUp` (AC2) and `Create_AutoIdEnabled_SkipsIdsAlreadyInUse` (50 used IDs, so the second batch is needed; expects `-0051`). The number of queries is not asserted.
- Full SDM suite: 2,718 passed, 0 failed.