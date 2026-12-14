const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const html = fs.readFileSync(path.join(__dirname, '..', '..', 'index.html'), 'utf8');

function getThemeBlock(name) {
  const selector = name === 'default'
    ? /:root\{([^}]*)\}/
    : new RegExp(':root\\[data-theme="' + name + '"\\]\\{([^}]*)\\}');
  const match = html.match(selector);
  assert.ok(match, 'CSS variables exist for ' + name);
  return Object.fromEntries([...match[1].matchAll(/--(theme-[\w-]+):(#(?:[0-9a-f]{3}){1,2})/gi)]
    .map(([, key, value]) => [key, value]));
}

function contrast(foreground, background) {
  const luminance = (hex) => {
    const color = hex.slice(1);
    const normalized = color.length === 3 ? [...color].map((part) => part + part).join('') : color;
    const rgb = normalized.match(/.{2}/g).map((part) => parseInt(part, 16) / 255);
    const linear = rgb.map((value) => value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4);
    return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2];
  };
  const values = [luminance(foreground), luminance(background)].sort((a, b) => b - a);
  return (values[0] + 0.05) / (values[1] + 0.05);
}

test('theme changes are stored and restored on startup', () => {
  assert.match(html, /id="uiTheme"><option value="default">Classique<\/option><option value="contrast">Contraste élevé<\/option><option value="night">Nuit douce<\/option><\/select>/);
  assert.match(html, /initTheme\(document\.documentElement,\$\('uiTheme'\),\(\)=>ls\.get\('r2_ui_theme'\),value=>ls\.set\('r2_ui_theme',value\)\)/);
  assert.match(html, /body\{background:var\(--theme-bg\);color:var\(--theme-text\)/);
  assert.match(html, /#tabs button:not\(\[aria-selected=true\]\),#st,#kbIn::placeholder,#panel input::placeholder\{color:var\(--theme-muted\)!important\}/);
  const match = html.match(/function initTheme\(root,control,getStored,store\)\{[\s\S]*?\n\}/);
  assert.ok(match, 'theme initialization helper exists');
  const initTheme = vm.runInNewContext('(' + match[0] + ')');
  const values = new Map([['r2_ui_theme', 'night']]);
  const root = { dataset: {} };
  const listeners = {};
  const control = {
    value: '',
    addEventListener(type, listener) { listeners[type] = listener; }
  };
  const getStored = () => values.get('r2_ui_theme') || null;
  const store = (value) => values.set('r2_ui_theme', value);

  initTheme(root, control, getStored, store);
  assert.equal(root.dataset.theme, 'night');
  assert.equal(control.value, 'night');

  control.value = 'contrast';
  listeners.change();
  assert.equal(values.get('r2_ui_theme'), 'contrast');
  assert.equal(root.dataset.theme, 'contrast');
});

test('each theme meets WCAG AA for text and R2 accents on its surfaces', () => {
  for (const name of ['default', 'contrast', 'night']) {
    const theme = getThemeBlock(name);
    for (const foreground of [theme['theme-text'], theme['theme-muted'], '#6fd8ff', '#ffe066']) {
      for (const background of [theme['theme-bg'], theme['theme-surface'], theme['theme-panel']]) {
        assert.ok(
          contrast(foreground, background) >= 4.5,
          name + ': ' + foreground + ' on ' + background + ' must meet 4.5:1'
        );
      }
    }
  }
});
