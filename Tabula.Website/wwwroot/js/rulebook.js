/* Tabula — the rulebook reader. pdf.js draws the PDF's pages one under the other, only those near the screen (pages far
   away give their canvas back, so a 60-page rulebook doesn't eat a phone's memory). A pill at the bottom shows the page and
   zooms; the search at the top finds a word in the whole book, lists the pages and marks it on them. ?page=N opens at a page
   (the rules chat links its sources here). */
import * as pdfjs from '/lib/pdfjs/pdf.min.mjs';

const root = document.querySelector('[data-reader]');
if (root) start(root);

async function start(root) {
    pdfjs.GlobalWorkerOptions.workerSrc = '/lib/pdfjs/pdf.worker.min.mjs';

    const $ = s => root.querySelector(s);
    const doc = $('[data-doc]');
    const wait = $('[data-wait]');
    const ctl = $('[data-ctl]');
    const at = $('[data-at]');
    const total = $('[data-total]');
    const label = $('[data-pages-label]');
    const zoomLabel = $('[data-zoom="0"]');
    const find = $('[data-find]');
    const results = $('[data-results]');
    const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;

    const ZOOMS = [0.5, 0.67, 0.8, 1, 1.25, 1.5, 2, 2.5, 3];
    let zoom = 3; // index in ZOOMS: 1 = the page as wide as the screen
    let pdf;
    let sizes = []; // each page's size at scale 1
    let pages = []; // { el, canvas, task, marks }
    let fit = 1;
    let current = Math.max(1, Number(root.dataset.page) || 1);
    let query = '';
    const texts = new Map(); // page number -> { items, flat, map }

    try {
        pdf = await pdfjs.getDocument({
            url: root.dataset.src,
            disableRange: true,
            wasmUrl: '/lib/pdfjs/wasm/',
            standardFontDataUrl: '/lib/pdfjs/standard_fonts/',
        }).promise;
    } catch {
        wait.innerHTML = `<p class="soft">Não deu para abrir este PDF aqui.</p><a class="btn ghost" href="${root.dataset.src}" target="_blank" rel="noopener">Abrir o PDF original</a>`;
        label.textContent = 'não abriu';
        return;
    }

    const all = await Promise.all(Array.from({ length: pdf.numPages }, (_, i) => pdf.getPage(i + 1)));
    sizes = all.map(p => { const v = p.getViewport({ scale: 1 }); return { w: v.width, h: v.height }; });
    current = Math.min(current, pdf.numPages);
    total.textContent = pdf.numPages;
    at.max = pdf.numPages;
    label.textContent = pdf.numPages === 1 ? '1 página' : `${pdf.numPages} páginas`;
    wait.remove();
    ctl.hidden = false;

    pages = sizes.map((_, i) => {
        const el = document.createElement('div');
        el.className = 'reader-page';
        el.dataset.n = i + 1;
        el.innerHTML = `<span class="reader-n">${i + 1}</span>`;
        doc.append(el);
        return { el, canvas: null, task: null, marks: null, page: all[i] };
    });

    /* ---------- Layout and drawing ---------- */
    const scale = () => fit * ZOOMS[zoom];

    function layout() {
        const width = Math.min(doc.clientWidth, 980);
        fit = width / Math.max(...sizes.map(s => s.w));
        const s = scale();
        pages.forEach((p, i) => {
            p.el.style.width = `${Math.floor(sizes[i].w * s)}px`;
            p.el.style.height = `${Math.floor(sizes[i].h * s)}px`;
            drop(p);
        });
        doc.classList.toggle('wide', ZOOMS[zoom] > 1);
        zoomLabel.textContent = `${Math.round(ZOOMS[zoom] * 100)}%`;
        near.forEach(n => draw(pages[n - 1]));
    }

    function drop(p) {
        p.task?.cancel();
        p.task = null;
        p.canvas?.remove();
        p.canvas = null;
        p.marks?.remove();
        p.marks = null;
    }

    async function draw(p) {
        if (p.canvas) return;
        const s = scale();
        const viewport = p.page.getViewport({ scale: s });
        // Sharp on retina screens, but under the ~16 million pixels a phone's canvas can hold.
        let ratio = window.devicePixelRatio || 1;
        while (viewport.width * viewport.height * ratio * ratio > 14e6 && ratio > 1) ratio -= 0.25;
        const canvas = document.createElement('canvas');
        canvas.width = Math.floor(viewport.width * ratio);
        canvas.height = Math.floor(viewport.height * ratio);
        p.canvas = canvas;
        p.el.prepend(canvas);
        const canvasContext = canvas.getContext('2d');
        const task = p.page.render({
            canvas,
            canvasContext,
            viewport: p.page.getViewport({ scale: s * ratio }),
        });
        p.task = task;
        try {
            await task.promise;
            if (p.canvas !== canvas) return;
            p.el.classList.add('drawn');
            if (query) mark(p, viewport);
        } catch {
            /* cancelled: the page went away or the zoom changed */
        } finally {
            if (p.task === task) p.task = null;
        }
    }

    // Draw the pages near the screen, give back the ones far away.
    const near = new Set();
    const watcher = new IntersectionObserver(entries => {
        for (const entry of entries) {
            const p = pages[Number(entry.target.dataset.n) - 1];
            if (entry.isIntersecting) {
                near.add(Number(entry.target.dataset.n));
                draw(p);
            } else {
                near.delete(Number(entry.target.dataset.n));
                drop(p);
                p.el.classList.remove('drawn');
            }
        }
    }, { rootMargin: '1500px 0px' });

    layout();
    pages.forEach(p => watcher.observe(p.el));

    /* ---------- Where we are ---------- */
    function track() {
        const middle = innerHeight * 0.4;
        let best = 1;
        for (const p of pages) {
            const r = p.el.getBoundingClientRect();
            if (r.top <= middle) best = Number(p.el.dataset.n); else break;
        }
        if (best !== current) {
            current = best;
            if (document.activeElement !== at) at.value = current;
            const url = new URL(location.href);
            url.searchParams.set('page', current);
            history.replaceState(history.state, '', url);
        }
    }
    let ticking = false;
    addEventListener('scroll', () => {
        if (ticking) return;
        ticking = true;
        requestAnimationFrame(() => { ticking = false; track(); });
    }, { passive: true });

    function go(n, flash) {
        n = Math.min(Math.max(1, Math.round(n) || 1), pages.length);
        const el = pages[n - 1].el;
        // Just under the top bar (scrollTo rather than scrollIntoView, which would also nudge the page's other boxes).
        const top = el.getBoundingClientRect().top + scrollY - (document.querySelector('.topbar')?.offsetHeight ?? 0) - 14;
        scrollTo({ top, behavior: reduced || Math.abs(n - current) > 6 ? 'auto' : 'smooth' });
        current = n;
        at.value = n;
        if (flash) {
            el.classList.remove('flash');
            void el.offsetWidth;
            el.classList.add('flash');
        }
    }

    $('[data-prev]').addEventListener('click', () => go(current - 1));
    $('[data-next]').addEventListener('click', () => go(current + 1));
    at.addEventListener('change', () => go(Number(at.value), true));
    at.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); at.blur(); go(Number(at.value), true); } });

    /* ---------- Zoom (keeps the same spot of the same page on screen) ---------- */
    function setZoom(next) {
        next = Math.min(Math.max(0, next), ZOOMS.length - 1);
        if (next === zoom) return;
        const el = pages[current - 1].el;
        const r = el.getBoundingClientRect();
        const along = Math.min(Math.max((innerHeight * 0.4 - r.top) / r.height, 0), 1);
        zoom = next;
        layout();
        const r2 = el.getBoundingClientRect();
        scrollTo({ top: scrollY + r2.top + r2.height * along - innerHeight * 0.4, behavior: 'auto' });
    }
    root.querySelectorAll('[data-zoom]').forEach(b => b.addEventListener('click', () => {
        const step = Number(b.dataset.zoom);
        setZoom(step === 0 ? 3 : zoom + step);
    }));

    let width = doc.clientWidth;
    let resizing;
    addEventListener('resize', () => {
        clearTimeout(resizing);
        resizing = setTimeout(() => {
            if (doc.clientWidth === width) return;
            width = doc.clientWidth;
            const n = current;
            layout();
            go(n);
        }, 150);
    });

    addEventListener('keydown', e => {
        if (e.target.closest('input, textarea, select') || e.metaKey || e.ctrlKey || e.altKey) return;
        if (e.key === 'ArrowRight' || e.key === 'PageDown') { e.preventDefault(); go(current + 1); }
        else if (e.key === 'ArrowLeft' || e.key === 'PageUp') { e.preventDefault(); go(current - 1); }
        else if (e.key === '+' || e.key === '=') setZoom(zoom + 1);
        else if (e.key === '-') setZoom(zoom - 1);
        else if (e.key === '/') { e.preventDefault(); find.q.focus(); }
    });

    /* ---------- Search ---------- */
    // Accents and case don't matter ("acao" finds "Ação"). `map` takes each letter of the flat text back to the original.
    const fold = c => c.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
    function flatten(str) {
        let flat = '';
        const map = [];
        for (let i = 0; i < str.length; i++) {
            const f = fold(str[i]);
            flat += f;
            for (let k = 0; k < f.length; k++) map.push(i);
        }
        return { flat, map };
    }

    async function text(n) {
        if (!texts.has(n)) {
            const content = await pages[n - 1].page.getTextContent();
            const items = content.items.filter(it => typeof it.str === 'string');
            const raw = items.map(it => it.str).join(' ').replace(/\s+/g, ' ');
            texts.set(n, { items, styles: content.styles, raw, ...flatten(raw) });
        }
        return texts.get(n);
    }

    const esc = s => s.replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);

    find.addEventListener('submit', async e => {
        e.preventDefault();
        const q = find.q.value.trim();
        if (q.length < 2) { clearSearch(); return; }
        query = fold(q);
        results.hidden = false;
        results.innerHTML = '<p class="muted small">A procurar…</p>';
        const found = [];
        let count = 0;
        for (let n = 1; n <= pages.length; n++) {
            const t = await text(n);
            let from = 0;
            let hits = 0;
            let first = -1;
            while ((from = t.flat.indexOf(query, from)) !== -1) {
                if (first < 0) first = from;
                hits++;
                from += query.length;
            }
            if (hits) {
                count += hits;
                const a = t.map[first];
                const b = t.map[Math.min(first + query.length - 1, t.map.length - 1)] + 1;
                const before = t.raw.slice(Math.max(0, a - 48), a);
                const after = t.raw.slice(b, b + 64);
                found.push({ n, hits, snip: `${a > 48 ? '…' : ''}${esc(before)}<mark>${esc(t.raw.slice(a, b))}</mark>${esc(after)}…` });
            }
        }
        if (!found.length) {
            results.innerHTML = `<p class="muted small">Nada com «${esc(q)}» neste livro.</p>`;
        } else {
            results.innerHTML = `<div class="reader-found"><span class="muted small">${count === 1 ? '1 resultado' : `${count} resultados`} em ${found.length === 1 ? '1 página' : `${found.length} páginas`}</span><button class="link" type="button" data-clear>Limpar</button></div>`
                + found.slice(0, 40).map(f => `<button type="button" class="reader-hit" data-go="${f.n}"><b>p. ${f.n}</b><span>${f.snip}</span>${f.hits > 1 ? `<small>×${f.hits}</small>` : ''}</button>`).join('');
        }
        pages.forEach(p => { if (p.canvas && !p.task) mark(p, p.page.getViewport({ scale: scale() })); });
        if (found.length === 1) go(found[0].n, true);
    });

    results.addEventListener('click', e => {
        const hit = e.target.closest('[data-go]');
        if (hit) {
            if (matchMedia('(max-width: 860px)').matches) results.hidden = true;
            go(Number(hit.dataset.go), true);
        } else if (e.target.closest('[data-clear]')) {
            find.q.value = '';
            clearSearch();
        }
    });
    find.q.addEventListener('focus', () => { if (query && results.innerHTML) results.hidden = false; });
    find.q.addEventListener('search', () => { if (!find.q.value) clearSearch(); });

    function clearSearch() {
        query = '';
        results.hidden = true;
        results.innerHTML = '';
        pages.forEach(p => { p.marks?.remove(); p.marks = null; });
    }

    const ruler = document.createElement('canvas').getContext('2d');

    // Marks the word on a drawn page, over the text pieces that hold it.
    async function mark(p, viewport) {
        p.marks?.remove();
        p.marks = null;
        if (!query) return;
        const t = await text(Number(p.el.dataset.n));
        if (!p.canvas || !query) return;
        p.marks?.remove();
        const layer = document.createElement('div');
        layer.className = 'reader-marks';
        for (const it of t.items) {
            const { flat, map } = flatten(it.str);
            let from = flat.indexOf(query);
            if (from < 0 || !it.str.length) continue;
            const tx = pdfjs.Util.transform(viewport.transform, it.transform);
            const height = Math.hypot(tx[2], tx[3]);
            const width = it.width * viewport.scale;
            // Where the word starts and ends along the piece, measured in a font like the PDF's (letters aren't equally wide).
            ruler.font = `100px ${t.styles?.[it.fontName]?.fontFamily || 'sans-serif'}`;
            const full = ruler.measureText(it.str).width || 1;
            const at = i => Math.min(ruler.measureText(it.str.slice(0, i)).width / full, 1);
            while (from !== -1) {
                const a = at(map[from]);
                const b = at(map[from + query.length - 1] + 1);
                const m = document.createElement('span');
                m.style.left = `${tx[4] + width * a}px`;
                m.style.top = `${tx[5] - height}px`;
                m.style.width = `${Math.max(width * (b - a), 4)}px`;
                m.style.height = `${height * 1.15}px`;
                layer.append(m);
                from = flat.indexOf(query, from + query.length);
            }
        }
        if (layer.children.length && query) {
            p.marks = layer;
            p.el.append(layer);
        }
    }

    // Open where we were asked to (a source from the rules chat, or a reload).
    if (current > 1) requestAnimationFrame(() => go(current, true));
}
