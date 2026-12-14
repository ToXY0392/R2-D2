const { execFileSync } = require('child_process');

const TOAST_SCRIPT = [
  "$ErrorActionPreference = 'Stop'",
  '[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] > $null',
  '[Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime] > $null',
  '$xml = New-Object Windows.Data.Xml.Dom.XmlDocument',
  '$message = [System.Security.SecurityElement]::Escape($env:R2_TOAST_MESSAGE)',
  '$xml.LoadXml(\'<toast><visual><binding template="ToastGeneric"><text>R2-D2</text><text>\' + $message + \'</text></binding></visual></toast>\')',
  '$toast = [Windows.UI.Notifications.ToastNotification]::new($xml)',
  '[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier(\'Microsoft.Windows.Explorer\').Show($toast)'
].join('; ');

function notify(message, runner = execFileSync) {
  const text = String(message || '').trim();
  if (!text) throw new Error('Le message de notification est vide.');
  runner('powershell', ['-NoProfile', '-NonInteractive', '-Command', TOAST_SCRIPT], {
    windowsHide: true,
    env: { ...process.env, R2_TOAST_MESSAGE: text.slice(0, 240) }
  });
  return 'Notification envoyée.';
}

module.exports = { notify };
