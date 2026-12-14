// Fake `lms` CLI for tests: "server start" launches fake-lms-server.js in the background; other commands do nothing.
const { spawn } = require('child_process');
const path = require('path');
if (process.env.FAKE_LMS_FAIL === '1') { console.error('lms: failure'); process.exit(1); }
if (process.argv[2] === 'server' && process.argv[3] === 'start') {
  spawn(process.execPath, [path.join(__dirname, 'fake-lms-server.js')], { detached: true, stdio: 'ignore', env: process.env }).unref();
  setTimeout(() => process.exit(0), 300);
}
