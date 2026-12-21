# Transfer bench — fact sheet

Measures a folder copy of 10,000 small files (100 folders × 100 files, 2 KB each), one file at a time against the parallel copy chosen by `TransferPlan`. Code: `TransferBench` in [TransferPlanTests.cs](../../app/R2.Core.Tests/TransferPlanTests.cs). It runs only when asked, in a temporary folder:

```powershell
$env:R2_BENCH = "1"; dotnet test app/R2.slnx --filter TransferBench --logger "console;verbosity=detailed"
```

| Date | Disk | Before (1 at a time) | After (parallel) |
|---|---|---|---|
| 2026-12-18 | NVMe, 16 copies at once | 5.1 s | 1.9 s |

Not measured yet: USB stick, hard disk, network share (they use 1 or 2 copies at once).
