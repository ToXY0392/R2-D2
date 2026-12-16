#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

use std::{
    error::Error,
    fs,
    io::{self, Read, Write},
    net::{SocketAddr, TcpStream},
    path::PathBuf,
    process::{Child, Command},
    sync::Mutex,
    thread,
    time::Duration,
};

use tauri::{
    image::Image,
    menu::{CheckMenuItem, Menu, MenuItem, PredefinedMenuItem},
    webview::WebviewWindowBuilder,
    AppHandle, Manager, RunEvent, WebviewUrl, WindowEvent, Wry,
};
use tauri_plugin_autostart::{MacosLauncher, ManagerExt as AutostartManagerExt};
use tauri_plugin_global_shortcut::{
    Builder as GlobalShortcutBuilder, GlobalShortcutExt, ShortcutState,
};
use tauri_plugin_updater::UpdaterExt;

struct BridgeProcess(Mutex<Option<Child>>);

fn main() {
    if let Err(error) = run() {
        show_error(&format!("R2-D2 could not start:\n{error}"));
    }
}

fn run() -> Result<(), Box<dyn Error>> {
    let shortcut_plugin = GlobalShortcutBuilder::new().build();

    tauri::Builder::default()
        .plugin(tauri_plugin_autostart::init(
            MacosLauncher::LaunchAgent,
            None,
        ))
        .plugin(shortcut_plugin)
        .plugin(tauri_plugin_updater::Builder::new().build())
        .setup(|app| {
            let shortcut_registration =
                app.global_shortcut()
                    .on_shortcut("Ctrl+Shift+R", |app, _shortcut, event| {
                        if event.state() == ShortcutState::Pressed {
                            toggle_main_window(app);
                        }
                    });
            if let Err(error) = shortcut_registration {
                show_error(&format!("R2-D2 started without Ctrl+Shift+R: {error}"));
            }

            let child = ensure_bridge(app.handle())?;
            app.manage(BridgeProcess(Mutex::new(child)));

            let startup_enabled = app.autolaunch().is_enabled()?;
            let open_item = MenuItem::with_id(app, "open", "Open R2-D2", true, None::<&str>)?;
            let startup_item = CheckMenuItem::with_id(
                app,
                "startup",
                "Start R2-D2 with Windows",
                true,
                startup_enabled,
                None::<&str>,
            )?;
            let startup_item_handler = startup_item.clone();
            let updates_item =
                MenuItem::with_id(app, "updates", "Check for updates", true, None::<&str>)?;
            let separator = PredefinedMenuItem::separator(app)?;
            let quit_item = MenuItem::with_id(app, "quit", "Quit R2-D2", true, None::<&str>)?;
            let menu = Menu::with_items(
                app,
                &[
                    &open_item,
                    &updates_item,
                    &startup_item,
                    &separator,
                    &quit_item,
                ],
            )?;

            tauri::tray::TrayIconBuilder::new()
                .icon(tray_icon())
                .menu(&menu)
                .tooltip("R2-D2")
                .on_menu_event(move |app, event| match event.id().as_ref() {
                    "open" => show_main_window(app),
                    "updates" => check_for_updates(app.clone()),
                    "startup" => toggle_autostart(app, &startup_item_handler),
                    "quit" => app.exit(0),
                    _ => {}
                })
                .build(app)?;

            let app_handle = app.handle().clone();
            thread::spawn(move || {
                if let Err(error) = create_main_window(&app_handle) {
                    show_error(&format!("R2-D2 could not open its local window:\n{error}"));
                }
            });
            Ok(())
        })
        .on_window_event(|window, event| {
            if let WindowEvent::CloseRequested { api, .. } = event {
                api.prevent_close();
                if let Err(error) = window.hide() {
                    show_error(&format!("R2-D2 could not hide its window:\n{error}"));
                }
            }
        })
        .build(tauri::generate_context!())?
        .run(|app, event| {
            if matches!(event, RunEvent::Exit) {
                stop_bridge(app);
            }
        });

    Ok(())
}

