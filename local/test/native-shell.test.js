const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const root = path.join(__dirname, '..', '..');
const source = fs.readFileSync(path.join(root, 'native', 'src', 'main.rs'), 'utf8');
const serverSource = fs.readFileSync(path.join(root, 'local', 'server.js'), 'utf8');
const encyclopediaSource = fs.readFileSync(path.join(root, 'local', 'encyclo.js'), 'utf8');
const config = JSON.parse(fs.readFileSync(path.join(root, 'native', 'tauri.conf.json'), 'utf8'));
const releaseWorkflow = fs.readFileSync(path.join(root, '.github', 'workflows', 'release.yml'), 'utf8');

test('native window uses the local R2 bridge without launching Edge', () => {
  assert.deepEqual(config.app.windows, []);
  assert.equal(config.build.frontendDist, 'assets');
  assert.equal(config.bundle.resources['../local/server.js'], 'local/server.js');
  assert.equal(config.bundle.resources['../node_modules/'], 'node_modules/');
  assert.equal(Object.keys(config.bundle.resources).some((sourcePath) => sourcePath.includes('encyclo/')), false);
  assert.match(source, /WebviewUrl::External\(url\)/);
  assert.match(source, /http:\/\/localhost:8787/);
  assert.match(source, /Command::new\("node"\)[\s\S]*?\.arg\("local\/server\.js"\)/);
  assert.match(source, /fn port_is_open\(\)/);
  assert.doesNotMatch(source, /msedge|--app=/i);
});

test('packaged bridge uses per-user data and executable paths', () => {
  assert.match(source, /app_data_dir\(\)/);
  assert.match(source, /R2_ENCYCLO_DIR/);
  assert.match(encyclopediaSource, /process\.env\.R2_ENCYCLO_DIR/);
  assert.match(source, /R2_EXE_PATH/);
  assert.match(serverSource, /process\.env\.R2_EXE_PATH/);
});

test('tray controls, global shortcut, and Windows startup are implemented', () => {
  assert.match(source, /TrayIconBuilder::new\(\)/);
  assert.match(source, /GlobalShortcutBuilder::new\(\)\.build\(\)/);
  assert.match(source, /on_shortcut\("Ctrl\+Shift\+R"/);
  assert.match(source, /if let Err\(error\) = shortcut_registration/);
  assert.match(source, /R2-D2 started without Ctrl\+Shift\+R/);
  assert.match(source, /CheckMenuItem::with_id/);
  assert.match(source, /manager\.enable\(\)/);
  assert.match(source, /manager\.disable\(\)/);
});

test('MSI updates use GitHub releases and require updater signing keys', () => {
  assert.equal(config.bundle.active, true);
  assert.deepEqual(config.bundle.targets, ['msi']);
  assert.equal(config.bundle.createUpdaterArtifacts, true);
  assert.deepEqual(config.plugins.updater.endpoints, [
    'https://github.com/ToXY0392/R2-D2/releases/latest/download/latest.json',
  ]);
  assert.equal(config.plugins.updater.pubkey, '');
  assert.match(source, /updater\.check\(\)\.await/);
  assert.match(source, /download_and_install/);
  assert.match(releaseWorkflow, /GITHUB_REF_NAME/);
  assert.match(releaseWorkflow, /TAURI_SIGNING_PRIVATE_KEY/);
  assert.match(releaseWorkflow, /TAURI_SIGNING_PUBLIC_KEY/);
  assert.match(releaseWorkflow, /uploadUpdaterJson: true/);
});
