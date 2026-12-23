(() => {
  const root = document.documentElement;
  const $ = (id) => document.getElementById(id);
  const bands = [...document.querySelectorAll('.band')]; // the list of themes lives in the page
  const ids = bands.map((b) => b.dataset.theme);
  const shot = $('shot'), play = $('play'), bar = document.querySelector('.bar');
  const src = Object.fromEntries(ids.map((id) => [id, shot.dataset[id] || `img/${id}.webp`]));
  const still = matchMedia('(prefers-reduced-motion: reduce)');
  let playing = false;

  const picks = bands.map((band) => {
    const b = document.createElement('button');
    const css = getComputedStyle(band);
    b.type = 'button';
    b.className = 'pick';
    b.title = band.dataset.name;
    b.setAttribute('aria-label', band.dataset.name);
    b.style.setProperty('--sw-a', css.getPropertyValue(band.classList.contains('band--frame') ? '--frame' : '--surface'));
    b.style.setProperty('--sw-b', css.getPropertyValue(band.classList.contains('band--frame') ? '--frame-accent' : '--accent'));
    b.addEventListener('click', (e) => { stop(); wear(band.dataset.theme, e); });
    $('picks').append(b);
    return b;
  });

  function paint(id) {
    const i = ids.indexOf(id), { name, about } = bands[i].dataset;
    root.dataset.theme = id;
    shot.src = src[id];
    shot.alt = `Sonora showing an album in the ${name} theme`;
    $('bar-name').textContent = name;
    $('bar-about').textContent = about;
    bands.forEach((b, n) => {
      b.setAttribute('aria-pressed', n === i);
      b.querySelector('.band__try').textContent = n === i ? 'On now' : 'Try it';
      picks[n].setAttribute('aria-pressed', n === i);
    });
  }

  // Runs a change as a view transition where the browser has them. A quick second click cuts the first one short.
  function animate(change) {
    if (!document.startViewTransition || still.matches) { change(); return Promise.resolve(); }
    const t = document.startViewTransition(change);
    t.ready.catch(() => {});
    // The page takes no clicks while it is being wiped: end the wipe and hand the click to what is under it.
    const pass = async ({ target, clientX, clientY }) => {
      if (target !== root) return;
      t.skipTransition();
      await t.finished;
      document.elementFromPoint(clientX, clientY)?.closest('a, button')?.click();
    };
    document.addEventListener('click', pass);
    return t.finished.finally(() => document.removeEventListener('click', pass));
  }

  // Fonts change the height of everything above, so hold what the visitor is looking at in place.
  function keepPlace(anchor, change) {
    const before = anchor.getBoundingClientRect().top;
    change();
    if (scrollY > 0) scrollBy({ top: anchor.getBoundingClientRect().top - before, behavior: 'instant' });
  }

  async function wear(id, e) {
    const from = e && e.detail ? { x: e.clientX, y: e.clientY } : { x: innerWidth / 2, y: innerHeight };
    const anchor = e?.currentTarget?.closest('.band')
      || [...document.querySelectorAll('.main > *')].find((s) => s.getBoundingClientRect().bottom > innerHeight / 3);
    const img = new Image();
    img.src = src[id];
    await img.decode().catch(() => {});
    const change = () => keepPlace(anchor, () => paint(id));
    root.style.setProperty('--wx', from.x + 'px');
    root.style.setProperty('--wy', from.y + 'px');
    animate(change);
    try { localStorage.setItem('sonora-theme', id); } catch {}
    if (!playing) $('say').textContent = `Theme: ${bands[ids.indexOf(id)].dataset.name}`;
  }

  const step = (by, e) => wear(ids[(ids.indexOf(root.dataset.theme) + by + ids.length) % ids.length], e);
  function stop() { playing = false; bar.classList.remove('is-playing'); play.setAttribute('aria-label', 'Play through the themes'); }

  play.addEventListener('click', (e) => {
    if (playing) return stop();
    playing = true;
    bar.classList.add('is-playing');
    play.setAttribute('aria-label', 'Pause');
    step(1, e);
  });
  $('time').addEventListener('animationiteration', () => step(1)); // the progress line is the clock
  $('prev').addEventListener('click', (e) => { stop(); step(-1, e); });
  $('next').addEventListener('click', (e) => { stop(); step(1, e); });
  bands.forEach((b) => b.addEventListener('click', (e) => { stop(); wear(b.dataset.theme, e); }));

  const docks = [...document.querySelectorAll('.dock')];
  docks.forEach((d) => d.addEventListener('click', () => {
    const move = () => keepPlace(d, () => {
      root.dataset.dock = d.dataset.dockTo;
      docks.forEach((o) => o.setAttribute('aria-pressed', o === d));
    });
    root.classList.add('docking');
    animate(move).finally(() => root.classList.remove('docking'));
  }));

  $('still').addEventListener('click', (e) => {
    e.currentTarget.textContent = root.classList.toggle('is-still') ? 'Move the background' : 'Pause the background';
  });

  // Blocks below the fold arrive when they are scrolled to; what is already on screen is left alone.
  if (!still.matches) {
    const seen = new IntersectionObserver((entries) => entries.filter((en) => en.isIntersecting).forEach((en, i) => {
      seen.unobserve(en.target);
      en.target.style.setProperty('--i', Math.min(i, 10));
      en.target.classList.replace('wait', 'arrive');
    }), { rootMargin: '0px 0px -12% 0px' });
    document.querySelectorAll('.head > *, .bands li, #library .wide, .pair > div, .dock, .facts > div, .cover > *, .get > div, .note').forEach((el) => {
      if (el.getBoundingClientRect().top < innerHeight) return;
      el.classList.add('wait');
      seen.observe(el);
    });
  }

  paint(ids.includes(root.dataset.theme) ? root.dataset.theme : ids[0]);
})();
