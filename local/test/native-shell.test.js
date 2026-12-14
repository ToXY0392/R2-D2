const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const root = path.join(__dirname, '..', '..');
const source = fs.readFileSync(path.join(root, 'native', 'src', 'main.rs'), 'utf8');
const config = JSON.parse(fs.readFileSync(path.join(root, 'native', 'tauri.conf.json'), 'utf8'));

test('native window uses the local R2 bridge without launching Edge', () => {
  assert.deepEqual(config.app.windows, []);
  assert.match(source, /WebviewUrl::External\(url\)/);
  assert.match(source, /http:\/\/localhost:8787/);
  assert.match(source, /Command::new\("node"\)[\s\S]*?\.arg\("local\/server\.js"\)/);
  assert.match(source, /fn port_is_open\(\)/);
  assert.doesNotMatch(source, /msedge|--app=/i);
});

test('tray controls, global shortcut, and Windows startup are implemented', () => {
  assert.match(source, /TrayIconBuilder::new\(\)/);
  assert.match(source, /with_shortcut\("Ctrl\+Shift\+R"\)/);
  assert.match(source, /CheckMenuItem::with_id/);
  assert.match(source, /manager\.enable\(\)/);
  assert.match(source, /manager\.disable\(\)/);
});
