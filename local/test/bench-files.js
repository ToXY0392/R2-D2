// Everyday file sentences against the REAL model (R2 server must be running). Not part of "node --test".
// Usage: node local/test/bench-files.js   — works only inside Desktop\\R2 bench, which it recreates and removes.
const fs = require('fs'), path = require('path'), os = require('os');
const base = 'http://127.0.0.1:' + (process.env.R2_PORT || 8787);
const root = path.join(os.homedir(), 'Desktop', 'R2 bench');
const at = (...p) => path.join(root, ...p);
const reset = () => { fs.rmSync(root, { recursive: true, force: true }); fs.mkdirSync(at('Archive'), { recursive: true }); fs.writeFileSync(at('note.txt'), 'note'); };
const moved = () => fs.existsSync(at('Archive', 'note.txt')) && !fs.existsSync(at('note.txt'));
const copied = () => fs.existsSync(at('Archive', 'note.txt')) && fs.existsSync(at('note.txt'));
const CASES = [
  ['Dans le dossier R2 bench de mon Bureau, déplace note.txt dans Archive.', moved],
  ['Déplace note.txt dans le dossier Archive de R2 bench sur mon Bureau.', moved],
  ['Range note.txt, qui est dans R2 bench, dans son dossier Archive.', moved],
  ['Dans le dossier R2 bench de mon Bureau, copie note.txt dans Archive.', copied],
  ['Fais une copie de note.txt de R2 bench dans Archive.', copied],
  ['Renomme note.txt en memo.txt dans le dossier R2 bench de mon Bureau.', () => fs.existsSync(at('memo.txt'))],
  ['Crée un dossier Photos dans R2 bench sur mon Bureau.', () => fs.existsSync(at('Photos'))],
  ['Crée un fichier liste.txt avec le mot pain dans R2 bench sur mon Bureau.', () => fs.existsSync(at('liste.txt'))],
  ['Mets note.txt de R2 bench à la Corbeille.', async () => (await (await fetch(base + '/api/pending')).json()).some(p => p.path === at('note.txt'))],
  ['Copie le dossier Archive de R2 bench sous le nom Archive2.', () => fs.existsSync(at('Archive2'))]
];
(async () => {
  const sys = fs.readFileSync(path.join(__dirname, '..', '..', 'index.html'), 'utf8').match(/const SYS=`([\s\S]*?)`;/)[1];
  let ok = 0;
  for (const [ask, check] of CASES) {
    reset();
    const messages = [{ role: 'user', content: sys + '\n\n---\nConversation :' }, { role: 'assistant', content: 'HUMEUR: curieux\nCompris.' }, { role: 'user', content: ask }];
    const reply = await (await fetch(base + '/chat', { method: 'POST', body: JSON.stringify({ messages }) })).text();
    const good = await check(); if (good) ok++;
    console.log(good ? 'OK   ' : 'ÉCHEC', ask);
    if (!good) console.log('      → ' + reply.replace(/\s+/g, ' ').slice(0, 400));
    for (const p of await (await fetch(base + '/api/pending')).json()) if (p.path.startsWith(root)) await fetch(base + '/api/confirm?id=' + p.id + '&ok=0', { method: 'POST' });
  }
  fs.rmSync(root, { recursive: true, force: true });
  console.log(ok + '/' + CASES.length);
})();
