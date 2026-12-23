// The playable round on the home page, and the theme picker that recolours it.
(function () {
  var ROWS = 6, LEN = 5;
  // word: opening guess shown when the round starts
  var ROUNDS = {
    tr: [['DENİZ', 'NEHİR'], ['KALEM', 'KASAP'], ['BULUT', 'KUTUP'], ['ŞEKER', 'KEBAP'], ['KİTAP', 'TAKİP'], ['GÜNEŞ', 'DÜĞME']],
    en: [['PLANT', 'PIANO'], ['STORY', 'TOWER'], ['LIGHT', 'TIGER'], ['BREAD', 'BOARD'], ['OCEAN', 'CANOE'], ['MUSIC', 'MAGIC']]
  };
  var KEYS = {
    tr: ['QWERTYUIOPĞÜ', 'ASDFGHJKLŞİ', 'ZXCVBNMÖÇ'],
    en: ['QWERTYUIOP', 'ASDFGHJKL', 'ZXCVBNM']
  };
  var T = {
    tr: {
      left: function (n) { return n === 1 ? 'Son tahminin.' : 'Sıra sende. ' + n + ' tahminin kaldı.'; },
      short: '5 harfli bir kelime yaz.', win: function (n) { return n + '. tahminde buldun!'; },
      lose: function (w) { return 'Kelime ' + w + ' idi.'; }, again: 'Yeni kelime', enter: 'ENTER', del: 'Sil',
      ok: 'doğru yerde', near: 'yeri başka', off: 'kelimede yok', empty: 'boş', row: 'Tahmin '
    },
    en: {
      left: function (n) { return n === 1 ? 'Last guess.' : 'Your turn. ' + n + ' guesses left.'; },
      short: 'Type a 5-letter word.', win: function (n) { return 'You found it in ' + n + '!'; },
      lose: function (w) { return 'The word was ' + w + '.'; }, again: 'New word', enter: 'ENTER', del: 'Delete',
      ok: 'right spot', near: 'wrong spot', off: 'not in the word', empty: 'empty', row: 'Guess '
    }
  };
  var ICON = { ok: '<path d="M4 13l5 5L20 6"/>', near: '<path d="M4 8h15l-4-4M20 16H5l4 4"/>', off: '<path d="M6 6l12 12M18 6L6 18"/>' };
  function icon(s) { return '<svg viewBox="0 0 24 24" aria-hidden="true">' + ICON[s] + '</svg>'; }

  var board = document.querySelector('.board'), keys = document.querySelector('.keys');
  var statusText = document.querySelector('.status span'), again = document.querySelector('.status button');
  var lang = document.documentElement.lang === 'en' ? 'en' : 'tr';
  var word, row, typed, over, turn = Math.floor(Math.random() * 6);

  function score(guess) {
    var out = [], pool = {}, i;
    for (i = 0; i < LEN; i++) if (guess[i] === word[i]) out[i] = 'ok'; else pool[word[i]] = (pool[word[i]] || 0) + 1;
    for (i = 0; i < LEN; i++) if (!out[i]) { if (pool[guess[i]] > 0) { out[i] = 'near'; pool[guess[i]]--; } else out[i] = 'off'; }
    return out;
  }
  function rowEl(r) { return board.children[r]; }

  function draw() {
    for (var i = 0; i < LEN; i++) {
      var t = rowEl(row).children[i];
      t.textContent = typed[i] || '';
      t.classList.toggle('filled', !!typed[i]);
    }
  }
  function reveal(guess) {
    var marks = score(guess), r = rowEl(row), t = T[lang], spoken = [];
    for (var i = 0; i < LEN; i++) {
      var tile = r.children[i], s = marks[i];
      tile.className = 'tile flip ' + s;
      tile.innerHTML = guess[i] + '<i>' + icon(s) + '</i>';
      spoken.push(guess[i] + ' ' + t[s]);
      var key = keys.querySelector('[data-k="' + guess[i] + '"]');
      if (key && !key.classList.contains('ok') && !(key.classList.contains('near') && s === 'off')) {
        key.classList.remove('near', 'off'); key.classList.add(s);
      }
    }
    r.setAttribute('aria-label', t.row + (row + 1) + ': ' + spoken.join(', '));
  }
  function submit() {
    if (typed.length < LEN) {
      var r = rowEl(row); r.classList.remove('shake'); void r.offsetWidth; r.classList.add('shake');
      statusText.textContent = T[lang].short; return;
    }
    var guess = typed.join(''); reveal(guess); row++; typed = [];
    if (guess === word || row === ROWS) {
      over = true;
      if (guess === word) { var won = rowEl(row - 1); setTimeout(function () { won.classList.add('win'); }, 1000); }
      statusText.textContent = guess === word ? T[lang].win(row) : T[lang].lose(word);
      again.hidden = false;
    } else statusText.textContent = T[lang].left(ROWS - row);
  }
  function press(k) {
    if (over) return;
    if (k === 'enter') submit();
    else if (k === 'del') { typed.pop(); draw(); }
    else if (typed.length < LEN) { typed.push(k); draw(); }
  }

  function start() {
    var pick = ROUNDS[lang][turn++ % ROUNDS[lang].length], t = T[lang];
    word = pick[0]; row = 0; typed = []; over = false;
    board.innerHTML = '';
    for (var r = 0; r < ROWS; r++) {
      var el = document.createElement('div'); el.className = 'row'; el.setAttribute('role', 'img');
      el.setAttribute('aria-label', t.row + (r + 1) + ': ' + t.empty);
      for (var i = 0; i < LEN; i++) el.insertAdjacentHTML('beforeend', '<span class="tile" style="--i:' + i + '"></span>');
      board.appendChild(el);
    }
    keys.innerHTML = '';
    KEYS[lang].forEach(function (letters, n) {
      var line = document.createElement('div');
      function add(k, html, wide, label) {
        var b = document.createElement('button'); b.type = 'button'; b.className = 'key' + (wide ? ' wide' : '');
        b.dataset.k = k; b.innerHTML = html; if (label) b.setAttribute('aria-label', label);
        line.appendChild(b);
      }
      if (n === 2) add('enter', t.enter, true);
      letters.split('').forEach(function (c) { add(c, c); });
      if (n === 2) add('del', '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 5h11a1.5 1.5 0 0 1 1.500 1.500v11A1.500 1.500 0 0 1 20 19H9l-6.500-7zM12 9.500l5 5M17 9.500l-5 5"/></svg>', true, t.del);
      keys.appendChild(line);
    });
    again.hidden = true; again.textContent = t.again;
    reveal(pick[1]); row = 1;
    statusText.textContent = t.left(ROWS - 1);
  }

  keys.addEventListener('click', function (e) { var b = e.target.closest('.key'); if (b) press(b.dataset.k); });
  again.addEventListener('click', start);
  document.addEventListener('keydown', function (e) {
    if (e.ctrlKey || e.metaKey || e.altKey || e.defaultPrevented) return;
    var box = board.getBoundingClientRect();
    if (box.bottom < 0 || box.top > window.innerHeight) return;
    var onControl = e.target.closest && e.target.closest('a,button,input,summary');
    if (e.key === 'Enter') { if (!onControl) press('enter'); return; }
    if (e.key === 'Backspace') { press('del'); return; }
    if (e.key.length !== 1) return;
    var c = e.key.toLocaleUpperCase(lang);
    if (KEYS[lang].join('').indexOf(c) >= 0) press(c);
  });
  document.addEventListener('wordys:lang', function (e) { if (e.detail !== lang) { lang = e.detail; start(); name(); } });

  // Themes: colours come straight from the game's theme files.
  var stage = document.querySelector('.stage'), box = document.querySelector('.swatches');
  function lum(h) {
    var v = [1, 3, 5].map(function (i) { var c = parseInt(h.substr(i, 2), 16) / 255; return c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); });
    return 0.2126 * v[0] + 0.7152 * v[1] + 0.0722 * v[2];
  }
  function ratio(a, b) { var x = lum(a), y = lum(b); return (Math.max(x, y) + 0.05) / (Math.min(x, y) + 0.05); }
  function inkOn(h) { return ratio('#FFFFFF', h) >= ratio('#0A1F15', h) ? '#FFFFFF' : '#0A1F15'; }
  function mix(a, b, p) {
    return '#' + [1, 3, 5].map(function (i) {
      return Math.round(parseInt(a.substr(i, 2), 16) * p + parseInt(b.substr(i, 2), 16) * (1 - p)).toString(16).padStart(2, '0');
    }).join('');
  }
  function vars(t) {
    var c = t.c, deep = t.id === 'klasik'; // Classic uses deep tile faces in the game
    var ok = deep ? mix(c.ok, '#09090C', 0.56) : c.ok, near = deep ? mix(c.near, '#09090C', 0.54) : c.near;
    return {
      '--stage-bg': t.bg, '--bg': c.bg, '--text': c.text, '--text2': c.text2, '--accent': c.accent, '--accent-text': inkOn(c.accent),
      '--ok': ok, '--ok-ink': inkOn(ok), '--near': near, '--near-ink': inkOn(near), '--off': c.off, '--off-ink': inkOn(c.off),
      '--empty': c.empty, '--empty-line': c.line, '--filled-line': c.line2, '--tile-text': inkOn(c.empty),
      '--key': c.key, '--key-ink': inkOn(c.key), '--key-line': mix(c.key, inkOn(c.key), 0.8), '--radius': t.r * 100 + '%'
    };
  }
  var dark = window.matchMedia('(prefers-color-scheme:dark)'), chosen = null;
  function active() { return chosen || (dark.matches ? 'klasik' : 'klasik_aydinlik'); }
  function find(id) { return WORDYS_THEMES.filter(function (t) { return t.id === id; })[0]; }
  function name() { document.querySelector('.theme-name').textContent = find(active())[lang]; WORDYS_THEMES.forEach(function (t) { box.querySelector('[value=' + t.id + ']').setAttribute('aria-label', t[lang]); }); }
  function apply() {
    var v = vars(find(active())); for (var k in v) stage.style.setProperty(k, v[k]);
    box.querySelector('[value=' + active() + ']').checked = true; name();
  }
  WORDYS_THEMES.forEach(function (t) {
    box.insertAdjacentHTML('beforeend', '<label><input type="radio" name="theme" value="' + t.id + '"><span style="background:' + t.bg + '"><i style="background:' + t.c.ok + '"></i><i style="background:' + t.c.near + '"></i><i style="background:' + t.c.off + '"></i></span></label>');
  });
  box.addEventListener('change', function (e) { chosen = e.target.value; apply(); });
  dark.addEventListener('change', apply);
  apply();
  start();
})();
