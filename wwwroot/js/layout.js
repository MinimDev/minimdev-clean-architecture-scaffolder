window.archStudioLayout = (function () {
    const DEFAULTS = { left: 252, right: 324 };
    const LIMITS = {
        left: { min: 185, max: 480 },
        right: { min: 250, max: 560 }
    };
    const KEYS = {
        left: 'archstudio.sidebarW',
        right: 'archstudio.panelRightW'
    };

    let initialized = false;

    function applyWidth(side, px) {
        const lim = LIMITS[side];
        const clamped = Math.max(lim.min, Math.min(lim.max, Math.round(px)));
        const cssVar = side === 'left' ? '--sidebar-w' : '--panel-right-w';
        document.documentElement.style.setProperty(cssVar, clamped + 'px');
        try { localStorage.setItem(KEYS[side], String(clamped)); } catch { }
    }

    function restoreWidths() {
        ['left', 'right'].forEach(side => {
            try {
                const saved = parseInt(localStorage.getItem(KEYS[side]), 10);
                if (!Number.isNaN(saved)) applyWidth(side, saved);
            } catch { }
        });
    }

    let dotNetRef = null;
    let isDraggingAny = false;
    let lastCursorState = false;
    let hoverBound = false;

    function setNativeCursor(active) {
        if (active === lastCursorState) return;
        lastCursorState = active;
        if (dotNetRef) {
            try { dotNetRef.invokeMethodAsync('SetResizeCursor', active); } catch { }
        }
    }

    function bindGlobalHoverCursor() {
        if (hoverBound) return;
        hoverBound = true;
        window.addEventListener('pointermove', (ev) => {
            if (isDraggingAny) {
                setNativeCursor(true);
                return;
            }
            const target = ev.target && ev.target.closest ? ev.target.closest('.pane-resizer') : null;
            setNativeCursor(!!target);
        }, { passive: true });
        window.addEventListener('pointerleave', () => {
            if (!isDraggingAny) setNativeCursor(false);
        });
    }

    function bindResizer(el, side) {
        if (!el || el.dataset.bound === '1') return;
        el.dataset.bound = '1';

        el.addEventListener('dblclick', () => applyWidth(side, DEFAULTS[side]));
        el.addEventListener('pointerover', () => setNativeCursor(true));
        el.addEventListener('mouseenter', () => setNativeCursor(true));
        el.addEventListener('pointerleave', () => {
            if (!isDraggingAny) setNativeCursor(false);
        });

        el.addEventListener('pointerdown', (ev) => {
            ev.preventDefault();
            isDraggingAny = true;
            setNativeCursor(true);
            el.classList.add('is-dragging');
            document.documentElement.classList.add('is-resizing-col');
            document.body.classList.add('is-resizing-col');
            document.documentElement.style.cursor = 'ew-resize';
            document.body.style.cursor = 'ew-resize';

            const startX = ev.clientX;
            const shell = document.querySelector('.app-shell');
            const cssVar = side === 'left' ? '--sidebar-w' : '--panel-right-w';
            const computed = parseFloat(getComputedStyle(shell || document.documentElement).getPropertyValue(cssVar));
            const startWidth = Number.isNaN(computed) ? DEFAULTS[side] : computed;

            const onMove = (moveEv) => {
                const dx = moveEv.clientX - startX;
                const next = side === 'left' ? startWidth + dx : startWidth - dx;
                applyWidth(side, next);
            };

            const onUp = (upEv) => {
                isDraggingAny = false;
                const overResizer = upEv && upEv.target && upEv.target.closest ? !!upEv.target.closest('.pane-resizer') : false;
                setNativeCursor(overResizer);
                el.classList.remove('is-dragging');
                document.documentElement.classList.remove('is-resizing-col');
                document.body.classList.remove('is-resizing-col');
                document.documentElement.style.cursor = '';
                document.body.style.cursor = '';
                window.removeEventListener('pointermove', onMove);
                window.removeEventListener('pointerup', onUp);
                window.removeEventListener('pointercancel', onUp);
            };

            window.addEventListener('pointermove', onMove);
            window.addEventListener('pointerup', onUp);
            window.addEventListener('pointercancel', onUp);
        });
    }

    function init(ref) {
        if (ref) dotNetRef = ref;
        restoreWidths();
        bindGlobalHoverCursor();
        bindResizer(document.querySelector('.resizer-left'), 'left');
        bindResizer(document.querySelector('.resizer-right'), 'right');
        initialized = true;
    }

    return { init, applyWidth };
})();