fn ensure_bridge(app: &AppHandle) -> Result<Option<Child>, Box<dyn Error>> {
    let root = find_project_root(app)?;
    let already_listening = port_is_open()?;
    let mut child = if already_listening {
        None
    } else {
        let data_dir = app.path().app_data_dir()?;
        fs::create_dir_all(&data_dir)?;

        let mut command = Command::new("node");
        command.arg("local/server.js").current_dir(&root);
        if std::env::var_os("R2_EXE_PATH").is_none() {
            command.env("R2_EXE_PATH", std::env::current_exe()?);
        }

        for (variable, file_name) in [
            ("R2_PERMS", "autorisations.json"),
            ("R2_RULES", "rules.json"),
        ] {
            if std::env::var_os(variable).is_none() {
                let existing_file = root.join("local").join(file_name);
                let path = if existing_file.is_file() {
                    existing_file
                } else {
                    data_dir.join(file_name)
                };
                command.env(variable, path);
            }
        }

        if std::env::var_os("R2_ENCYCLO_DIR").is_none() {
            let existing_data = root.join("local").join("encyclo");
            let path = if existing_data.join("pages.jsonl").is_file() {
                existing_data
            } else {
                data_dir.join("encyclo")
            };
            fs::create_dir_all(&path)?;
            command.env("R2_ENCYCLO_DIR", path);
        }

        Some(command.spawn()?)
    };

    for _ in 0..60 {
        if bridge_is_ready()? {
            return Ok(child);
        }
        if let Some(process) = child.as_mut() {
            if let Some(status) = process.try_wait()? {
                return Err(io::Error::other(format!(
                    "node local/server.js exited before becoming ready ({status})"
                ))
                .into());
            }
        }
        thread::sleep(Duration::from_millis(200));
    }

    if let Some(mut process) = child.take() {
        if process.try_wait()?.is_none() {
            process.kill()?;
            process.wait()?;
        }
    }
    let reason = if already_listening {
        "Port 8787 is occupied, but it is not serving the R2 API."
    } else {
        "node local/server.js did not serve the R2 API within 12 seconds."
    };
    Err(io::Error::new(io::ErrorKind::TimedOut, reason).into())
}

fn find_project_root(app: &AppHandle) -> Result<PathBuf, Box<dyn Error>> {
    let mut candidates = Vec::new();
    if let Ok(current_dir) = std::env::current_dir() {
        candidates.push(current_dir);
    }
    if let Ok(executable) = std::env::current_exe() {
        candidates.extend(executable.ancestors().map(PathBuf::from));
    }
    candidates.push(app.path().resource_dir()?);

    for candidate in candidates {
        if candidate.join("local/server.js").is_file() {
            return Ok(candidate);
        }
    }

    Err(io::Error::new(
        io::ErrorKind::NotFound,
        "Could not locate local/server.js beside the application or in its resources.",
    )
    .into())
}

fn port_is_open() -> io::Result<bool> {
    let address = SocketAddr::from(([127, 0, 0, 1], 8787));
    match TcpStream::connect_timeout(&address, Duration::from_millis(300)) {
        Ok(_) => Ok(true),
        Err(error)
            if matches!(
                error.kind(),
                io::ErrorKind::ConnectionRefused | io::ErrorKind::TimedOut
            ) =>
        {
            Ok(false)
        }
        Err(error) => Err(error),
    }
}

fn bridge_is_ready() -> io::Result<bool> {
    let address = SocketAddr::from(([127, 0, 0, 1], 8787));
    let mut stream = match TcpStream::connect_timeout(&address, Duration::from_millis(300)) {
        Ok(stream) => stream,
        Err(error)
            if matches!(
                error.kind(),
                io::ErrorKind::ConnectionRefused | io::ErrorKind::TimedOut
            ) =>
        {
            return Ok(false);
        }
        Err(error) => return Err(error),
    };
    stream.set_read_timeout(Some(Duration::from_millis(300)))?;
    stream
        .write_all(b"GET /api/status HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n")?;

    let mut response = Vec::new();
    match stream.read_to_end(&mut response) {
        Ok(_) => Ok(is_r2_status_response(&String::from_utf8_lossy(&response))),
        Err(error) if error.kind() == io::ErrorKind::TimedOut => Ok(false),
        Err(error) => Err(error),
    }
}

