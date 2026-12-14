const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const html = fs.readFileSync(path.join(__dirname, '..', '..', 'index.html'), 'utf8');
const match = html.match(/const UI_EN=(\{[\s\S]*?\n\});/);
assert.ok(match, 'English UI dictionary exists');
const english = vm.runInNewContext('(' + match[1] + ')');

test('English UI dictionary covers the visible controls and settings', () => {
  const labels = [
    'Centre de contrôle', 'Fichiers', 'Puce', 'Système',
    'Langue de l’interface', 'Thème de l’interface', 'Classique',
    'Contraste élevé', 'Nuit douce', 'Comment R2 t’appelle', 'Succès',
    'Accès rapide', 'Ce PC', 'Autorisations',
    'Lancer R2 au démarrage de Windows',
    'Lire les fichiers (tous les lecteurs)',
    'Créer, écrire, déplacer (zone d’écriture)',
    'Mettre à la Corbeille (validation à chaque fois)',
    'Ouvrir dans l’Explorateur', 'Demander à R2',
    'R2 veut mettre à la Corbeille', 'Réveiller R2'
  ];
  for (const label of labels) {
    assert.ok(english[label], 'missing English translation for: ' + label);
  }
});

test('English UI preference persists while subtitles remain French', () => {
  assert.match(html, /id="uiLang"><option value="fr">Français<\/option><option value="en">English<\/option>/);
  assert.match(html, /r2_ui_lang/);
  assert.match(html, /closest\('#log'\)/);
  assert.match(html, /id="log" lang="fr"/);
  assert.match(html, /document\.documentElement\.lang=uiLang/);
});
