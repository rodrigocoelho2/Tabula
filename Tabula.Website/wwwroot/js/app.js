/* Tabula — the page scripts: numbers that count up, the score sheet (who played, the steppers, the winner, the
   timer), the cards of a game, BoardGameGeek as you type, tonight's picks, the rules chat and the colour swatches.
   Every page also works without it, a little less smoothly (except the score sheet and the chat, which need it). */
'use strict';

(function () {
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const token = document.querySelector('meta[name="request-verification-token"]')?.content || '';
    const $ = (selector, root) => (root || document).querySelector(selector);
    const $$ = (selector, root) => Array.from((root || document).querySelectorAll(selector));
    const esc = value => String(value ?? '').replace(/[&<>"']/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
    const num = value => (value < 0 ? '−' + Math.abs(value) : String(value));

    /* ---------- A link to the page you're on does nothing (no reload): it only scrolls back to the top ---------- */
    document.addEventListener('click', e => {
        if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        const a = e.target.closest && e.target.closest('a[href]');
        if (!a || a.target === '_blank' || a.hasAttribute('download')) return;
        let to;
        try { to = new URL(a.href, location.href); } catch { return; }
        if (to.origin !== location.origin || to.hash) return;
        const here = location.pathname.replace(/\/+$/, '') || '/';
        const there = to.pathname.replace(/\/+$/, '') || '/';
        if (here !== there || to.search !== location.search) return;
        e.preventDefault();
        if (window.scrollY > 0) window.scrollTo({ top: 0, behavior: reduceMotion ? 'auto' : 'smooth' });
    });

    /* ---------- Toast ---------- */
    let toastTimer;
    function toast(text, isError) {
        const el = $('.toast');
        if (!el) return;
        el.textContent = text;
        el.classList.toggle('err', !!isError);
        el.hidden = false;
        requestAnimationFrame(() => el.classList.add('show'));
        clearTimeout(toastTimer);
        toastTimer = setTimeout(() => { el.classList.remove('show'); setTimeout(() => { el.hidden = true; }, 300); }, 3000);
    }

    /* ---------- Calls to the Website's JSON actions ---------- */
    async function call(url, body) {
        try {
            const response = await fetch(url, body === undefined
                ? { credentials: 'same-origin', headers: { Accept: 'application/json' } }
                : {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                    body: JSON.stringify(body),
                    credentials: 'same-origin',
                });
            if (response.status === 401) { location.href = '/sign-in?returnUrl=' + encodeURIComponent(location.pathname + location.search); return null; }
            const result = await response.json();
            if (!result.isValid) {
                toast((result.validationErrors || []).map(e => e.message).join(' ') || 'Não deu.', true);
                return null;
            }
            return result.data ?? true;
        } catch {
            toast('A Tabula não está a responder.', true);
            return null;
        }
    }
    const post = (url, body) => call(url, body ?? {});
    const get = url => call(url);

    /* ---------- Numbers count up ---------- */
    (function countUp() {
        const items = $$('[data-count]');
        if (!items.length || reduceMotion) return;
        const start = performance.now();
        const finals = items.map(el => ({ el, to: parseFloat(el.dataset.count) || 0 }));
        function frame(now) {
            const p = Math.min(1, (now - start) / 900);
            const eased = 1 - Math.pow(1 - p, 3);
            finals.forEach(({ el, to }) => { el.textContent = Math.round(p < 1 ? to * eased : to).toLocaleString('pt-PT'); });
            if (p < 1) requestAnimationFrame(frame);
        }
        requestAnimationFrame(frame);
    })();

    /* ---------- Forms that ask first, forms that send themselves, buttons that show they're working ---------- */
    document.addEventListener('submit', e => {
        const form = e.target.closest('form[data-confirm]');
        if (form && !confirm(form.dataset.confirm)) { e.preventDefault(); return; }
        const b = e.submitter || $('button[type=submit]', e.target);
        if (b && e.target.method?.toLowerCase() === 'post') b.classList.add('busy');
    });
    $$('form[data-autosubmit]').forEach(form => form.addEventListener('change', () => form.requestSubmit()));

    /* ---------- Settings: the colour ---------- */
    const accents = $('[data-accents]');
    if (accents) {
        const pick = key => $$('[data-accent-pick]', accents).forEach(b => b.setAttribute('aria-checked', b.dataset.accentPick === key ? 'true' : 'false'));
        accents.addEventListener('click', async e => {
            const button = e.target.closest('[data-accent-pick]');
            if (!button) return;
            const root = document.documentElement;
            const before = root.dataset.accent;
            const key = button.dataset.accentPick;
            if (key === before) return;
            root.dataset.accent = key;
            pick(key);
            const result = await post('/settings/accent', { accent: key });
            if (!result) { root.dataset.accent = before; pick(before); return; }
            toast(`Agora é ${$('span:last-child', button)?.textContent || 'outra cor'}`);
        });
    }

    /* ---------- A game's cards (for the sleeves) ---------- */
    const editor = $('.cards-editor');
    if (editor) {
        const rowsBox = $('[data-card-rows]', editor);
        const template = $('[data-card-template]', editor);
        const addRow = group => {
            const row = template.content.firstElementChild.cloneNode(true);
            $('[data-k=label]', row).value = group?.label ?? '';
            $('[data-k=sizeKey]', row).value = group?.sizeKey ?? 'standard';
            $('[data-k=count]', row).value = group?.count ?? '';
            $('[data-k=sleeved]', row).value = group?.sleeved ?? 0;
            rowsBox.append(row);
            return row;
        };
        JSON.parse(editor.dataset.cards || '[]').forEach(addRow);
        if (!rowsBox.children.length) addRow();
        $('[data-card-add]', editor).addEventListener('click', () => $('[data-k=label]', addRow()).focus());
        $('[data-card-all]', editor).addEventListener('click', () => $$('.card-row', rowsBox).forEach(row => { $('[data-k=sleeved]', row).value = $('[data-k=count]', row).value || 0; }));
        rowsBox.addEventListener('click', e => { if (e.target.closest('[data-card-remove]')) e.target.closest('.card-row').remove(); });
        $('[data-card-save]', editor).addEventListener('click', async e => {
            const groups = $$('.card-row', rowsBox)
                .map(row => ({
                    label: $('[data-k=label]', row).value.trim(),
                    sizeKey: $('[data-k=sizeKey]', row).value,
                    count: parseInt($('[data-k=count]', row).value, 10) || 0,
                    sleeved: parseInt($('[data-k=sleeved]', row).value, 10) || 0,
                }))
                .filter(g => g.label || g.count > 0);
            e.currentTarget.classList.add('busy');
            const saved = await post(`/games/${editor.dataset.game}/cards`, groups);
            e.currentTarget.classList.remove('busy');
            if (saved) toast('Cartas guardadas');
        });
    }

    /* ---------- Add game: BoardGameGeek as you type ---------- */
    const bgg = $('[data-bgg]');
    if (bgg && $('[data-bgg-q]', bgg)) {
        const q = $('[data-bgg-q]', bgg);
        const out = $('[data-bgg-results]', bgg);
        const wish = bgg.dataset.wishlist === 'true' ? '&wishlist=true' : '';
        let timer, seq = 0;
        q.addEventListener('input', () => {
            clearTimeout(timer);
            timer = setTimeout(async () => {
                const words = q.value.trim();
                if (words.length < 2) { out.innerHTML = ''; return; }
                const mine = ++seq;
                out.innerHTML = '<p class="muted small"><span class="dots"><i></i><i></i><i></i></span> A procurar…</p>';
                const found = await get('/games/bgg?q=' + encodeURIComponent(words));
                if (mine !== seq || !found) return;
                out.innerHTML = found.problem
                    ? `<p class="note err">${esc(found.problem)}</p>`
                    : found.results.length === 0
                        ? '<p class="muted small">Nada encontrado com essas palavras.</p>'
                        : found.results.map(r => `<a href="/games/add?bgg=${r.id}${wish}">${esc(r.name)}<span>${r.year ?? ''}</span></a>`).join('');
            }, 320);
        });
    }

    /* ---------- Tonight: one suggestion at a time ---------- */
    const picks = $('[data-picks]');
    if (picks) {
        const slides = $$('[data-pick]', picks);
        const dots = $$('.pick-dots i', picks);
        let at = 0;
        picks.addEventListener('click', e => {
            if (!e.target.closest('[data-next]')) return;
            slides[at].hidden = true;
            at = (at + 1) % slides.length;
            slides[at].hidden = false;
            dots.forEach((d, i) => d.classList.toggle('on', i === at));
        });
    }

    /* ---------- The rules chat ---------- */
    const chat = $('[data-chat]');
    const ask = $('[data-ask]');
    if (chat && ask) {
        const area = $('textarea', ask);
        const grow = () => { area.style.height = 'auto'; area.style.height = Math.min(160, area.scrollHeight) + 'px'; };
        area.addEventListener('input', grow);
        area.addEventListener('keydown', e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); ask.requestSubmit(); } });
        $('[data-suggest]')?.addEventListener('click', e => {
            const chip = e.target.closest('button');
            if (!chip) return;
            area.value = chip.textContent.trim();
            ask.requestSubmit();
        });
        const scroll = () => window.scrollTo({ top: document.body.scrollHeight, behavior: reduceMotion ? 'auto' : 'smooth' });
        const bubble = (cls, html) => {
            const div = document.createElement('div');
            div.className = 'bubble ' + cls;
            div.innerHTML = html;
            chat.append(div);
            return div;
        };
        const sourcesHtml = sources => !sources?.length ? '' :
            '<span class="sources">' + sources.map(s =>
                `<a class="src" href="/games/${chat.dataset.game}/rulebook${s.page ? '?page=' + s.page : ''}">${s.page ? 'p. ' + s.page : 'Livro'}${s.section ? ' · ' + esc(s.section) : ''}</a>`).join('') + '</span>';
        ask.addEventListener('submit', async e => {
            e.preventDefault();
            const question = area.value.trim();
            if (!question) return;
            const button = $('button[type=submit]', ask);
            button.classList.add('busy');
            area.value = '';
            grow();
            bubble('q', esc(question));
            const waiting = bubble('a thinking', 'A ler o livro de regras <span class="dots"><i></i><i></i><i></i></span>');
            scroll();
            const answer = await post('/rules/ask', { gameId: Number(chat.dataset.game), question });
            button.classList.remove('busy');
            if (!answer) { waiting.remove(); area.value = question; return; }
            waiting.classList.remove('thinking');
            waiting.innerHTML = esc(answer.answer) + sourcesHtml(answer.sources);
            scroll();
        });
        if (chat.children.length > 2) window.scrollTo({ top: document.body.scrollHeight });
    }

    /* ---------- The score sheet ---------- */
    const log = $('[data-log]');
    if (log) scoreSheet(log);

    function scoreSheet(root) {
        const cfg = JSON.parse(root.dataset.log);
        const sheet = cfg.sheet;
        const style = sheet.style; // Points, WinnerOnly, Cooperative
        const players = cfg.players.slice();
        const byId = id => players.find(p => p.id === id);
        const editing = cfg.editing;
        const state = {
            seats: [],                 // player ids, in order
            values: {},                // playerId -> { categoryKey: number }
            typed: {},                 // playerId -> a total typed by hand (no categories)
            winners: new Set(),        // marked by hand
            manualWin: false,
            coopWon: null,
            metric: '',
            active: null,
        };

        if (editing) {
            editing.seats.forEach(s => {
                state.seats.push(s.playerId);
                state.values[s.playerId] = Object.assign({}, s.details || {});
                if (s.score !== null && s.score !== undefined && Object.keys(s.details || {}).length === 0) state.typed[s.playerId] = s.score;
                if (s.isWinner) state.winners.add(s.playerId);
            });
            state.coopWon = editing.coopWon;
            state.metric = editing.metric || '';
            $('[data-minutes]').value = editing.minutes ?? '';
            $('[data-notes]').value = editing.notes ?? '';
            $('[data-played-on]').value = editing.playedOn;
            // A points sheet whose winners don't match the highest total was marked by hand.
            if (style === 'Points') {
                const best = Math.max(...state.seats.map(total));
                const auto = state.seats.filter(id => total(id) === best);
                state.manualWin = auto.length !== state.winners.size || auto.some(id => !state.winners.has(id));
            }
        } else {
            $('[data-played-on]').value = cfg.today;
            const me = players.find(p => p.isMe);
            if (me) state.seats.push(me.id);
            // The usual opponent: the one with most plays.
            const other = players.filter(p => !p.isMe).sort((a, b) => b.plays - a.plays)[0];
            if (other && cfg.maxPlayers >= 2) state.seats.push(other.id);
        }
        state.active = state.seats[0] ?? null;

        function total(id) {
            if (sheet.categories.length === 0) return null;
            const v = state.values[id] || {};
            const keys = Object.keys(v);
            if (keys.length === 0 && state.typed[id] !== undefined) return state.typed[id];
            return sheet.categories.reduce((sum, c) => sum + (c.neg ? -1 : 1) * c.mult * (v[c.key] || 0), 0);
        }
        function winners() {
            if (style === 'Cooperative') return new Set();
            if (style === 'WinnerOnly' || state.manualWin) return state.winners;
            const totals = state.seats.map(id => ({ id, t: total(id) }));
            if (!totals.length) return new Set();
            const best = Math.max(...totals.map(x => x.t));
            // Nothing typed yet (everyone at 0): no winner to show.
            if (totals.every(x => x.t === 0)) return new Set();
            return new Set(totals.filter(x => x.t === best).map(x => x.id));
        }

        /* Who played */
        const seatsBox = $('[data-seats]', root);
        const newForm = $('[data-new-player]', root);
        function renderSeats() {
            seatsBox.innerHTML = players.map(p =>
                `<button type="button" class="seat-chip" style="--c:${esc(p.color)}" aria-pressed="${state.seats.includes(p.id)}" data-seat="${p.id}"><i></i>${esc(p.name)}${p.isMe ? ' <small class="faint">(tu)</small>' : ''}</button>`).join('')
                + '<button type="button" class="seat-chip add" data-seat-new>+ Novo jogador</button>';
            $('[data-seat-count]', root).textContent = `${state.seats.length} ${state.seats.length === 1 ? 'jogador' : 'jogadores'}`;
        }
        seatsBox.addEventListener('click', e => {
            if (e.target.closest('[data-seat-new]')) { newForm.hidden = false; $('input', newForm).focus(); return; }
            const chip = e.target.closest('[data-seat]');
            if (!chip) return;
            const id = Number(chip.dataset.seat);
            if (state.seats.includes(id)) {
                state.seats = state.seats.filter(x => x !== id);
                state.winners.delete(id);
            } else {
                state.seats.push(id);
            }
            if (!state.seats.includes(state.active)) state.active = state.seats[0] ?? null;
            render();
        });
        newForm.addEventListener('submit', async e => {
            e.preventDefault();
            const name = $('input', newForm).value.trim();
            if (!name) return;
            const player = await post('/players', { name });
            if (!player) return;
            players.push({ id: player.id, name: player.name, color: player.color, isMe: false, plays: 0 });
            state.seats.push(player.id);
            state.active = player.id;
            $('input', newForm).value = '';
            newForm.hidden = true;
            render();
        });
        $('[data-new-player-cancel]', root).addEventListener('click', () => { newForm.hidden = true; });

        /* The sheet */
        const box = $('[data-sheet]', root);
        function renderSheet() {
            if (state.seats.length === 0) { box.innerHTML = '<p class="muted">Escolhe quem jogou.</p>'; return; }
            const won = winners();
            if (style === 'Cooperative') {
                box.innerHTML = `<div class="section-head"><h2>Resultado</h2></div>
                    <div class="coop-result">
                        <button type="button" class="won" data-coop="true" aria-pressed="${state.coopWon === true}">Ganhámos</button>
                        <button type="button" class="lost" data-coop="false" aria-pressed="${state.coopWon === false}">Perdemos</button>
                    </div>
                    ${sheet.metric ? `<label class="field"><span class="label">${esc(sheet.metric)}</span><input data-metric maxlength="40" value="${esc(state.metric)}" ${sheet.metricMax ? `type="number" min="0" max="${sheet.metricMax}" inputmode="numeric"` : ''} /></label>` : ''}`;
                return;
            }
            if (style === 'WinnerOnly') {
                box.innerHTML = `<div class="section-head"><h2>Quem ganhou?</h2><span class="muted small">podem ser vários</span></div>
                    <div class="seats">${state.seats.map(id => { const p = byId(id); return `<button type="button" class="win-toggle" data-win="${id}" aria-pressed="${state.winners.has(id)}">${winIcon}${esc(p.name)}</button>`; }).join('')}</div>`;
                return;
            }
            const tabs = state.seats.map(id => {
                const p = byId(id);
                return `<button type="button" class="who-tab" style="--c:${esc(p.color)}" data-tab="${id}" aria-pressed="${state.active === id}"><span>${won.has(id) ? crown : ''}${esc(p.name)}</span><b>${num(total(id))}</b></button>`;
            }).join('');
            const v = state.values[state.active] || {};
            const lines = sheet.categories.map(c => {
                const value = v[c.key] ?? (sheet.categories.length === 1 && state.typed[state.active] !== undefined ? state.typed[state.active] : 0);
                return `<div class="line"><div class="line-text"><b>${esc(c.label)}</b><span>${esc(c.hint)}</span></div>
                    <div class="stepper${c.neg ? ' neg' : ''}">
                        <button type="button" data-step="-1" data-key="${c.key}" aria-label="Menos ${esc(c.label)}">−</button>
                        <input type="number" inputmode="numeric" min="0" max="${c.max || 999}" value="${value}" data-key="${c.key}" aria-label="${esc(c.label)}" />
                        <button type="button" data-step="1" data-key="${c.key}" aria-label="Mais ${esc(c.label)}">+</button>
                    </div></div>`;
            }).join('');
            const leaders = [...won].map(id => byId(id)?.name).filter(Boolean);
            box.innerHTML = `<div class="section-head"><h2>Pontuação</h2><span class="muted small">${esc(sheet.name)}</span></div>
                <div class="who-tabs">${tabs}</div>
                <div class="lines">${lines}</div>
                <div class="total-line"><span>${state.manualWin ? 'Vencedor' : 'A ganhar'}: <b class="win">${leaders.length ? esc(leaders.join(' & ')) : '—'}</b></span>
                    <button type="button" class="link" style="background:none;border:0;cursor:pointer" data-manual>${state.manualWin ? 'Voltar ao automático' : 'Escolher à mão'}</button></div>
                ${state.manualWin ? `<div class="seats">${state.seats.map(id => `<button type="button" class="win-toggle" data-win="${id}" aria-pressed="${state.winners.has(id)}">${winIcon}${esc(byId(id).name)}</button>`).join('')}</div>` : ''}`;
        }
        const crown = '<svg class="ic crown" viewBox="0 0 24 24" aria-hidden="true"><path d="M4 18h16M4.5 15.5 3.5 7l5 3.5L12 5l3.5 5.5 5-3.5-1 8.5z"/></svg>';
        const winIcon = '<svg class="ic" viewBox="0 0 24 24" aria-hidden="true"><path d="M7.5 4h9v5a4.5 4.5 0 0 1-9 0z"/><path d="M7.5 6H4.5a3 3 0 0 0 3 4M16.5 6h3a3 3 0 0 1-3 4M12 13.5V17M8.5 20h7"/></svg>';

        function setValue(key, value) {
            const c = sheet.categories.find(x => x.key === key);
            const max = c?.max || 999;
            const v = Math.max(0, Math.min(max, value | 0));
            state.values[state.active] = Object.assign({}, state.values[state.active] || {}, { [key]: v });
            delete state.typed[state.active];
        }
        box.addEventListener('click', e => {
            const t = e.target;
            const tab = t.closest('[data-tab]');
            if (tab) { state.active = Number(tab.dataset.tab); render(); return; }
            const step = t.closest('[data-step]');
            if (step) {
                const key = step.dataset.key;
                const current = (state.values[state.active] || {})[key] ?? (sheet.categories.length === 1 ? state.typed[state.active] ?? 0 : 0);
                setValue(key, current + Number(step.dataset.step));
                render(true);
                return;
            }
            const win = t.closest('[data-win]');
            if (win) {
                const id = Number(win.dataset.win);
                state.winners.has(id) ? state.winners.delete(id) : state.winners.add(id);
                render();
                return;
            }
            if (t.closest('[data-manual]')) {
                state.manualWin = !state.manualWin;
                if (state.manualWin) state.winners = new Set(winners());
                render();
                return;
            }
            const coop = t.closest('[data-coop]');
            if (coop) { state.coopWon = coop.dataset.coop === 'true'; render(); }
        });
        box.addEventListener('input', e => {
            if (e.target.matches('[data-metric]')) { state.metric = e.target.value; summary(); return; }
            if (e.target.matches('input[data-key]')) {
                setValue(e.target.dataset.key, parseInt(e.target.value, 10) || 0);
                // Keep the focus in the field: only the totals change.
                const won = winners();
                $$('[data-tab]', box).forEach(tab => {
                    const id = Number(tab.dataset.tab);
                    $('b', tab).textContent = num(total(id));
                    $('span', tab).innerHTML = (won.has(id) ? crown : '') + esc(byId(id).name);
                });
                summary();
            }
        });
        box.addEventListener('focusin', e => { if (e.target.matches('input[data-key]')) e.target.select(); });

        function summary() {
            const el = $('[data-summary]');
            if (state.seats.length === 0) { el.textContent = 'Ninguém escolhido'; return; }
            if (style === 'Cooperative') {
                el.innerHTML = state.coopWon === null ? 'Ganharam ou perderam?' : `<span class="${state.coopWon ? 'good' : 'bad'}"><b>${state.coopWon ? 'Vitória da mesa' : 'Derrota'}</b></span>${state.metric ? ' · ' + esc(state.metric) : ''}`;
                return;
            }
            const names = [...winners()].map(id => byId(id)?.name).filter(Boolean);
            el.innerHTML = names.length ? `Vence: <b class="win">${esc(names.join(' & '))}</b>` : 'Ainda sem vencedor';
        }

        function render(keepTabs) {
            renderSeats();
            renderSheet();
            summary();
        }
        render();

        /* The timer: counts while the game is on, and fills in the minutes */
        const timer = $('[data-timer]', root);
        const timerText = $('[data-timer-text]', root);
        const key = 'tabula-timer-' + cfg.gameId;
        let started = null;
        try { started = Number(localStorage.getItem(key)) || null; } catch { }
        const show = () => {
            const s = started ? Math.floor((Date.now() - started) / 1000) : 0;
            timerText.textContent = `${Math.floor(s / 3600)}:${String(Math.floor(s / 60) % 60).padStart(2, '0')}:${String(s % 60).padStart(2, '0')}`;
            timer.classList.toggle('on', !!started);
        };
        setInterval(show, 1000);
        show();
        timer.addEventListener('click', () => {
            if (started) {
                const minutes = Math.max(1, Math.round((Date.now() - started) / 60000));
                $('[data-minutes]').value = minutes;
                started = null;
                try { localStorage.removeItem(key); } catch { }
                toast(`Duração: ${minutes} min`);
            } else {
                started = Date.now();
                try { localStorage.setItem(key, String(started)); } catch { }
            }
            show();
        });

        /* Save */
        $('[data-save]').addEventListener('click', async e => {
            if (state.seats.length === 0) { toast('Escolhe quem jogou.', true); return; }
            if (style === 'Cooperative' && state.coopWon === null) { toast('Ganharam ou perderam?', true); return; }
            const won = winners();
            let minutes = parseInt($('[data-minutes]').value, 10) || null;
            if (!minutes && started) minutes = Math.max(1, Math.round((Date.now() - started) / 60000));
            const body = {
                id: cfg.playId,
                gameId: cfg.gameId,
                playedOn: $('[data-played-on]').value || null,
                minutes,
                notes: $('[data-notes]').value.trim() || null,
                coopWon: style === 'Cooperative' ? state.coopWon : null,
                metric: style === 'Cooperative' ? (state.metric || '').toString().trim() || null : null,
                seats: state.seats.map(id => {
                    const details = style === 'Points' ? (state.values[id] || {}) : {};
                    const hasDetails = Object.keys(details).length > 0;
                    return {
                        playerId: id,
                        score: style === 'Points' && !hasDetails ? (state.typed[id] ?? 0) : null,
                        isWinner: style === 'WinnerOnly' || (style === 'Points' && state.manualWin) ? won.has(id) : false,
                        details: hasDetails ? details : null,
                    };
                }),
            };
            e.currentTarget.classList.add('busy');
            const saved = await post('/plays', body);
            e.currentTarget.classList.remove('busy');
            if (!saved) return;
            try { localStorage.removeItem(key); } catch { }
            location.href = `/games/${cfg.gameId}`;
        });
    }

    /* ---------- Games' pictures: the smaller copies, made once ----------
       The server keeps each picture as it came from BoardGameGeek (often 3000 px and a few MB). The first time one is
       shown, the original comes in place of the thumb or banner (the response says so in Server-Timing); the page then
       draws the two copies (480 px for tiles, 1280 px for the game's page) and sends them back. From then on every page
       gets the small copy, kept by the browser for a year. */
    // Pictures already sent (this page), and the ones the server took (this tab): a page left mid-way retries on the next.
    const coverDone = new Set();
    let coverSent = [];
    try { coverSent = JSON.parse(sessionStorage.getItem('tabula.covers') || '[]'); } catch { }
    coverSent.forEach(u => coverDone.add(u));
    const coverQueue = [];
    let coverBusy = false;

    function coverIsOriginal(img) {
        const entry = performance.getEntriesByName(img.currentSrc || img.src)[0];
        if (entry && entry.serverTiming) return entry.serverTiming.some(t => t.name === 'cover' && t.description === 'original');
        return false;
    }

    function coverCheck(img) {
        const url = img.dataset.cover;
        if (!url || coverDone.has(url) || !img.naturalWidth || !coverIsOriginal(img)) return;
        coverDone.add(url);
        coverQueue.push(img);
        coverNext();
    }

    function coverCanvas(img, max, background) {
        const w = img.naturalWidth, h = img.naturalHeight;
        const r = Math.min(1, max / Math.max(w, h));
        const canvas = document.createElement('canvas');
        canvas.width = Math.max(1, Math.round(w * r));
        canvas.height = Math.max(1, Math.round(h * r));
        const ctx = canvas.getContext('2d');
        if (background) { ctx.fillStyle = background; ctx.fillRect(0, 0, canvas.width, canvas.height); }
        ctx.imageSmoothingQuality = 'high';
        ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
        return canvas;
    }

    async function coverEncode(img, max) {
        const toBlob = (canvas, type, q) => new Promise(resolve => canvas.toBlob(resolve, type, q));
        let blob = await toBlob(coverCanvas(img, max), 'image/webp', 0.82);
        // Safari can't write WebP: JPEG then, over the app's background (JPEG has no transparency).
        if (!blob || blob.type !== 'image/webp') blob = await toBlob(coverCanvas(img, max, '#10261F'), 'image/jpeg', 0.85);
        const data = await new Promise(resolve => { const reader = new FileReader(); reader.onload = () => resolve(String(reader.result)); reader.readAsDataURL(blob); });
        return { data: data.slice(data.indexOf(',') + 1), type: blob.type };
    }

    async function coverNext() {
        if (coverBusy || !coverQueue.length) return;
        coverBusy = true;
        const img = coverQueue.shift();
        try {
            const thumb = await coverEncode(img, 480);
            const banner = await coverEncode(img, 1280);
            const response = await fetch('/cover/sizes', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                credentials: 'same-origin',
                body: JSON.stringify({ url: img.dataset.cover, thumb: thumb.data, thumbType: thumb.type, banner: banner.data, bannerType: banner.type }),
            });
            if (response.ok) {
                coverSent.push(img.dataset.cover);
                try { sessionStorage.setItem('tabula.covers', JSON.stringify(coverSent)); } catch { }
            }
        } catch { /* the next page tries again */ }
        coverBusy = false;
        setTimeout(coverNext, 150);
    }

    document.querySelectorAll('img[data-cover]').forEach(img => {
        if (img.complete && img.naturalWidth) coverCheck(img);
        else img.addEventListener('load', () => coverCheck(img), { once: true });
    });

    if ('serviceWorker' in navigator && location.protocol === 'https:') {
        navigator.serviceWorker.register('/sw.js').catch(() => { });
    }
})();