fn is_r2_status_response(response: &str) -> bool {
    let Some(status_line) = response.lines().next() else {
        return false;
    };
    status_line.split_whitespace().nth(1) == Some("200") && response.contains("\"lmstudio\"")
}

fn create_main_window(app: &AppHandle) -> Result<(), Box<dyn Error>> {
    let url = "http://localhost:8787".parse()?;
    WebviewWindowBuilder::new(app, "main", WebviewUrl::External(url))
        .title("R2-D2")
        .inner_size(1100.0, 860.0)
        .min_inner_size(800.0, 600.0)
        .build()?;
    Ok(())
}

fn show_main_window(app: &AppHandle) {
    let Some(window) = app.get_webview_window("main") else {
        show_error("The R2-D2 window is not available yet.");
        return;
    };
    if let Err(error) = window.show().and_then(|_| window.set_focus()) {
        show_error(&format!("R2-D2 could not show its window:\n{error}"));
    }
}

fn toggle_main_window(app: &AppHandle) {
    let Some(window) = app.get_webview_window("main") else {
        show_error("The R2-D2 window is not available yet.");
        return;
    };
    match window.is_visible() {
        Ok(true) => {
            if let Err(error) = window.hide() {
                show_error(&format!("R2-D2 could not hide its window:\n{error}"));
            }
        }
        Ok(false) => {
            if let Err(error) = window.show().and_then(|_| window.set_focus()) {
                show_error(&format!("R2-D2 could not show its window:\n{error}"));
            }
        }
        Err(error) => show_error(&format!("R2-D2 could not inspect its window:\n{error}")),
    }
}

fn toggle_autostart(app: &AppHandle, item: &CheckMenuItem<Wry>) {
    let manager = app.autolaunch();
    let enabled = match manager.is_enabled() {
        Ok(enabled) => enabled,
        Err(error) => {
            show_error(&format!(
                "Could not read the Windows startup setting:\n{error}"
            ));
            return;
        }
    };
    let result = if enabled {
        manager.disable()
    } else {
        manager.enable()
    };
    if let Err(error) = result {
        show_error(&format!(
            "Could not update the Windows startup setting:\n{error}"
        ));
        return;
    }
    match manager.is_enabled() {
        Ok(enabled) => {
            if let Err(error) = item.set_checked(enabled) {
                show_error(&format!("Could not update the tray menu:\n{error}"));
            }
        }
        Err(error) => show_error(&format!(
            "Could not verify the Windows startup setting:\n{error}"
        )),
    }
}

fn check_for_updates(app: AppHandle) {
    tauri::async_runtime::spawn(async move {
        let updater = match app.updater() {
            Ok(updater) => updater,
            Err(error) => {
                show_error(&format!("Could not configure the R2-D2 updater:\n{error}"));
                return;
            }
        };
        match updater.check().await {
            Ok(Some(update)) => {
                let prompt = format!("R2-D2 {} is available. Install it now?", update.version);
                if confirm_update(&prompt) {
                    if let Err(error) = update.download_and_install(|_, _| {}, || {}).await {
                        show_error(&format!("Could not install the R2-D2 update:\n{error}"));
                    }
                }
            }
            Ok(None) => show_info("R2-D2 is up to date."),
            Err(error) => show_error(&format!("Could not check for R2-D2 updates:\n{error}")),
        }
    });
}

fn stop_bridge(app: &AppHandle) {
    let state = app.state::<BridgeProcess>();
    let mut child = match state.0.lock() {
        Ok(child) => child,
        Err(error) => {
            show_error(&format!("Could not access the R2 bridge process:\n{error}"));
            return;
        }
    };
    let Some(mut process) = child.take() else {
        return;
    };
    match process.try_wait() {
        Ok(Some(_)) => {}
        Ok(None) => {
            if let Err(error) = process.kill() {
                show_error(&format!("Could not stop the R2 bridge:\n{error}"));
            } else if let Err(error) = process.wait() {
                show_error(&format!(
                    "Could not wait for the R2 bridge to stop:\n{error}"
                ));
            }
        }
        Err(error) => show_error(&format!(
            "Could not inspect the R2 bridge process:\n{error}"
        )),
    }
}

