# ITM-009: Network Discovery SDM domain

| Field | Value |
|---|---|
| Status | Done |
| Parent track | none |
| Spec | none |
| Collaboration | 316382 |
| Assignee | Tomás Martins |
| Created | 2026-12-21 |
| Links | CAN-001, CAN-002, CAN-003 |

## Problem

The Network Discovery DOM model was in the main InfraOps solution: the DOM ids, the record types, a hand-written DOM store and the GQI row builders. The rule is that DOM models live in SDM.

## Solution

- New `SDM.NetworkDiscovery.Common` package for module `infraops_network_discovery`:
  - `DiscoveryScan` and `DiscoveredDevice` models, with generated repositories, mappers and exposers;
  - validation middleware: scan state, non-negative counts, device scan id, review state, and the 4 KB evidence limit;
  - `NetworkDiscoveryApiHelper`;
  - bounded store extensions: `Get`, `Save`, `GetActive`, `GetLatest`, `Delete`, `Count`, `SaveMany`, `Read`, `DeleteMany`, `ReadById` (at most 100 ids) and `UpdateMany` (review fields only);
  - a DOM mock module for tests.
- New `SDM.NetworkDiscovery.GQI` package:
  - helper extensions for `GQIDMS` and `OnInitInputArgs`;
  - the device filter, the sorted and windowed device read, and the latest-scans read.
- No Automation or Protocol package: the only script builds the helper from its connection.

## Acceptance criteria

1. Every field of both models round-trips through the DOM mock, and dates come back as UTC.
2. New scans default to Queued and new devices to New.
3. Saving twice with the same id updates the record and does not duplicate it.
4. Invalid records are rejected with `InvalidOperationException("DataMiner could not save all discovery records.")`, and nothing is stored.
5. `ReadById` returns empty for no ids and throws `ArgumentException` above 100 ids.
6. `UpdateMany` changes only the review fields and throws for a missing device.
7. The GQI window is correct for an unaligned offset and for each sort order.
8. The packaging test lists `SDM.NetworkDiscovery.Common` without duplicate public types.
9. `dotnet build` and `dotnet test` on `SLC-SDM-InfraOps.slnx` are green.

## Out of scope

- Scan execution, SNMP and ICMP probing, and device matching. These stay in the main solution's Automation script.

## Results

- `dotnet test SLC-SDM-InfraOps.slnx -c Debug`: all green. PackagingTests 4, NetworkDiscovery.Tests 17, InfraOpsProperties 319 (3 skipped), PlanAndBuild 433 (7 skipped), FacilityManagement 582, AssetManagement 1366 (2 skipped).
- `dotnet pack -p:Version=1.0.2-alpha24-his8-nd1`: 20 packages in the local feed.
- Consumed by SLC-S-InfraOps (ITM-087 step 6b): the script and both GQIs build; 173/173 discovery tests pass.
