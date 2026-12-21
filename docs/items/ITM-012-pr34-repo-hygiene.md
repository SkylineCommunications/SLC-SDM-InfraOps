# ITM-012: Repository hygiene from the PR #34 review

| Field | Value |
|---|---|
| Status | Done (uncommitted, 2026-12-18) |
| Parent track | [TRK-003](../tracks/TRK-003-his-pr34-review-fixes.md) |
| Spec | none |
| Collaboration | 316390 (review remarks from 314051) |
| Assignee | Rafael Abranches |
| Created | 2026-12-18 |
| Findings | #4, #8, #11, #12, #13 |

## Problem

- **#4:** `graphify-out/graph.json` (~78k lines) is committed and not in `.gitignore`.
- **#8:** `SDM.FacilityManagement.Common/SlcFacility_ManagementDomIds.cs` shows +1907/−1901 vs `master`, but only +35/−29 ignoring whitespace (the `EarthStation` change). Tabs→spaces and a section reorder hide it and cause merge conflicts.
- **#11:** closing brace on the same line, `Exposers/AssetManagerAppSettingsExposers.g.cs:36`.
- **#12:** closing brace on the same line, `Mappers/AssetManagerAppSettingsDomMapper.g.cs:33`.
- **#13:** broken indentation in `SDM.AssetManagementTests/AssetManagerAppSettings/AssetIdGeneratorTests.cs:84-92`.

## Solution

- `git rm --cached -r graphify-out` and add `graphify-out/` to `.gitignore`.
- Restore `SlcFacility_ManagementDomIds.cs` from `origin/master` and reapply only the real `EarthStation` lines (from `git diff -w`).
- Fix the two braces and the test indentation by hand. The `.g.cs` generator is not in this repository; note that a regeneration may reintroduce #11/#12.

## Acceptance criteria

1. `git ls-files graphify-out` is empty; `graphify-out/` is ignored.
2. `git diff --stat origin/master -- SDM.FacilityManagement.Common/SlcFacility_ManagementDomIds.cs` equals the whitespace-ignoring diff (~35/29 lines).
3. The two closing braces are on their own line; the test file is consistently indented.
4. `dotnet build` and `dotnet test` on `SLC-SDM-InfraOps.slnx` are green.

## Result (2026-12-18)

- DomIds: 7 insertions and 1 deletion vs `origin/master`, all `EarthStation`; tabs, BOM and CRLF match master.
- #13 is resolved by the ITM-010 rewrite of `AssetIdGeneratorTests`.
- `graphify-out/` is untracked and ignored. The local files are kept.
