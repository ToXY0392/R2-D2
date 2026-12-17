# Native shell

> Part of the JavaScript draft, not validated. The C# rewrite replaces it: [plan](../docs/PLAN-windows-app.md).

The Tauri shell embeds WebView2 and starts the Node bridge with an installed Node.js runtime when the R2 API is not already listening on port 8787. The MSI includes only the runtime scripts and dependencies, not ignored encyclopedia data. Writable permissions, rules, and encyclopedia data go into the per-user app data folder. Closing the window hides it in the tray; use **Quit R2-D2** to stop the bridge and exit.

The global shortcut is **Ctrl+Shift+R**. Starting with Windows is disabled by default and can be enabled from the tray menu.

The MSI release workflow is disabled for version tags (it would publish the draft); it can only be started by hand and publishes a draft GitHub release with the updater manifest. Keep the tag version aligned with `native/tauri.conf.json`. Before releasing, configure the GitHub Actions variable `TAURI_SIGNING_PUBLIC_KEY` and secret `TAURI_SIGNING_PRIVATE_KEY` with a matching Tauri updater key pair. The repository does not contain signing keys. Windows Authenticode signing also requires a code-signing certificate.

From the repository root, install the Node dependencies, build the local page, then run:

```powershell
npm ci --omit=dev
node local/build.js
cargo run --manifest-path native/Cargo.toml
```

Windows builds require the Rust MSVC toolchain, Visual Studio C++ Build Tools, a Windows SDK, and the WebView2 Runtime.
