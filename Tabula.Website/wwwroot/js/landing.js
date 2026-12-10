/* Tabula — the landing page: the die leans towards the pointer and the glow follows it, the year's plays count up,
   the features play their scene the first time they scroll in. Everything degrades to a still page with reduced
   motion or without JavaScript. */
'use strict';

(function () {
    const page = document.querySelector('[data-landing]');
    if (!page) return;
    const still = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    /* Sections play the first time they scroll into view. */
    const sections = [...page.querySelectorAll('[data-reveal]')];
    sections.forEach((section, index) => section.style.setProperty('--stagger', (index % 4) * 90 + 'ms'));
    if (still || !('IntersectionObserver' in window)) {
        sections.forEach(section => section.classList.add('in'));
    } else {
        const observer = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add('in');
                    observer.unobserve(entry.target);
                }
            });
        }, { threshold: 0.25 });
        sections.forEach(section => observer.observe(section));
    }

    /* The year's plays count up once the card is in. */
    const counter = page.querySelector('[data-count-to]');
    if (counter && !still) {
        const target = parseInt(counter.dataset.countTo, 10) || 0;
        counter.textContent = '0';
        const start = performance.now() + 1300;
        const duration = 1600;
        const step = now => {
            const t = Math.min(1, Math.max(0, (now - start) / duration));
            counter.textContent = String(Math.round(target * (1 - Math.pow(1 - t, 4))));
            if (t < 1) requestAnimationFrame(step);
        };
        requestAnimationFrame(step);
    }

    /* The die leans towards the pointer, and the glow follows it (computers only). */
    const stage = page.querySelector('[data-stage]');
    const tilt = page.querySelector('[data-tilt]');
    const glow = page.querySelector('.felt-glow');
    if (stage && tilt && !still && window.matchMedia('(pointer: fine)').matches) {
        let frame = 0;
        window.addEventListener('pointermove', event => {
            if (frame) return;
            frame = requestAnimationFrame(() => {
                frame = 0;
                const box = stage.getBoundingClientRect();
                const x = (event.clientX - (box.left + box.width / 2)) / window.innerWidth;
                const y = (event.clientY - (box.top + box.height / 2)) / window.innerHeight;
                tilt.style.setProperty('--ry', (24 + x * 30).toFixed(2) + 'deg');
                tilt.style.setProperty('--rx', (-18 - y * 24).toFixed(2) + 'deg');
                if (glow) {
                    glow.style.setProperty('--gx', (x * 60).toFixed(1) + 'px');
                    glow.style.setProperty('--gy', (y * 60).toFixed(1) + 'px');
                }
            });
        }, { passive: true });
    }
})();
