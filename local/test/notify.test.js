const test = require('node:test');
const assert = require('node:assert');
const { notify } = require('../notify');

test('notify invokes PowerShell with a safe toast payload through the injected runner', () => {
  let invocation;
  const result = notify("R2 dit : l'USB est branchée.", (command, args, options) => {
    invocation = { command, args, options };
  });

  assert.strictEqual(result, 'Notification envoyée.');
  assert.strictEqual(invocation.command, 'powershell');
  assert.ok(invocation.args.includes('-NonInteractive'));
  assert.match(invocation.args[invocation.args.indexOf('-Command') + 1], /ToastNotificationManager/);
  assert.strictEqual(invocation.options.windowsHide, true);
  assert.strictEqual(invocation.options.env.R2_TOAST_MESSAGE, "R2 dit : l'USB est branchée.");
});

test('notify refuses an empty message before invoking PowerShell', () => {
  assert.throws(() => notify('  ', () => assert.fail('runner must not be called')), /vide/);
});