fn tray_icon() -> Image<'static> {
    let size = 32u32;
    let mut rgba = vec![0; (size * size * 4) as usize];
    for y in 0..size {
        for x in 0..size {
            let dx = x as i32 - 15;
            let dy = y as i32 - 15;
            let radius_squared = dx * dx + dy * dy;
            let pixel = if radius_squared > 196 {
                [0, 0, 0, 0]
            } else if radius_squared > 144 {
                [111, 216, 255, 255]
            } else if (12..=19).contains(&x) && (12..=19).contains(&y) {
                [255, 224, 102, 255]
            } else {
                [5, 8, 18, 255]
            };
            let index = ((y * size + x) * 4) as usize;
            rgba[index..index + 4].copy_from_slice(&pixel);
        }
    }
    Image::new_owned(rgba, size, size)
}

#[cfg(target_os = "windows")]
fn show_error(message: &str) {
    use std::{iter, os::windows::ffi::OsStrExt};
    use windows_sys::Win32::UI::WindowsAndMessaging::{MessageBoxW, MB_ICONERROR, MB_OK};

    let text = std::ffi::OsStr::new(message)
        .encode_wide()
        .chain(iter::once(0))
        .collect::<Vec<_>>();
    let title = std::ffi::OsStr::new("R2-D2")
        .encode_wide()
        .chain(iter::once(0))
        .collect::<Vec<_>>();
    unsafe {
        MessageBoxW(
            std::ptr::null_mut(),
            text.as_ptr(),
            title.as_ptr(),
            MB_OK | MB_ICONERROR,
        );
    }
}

#[cfg(target_os = "windows")]
fn show_info(message: &str) {
    use std::{iter, os::windows::ffi::OsStrExt};
    use windows_sys::Win32::UI::WindowsAndMessaging::{MessageBoxW, MB_ICONINFORMATION, MB_OK};

    let text = std::ffi::OsStr::new(message)
        .encode_wide()
        .chain(iter::once(0))
        .collect::<Vec<_>>();
    let title = std::ffi::OsStr::new("R2-D2")
        .encode_wide()
        .chain(iter::once(0))
        .collect::<Vec<_>>();
    unsafe {
        MessageBoxW(
            std::ptr::null_mut(),
            text.as_ptr(),
            title.as_ptr(),
            MB_OK | MB_ICONINFORMATION,
        );
    }
}

#[cfg(not(target_os = "windows"))]
fn show_info(message: &str) {
    eprintln!("{message}");
}

#[cfg(target_os = "windows")]
fn confirm_update(message: &str) -> bool {
    use std::{iter, os::windows::ffi::OsStrExt};
    use windows_sys::Win32::UI::WindowsAndMessaging::{
        MessageBoxW, IDYES, MB_ICONINFORMATION, MB_YESNO,
    };

    let text = std::ffi::OsStr::new(message)
        .encode_wide()
        .chain(iter::once(0))
        .collect::<Vec<_>>();
    let title = std::ffi::OsStr::new("R2-D2")
        .encode_wide()
        .chain(iter::once(0))
        .collect::<Vec<_>>();
    unsafe {
        MessageBoxW(
            std::ptr::null_mut(),
            text.as_ptr(),
            title.as_ptr(),
            MB_YESNO | MB_ICONINFORMATION,
        ) == IDYES
    }
}

#[cfg(not(target_os = "windows"))]
fn confirm_update(_message: &str) -> bool {
    false
}

#[cfg(not(target_os = "windows"))]
fn show_error(message: &str) {
    eprintln!("{message}");
}

#[cfg(test)]
mod tests {
    use super::is_r2_status_response;

    #[test]
    fn recognizes_the_r2_status_endpoint_response() {
        assert!(is_r2_status_response(
            "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\n\r\n{\"lmstudio\":false}"
        ));
    }

    #[test]
    fn rejects_other_services_and_failed_responses() {
        assert!(!is_r2_status_response(
            "HTTP/1.1 200 OK\r\n\r\n{\"status\":\"ok\"}"
        ));
        assert!(!is_r2_status_response(
            "HTTP/1.1 404 Not Found\r\n\r\n{\"lmstudio\":false}"
        ));
    }
}
