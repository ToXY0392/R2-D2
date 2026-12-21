// Demo scenario of the mockup. Everything is simulated: no file, no account.
// maquette-r2.html#demo plays the scenario; #scene-N jumps to step N (for screenshots).
addEventListener('hashchange', () => location.reload());
(() => {
  const [kind, num] = location.hash.slice(1).split('-');
  if (kind !== 'demo' && kind !== 'scene') return;
  const still = kind === 'scene', last = +num || 99;
  if (still) document.head.insertAdjacentHTML('beforeend', '<style>*,*:before,*:after{transition:none!important;animation:none!important}.sig i{transform:scaleY(.8)!important}</style>');
  const wait = ms => still ? Promise.resolve() : new Promise(r => setTimeout(r, ms));
  const log = $('log'), field = $('text');

  // the cursor: moves to the target, clicks, then the action happens
  const cursor = document.createElement('div');
  cursor.id = 'cursor';
  cursor.innerHTML = '<svg viewBox="0 0 24 24"><path d="M5 2l14 11h-8l-4 8z"/></svg>';
  if (!still) document.body.appendChild(cursor);
  async function click(el) {
    if (!still) {
      const r = el.getBoundingClientRect();
      cursor.style.transform = 'translate(' + (r.left + r.width / 2) + 'px,' + (r.top + r.height / 2) + 'px)';
      await wait(850);
      cursor.classList.remove('hit'); void cursor.offsetWidth; cursor.classList.add('hit');
      await wait(250);
    }
    el.click();
  }

  async function ask(text) {
    await click(field);
    if (!still) for (const c of text) { field.value += c; await wait(38); }
    await wait(300);
    field.value = '';
    bubble('me', text);
    setMode(2);
    await wait(900);
  }
  async function answer(text, card) {
    setMode(3);
    const el = bubble('r2', still ? text : '');
    if (!still) for (const word of text.split(' ')) { el.firstChild.textContent += word + ' '; await wait(85); }
    if (card) el.insertAdjacentHTML('beforeend', card);
    setMode(0);
    await wait(700);
    return el;
  }
  const rows = list => '<div class="list">' + list.map(r => '<div class="gr"><span>' + r[0] + '</span><em>' + r[1] + '</em></div>').join('') + '</div>';
  const task = (from, name, what) => copy(from, still, name, what);

  const steps = [
    // 1: home screen
    async () => { bubble('r2', 'Bonjour. Je suis là.'); await wait(1200); },
    // 2: listening on the comlink
    async () => { await click($('mic')); await wait(1600); },
    // 3: music through Spotify
    async () => {
      if (mode === 1) await click($('mic'));
      await ask('R2, mets de la musique pendant que je range.');
      await click(menu); await wait(500);
      await click(item.music.b);
      await click($('play'));
      await answer('Je lance « Cantina Band » sur Spotify.');
    },
    // 4: two copies to the USB stick
    async () => {
      await ask('Copie les photos du mariage et les rushs vidéo sur la clé.');
      task(18, 'Photos du mariage', 'Copie vers la clé USB · 1 248 fichiers');
      task(6, 'Rushs vidéo', 'Copie vers la clé USB · 37 Go');
      await answer('C’est parti : deux copies en cours. Je vous préviens quand elles sont finies.');
    },
    // 5: sorting a folder
    async () => {
      await ask('Trie le dossier Téléchargements par type.');
      task(61, 'Tri de Téléchargements', '196 fichiers, 4 dossiers');
      await answer('Voici le classement, rien n’est supprimé :', rows([['Images', '128'], ['Documents PDF', '42'], ['Archives', '17'], ['Installateurs', '9']]));
    },
    // 6: question before the Recycle Bin
    async () => {
      await ask('Jette les vieux installateurs.');
      await answer('Encore du ménage… Neuf installateurs, 2,4 Go. Je les mets à la Corbeille ?',
        '<div class="card"><div class="ctr"><button class="wb yes">METTRE À LA CORBEILLE</button><button class="wb">ANNULER</button></div></div>');
    },
    // 7: answer, then the task details
    async () => {
      const yes = log.querySelector('.yes');
      await click(yes);
      yes.closest('.card').remove();
      await answer('Fait. Ils sont dans la Corbeille, vous pouvez les récupérer.');
      await click(ind); await wait(2500);
    },
    // 8: drawer and games
    async () => {
      fold();
      await click(menu); await wait(600);
      await click(ls.querySelector('[aria-expanded]')); await wait(1500);
    },
    // 9: settings
    async () => {
      await click($('gset')); await wait(900);
      await click(setWin.querySelectorAll('[role=tab]')[3]); await wait(1500);
    },
    // 10: everything together
    async () => {
      await click(setWin.querySelector('.wx'));
      jobs[0].p = 92; jobs[1].p = 34; jobs[2].p = 100; paint();
      await ask('Où en sont les copies ?');
      await answer('Les photos sont presque passées, les vidéos en sont au tiers, le tri est terminé.');
      await click(ind);
    },
    // 11: next track
    async () => {
      fold();
      await ask('Morceau suivant.');
      await click($('mini').querySelector('[aria-label=Suivant]'));
      $('mini').querySelector('.mt').innerHTML = 'Binary Sunset<small>John Williams · Spotify</small>';
      await answer('Voilà « Binary Sunset ».');
    },
    // 12: find a document and sum it up
    async () => {
      await ask('Retrouve la facture d’électricité de novembre et résume-la.');
      await answer('Trouvée dans Téléchargements. En bref :', rows([['Période', 'novembre'], ['Montant', '84,20 €'], ['À payer avant', '28 décembre']]));
    },
    // 13: new folder, then move
    async () => {
      await ask('Range-la dans un dossier Factures 2026.');
      await answer('Dossier créé, facture rangée dedans. Rien n’a été écrasé.');
    },
    // 14: a copy shown in the conversation
    async () => {
      await ask('Copie aussi ce dossier sur la clé.');
      task(72, 'Factures 2026', 'Copie vers la clé USB · 38 fichiers');
      await answer('Copie en cours :', '<div class="card"><div class="gr"><span>Factures 2026 → Clé USB</span><em>72 %</em></div><span class="tbar"><b style="width:72%"></b></span></div>');
    },
    // 15: renaming many files, shown before doing it
    async () => {
      await ask('Renomme les photos du mariage avec leur date.');
      await answer('Voici les premiers noms. Je renomme les 1 248 photos :', rows([['IMG_4021.jpg', '2026-09-12_001.jpg'], ['IMG_4022.jpg', '2026-09-12_002.jpg'], ['IMG_4023.jpg', '2026-09-12_003.jpg']]));
    },
    // 16: undo
    async () => {
      await ask('Finalement non, annule.');
      await answer('Annulé. Les photos ont retrouvé leur nom.');
    },
    // 17: ZIP backup
    async () => {
      await ask('Sauvegarde mes documents en ZIP sur la clé.');
      task(27, 'Sauvegarde Documents', 'Compression en ZIP · 3 412 fichiers');
      await answer('Sauvegarde lancée. Une archive datée, rien n’est remplacé.');
      await click(ind); await wait(2200);
    },
    // 18: report of the day
    async () => {
      fold();
      await ask('Qu’est-ce qu’on a fait aujourd’hui ?');
      await answer('Votre journée en quatre lignes :', rows([['Fichiers copiés', '1 624'], ['Dossiers créés', '5'], ['Envoyés à la Corbeille', '9'], ['Actions annulées', '1']]));
    },
    // 19: mail window
    async () => {
      await click(menu); await wait(500);
      await click(item.mail.b); await wait(1800);
    },
    // 20: files window, over the conversation
    async () => {
      await click(item.mail.w.querySelector('.wx'));
      await click(menu); await wait(500);
      await click(item.files.b); await wait(1800);
    },
  ];

  (async () => {
    await wait(600);
    for (let i = 0; i < Math.min(last, steps.length); i++) await steps[i]();
  })();
})();
