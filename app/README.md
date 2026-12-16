# R2 for Windows 11 (C#)

Step 1 of the [plan](../docs/PLAN-windows-app.md): the file engine, with no AI and no window yet.

| Project | Content |
|---|---|
| `R2.Core` | `FileEngine` (list, search, create folder, copy, move/rename, recycle, undo), `PathGuard` (allowed folders), `Journal`, Windows Recycle Bin |
| `R2.Core.Tests` | xUnit tests in a temporary folder, with a fake Recycle Bin (`R2_REAL_BIN=1` also tries the real one) |

```powershell
dotnet test app/R2.slnx
```

Rules: nothing is overwritten; deletion goes to the Recycle Bin after confirmation and is refused on drives without one; recycled items are restored from Windows, not by `Undo`.
