// Language switch and contents list. The chosen language travels in the address (#tr / #en); nothing is stored.
(function () {
  var root = document.documentElement;
  var current = root.classList.contains('l-en') ? 'en' : 'tr';

  function show(lang) {
    current = lang;
    root.classList.toggle('l-tr', lang === 'tr');
    root.classList.toggle('l-en', lang === 'en');
    root.lang = lang;
    document.title = document.body.getAttribute('data-title-' + lang) || document.title;
    document.querySelectorAll('.lang button').forEach(function (b) {
      b.setAttribute('aria-pressed', String(b.value === lang));
    });
    document.querySelectorAll('a[data-keep]').forEach(function (a) {
      a.setAttribute('href', a.getAttribute('href').split('#')[0] + '#' + lang);
    });
    document.dispatchEvent(new CustomEvent('wordys:lang', { detail: lang }));
  }

  function fromHash() { var m = /^#(tr|en)(-|$)/.exec(location.hash); return m && m[1]; }

  document.querySelectorAll('.lang button').forEach(function (b) {
    b.addEventListener('click', function () {
      if (b.value === current) return;
      // On the policy and terms pages stay at the same section in the other language.
      var on = document.querySelector('.toc a.on[href^="#' + current + '-"]');
      var target = on && window.scrollY > 300 ? on.getAttribute('href').replace('#' + current, '#' + b.value) : '#' + b.value;
      show(b.value);
      history.replaceState(null, '', target);
      var el = target.length > 3 && document.getElementById(target.slice(1));
      if (el) el.scrollIntoView({ behavior: 'instant' });
      mark();
    });
  });
  window.addEventListener('hashchange', function () { var l = fromHash(); if (l && l !== current) show(l); });

  var tocs = document.querySelectorAll('.toc');
  if (window.matchMedia('(max-width:1000px)').matches) tocs.forEach(function (t) { t.open = false; });
  var wide = window.matchMedia('(min-width:1001px)');
  wide.addEventListener('change', function (e) { tocs.forEach(function (t) { t.open = e.matches; }); });

  function mark() {
    var parts = document.querySelectorAll('.doc[data-lang="' + current + '"] .part');
    if (!parts.length) return;
    var now = parts[0];
    parts.forEach(function (p) { if (p.getBoundingClientRect().top < window.innerHeight * 0.3) now = p; });
    if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 4) now = parts[parts.length - 1];
    document.querySelectorAll('.toc a').forEach(function (a) {
      var on = a.getAttribute('href') === '#' + now.id;
      if (on === a.classList.contains('on')) return;
      a.classList.toggle('on', on);
      if (on) a.setAttribute('aria-current', 'true'); else a.removeAttribute('aria-current');
    });
  }
  var queued = false;
  window.addEventListener('scroll', function () {
    if (queued) return; queued = true;
    requestAnimationFrame(function () { queued = false; mark(); });
  }, { passive: true });

  show(current);
  mark();
})();
