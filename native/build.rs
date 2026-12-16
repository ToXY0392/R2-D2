use std::process::Command;

fn main() {
    #[cfg(target_os = "windows")]
    {
        println!("cargo:rerun-if-changed=../local/exe/icon.ps1");
        let status = Command::new("powershell")
            .args([
                "-NoProfile",
                "-ExecutionPolicy",
                "Bypass",
                "-File",
                "../local/exe/icon.ps1",
            ])
            .status()
            .expect("Could not run the existing R2 icon generator.");
        assert!(status.success(), "The R2 icon generator failed.");
    }

    tauri_build::build()
}
