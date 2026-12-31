window.archStudioLayout = (function () {
    const DEFAULTS = { left: 268, right: 312, bottom: 200 };
    const LIMITS = {
        left: { min: 210, max: 520 },
        right: { min: 250, max: 540 },
        bottom: { min: 110, max: 460 }
    };
    const KEYS = {
        left: 'archstudio.sidebarW',
        right: 'archstudio.panelRightW',
        bottom: 'archstudio.drawerH'
    };

    let dotNetRef = null;
    let draggingMode = null; // null | 'ew' | 'ns'
    let lastCursorMode = 'default';
    let hoverBound = false;

    function applySize(side, px) {
        const lim = LIMITS[side];
        const clamped = Math.max(lim.min, Math.min(lim.max, Math.round(px)));
        const cssVar = side === 'left' ? '--sidebar-w' : side === 'right' ? '--panel-right-w' : '--drawer-h';
        document.documentElement.style.setProperty(cssVar, clamped + 'px');
        try { localStorage.setItem(KEYS[side], String(clamped)); } catch { }
    }

    function restoreSizes() {
        ['left', 'right', 'bottom'].forEach(side => {
            try {
                const saved = parseInt(localStorage.getItem(KEYS[side]), 10);
                if (!Number.isNaN(saved)) applySize(side, saved);
            } catch { }
        });
    }

    function setNativeCursor(mode) {
        if (mode === lastCursorMode) return;
        lastCursorMode = mode;
        if (dotNetRef) {
            try { dotNetRef.invokeMethodAsync('SetCursorMode', mode); } catch { }
        }
    }

    function bindGlobalHoverCursor() {
        if (hoverBound) return;
        hoverBound = true;
        window.addEventListener('pointermove', (ev) => {
            if (draggingMode) {
                setNativeCursor(draggingMode);
                return;
            }
            const t = ev.target && ev.target.closest ? ev.target : null;
            if (t && t.closest('.pane-resizer')) setNativeCursor('ew');
            else if (t && t.closest('.pane-resizer-h')) setNativeCursor('ns');
            else setNativeCursor('default');
        }, { passive: true });
        window.addEventListener('pointerleave', () => {
            if (!draggingMode) setNativeCursor('default');
        });
    }

    function bindHResizer(el, side) {
        if (!el || el.dataset.bound === '1') return;
        el.dataset.bound = '1';

        el.addEventListener('dblclick', () => applySize(side, DEFAULTS[side]));
        el.addEventListener('pointerover', () => setNativeCursor('ew'));
        el.addEventListener('pointerleave', () => { if (!draggingMode) setNativeCursor('default'); });

        el.addEventListener('pointerdown', (ev) => {
            ev.preventDefault();
            draggingMode = 'ew';
            setNativeCursor('ew');
            el.classList.add('is-dragging');
            document.documentElement.style.cursor = 'ew-resize';
            document.body.style.cursor = 'ew-resize';

            const startX = ev.clientX;
            const cssVar = side === 'left' ? '--sidebar-w' : '--panel-right-w';
            const computed = parseFloat(getComputedStyle(document.documentElement).getPropertyValue(cssVar));
            const startWidth = Number.isNaN(computed) ? DEFAULTS[side] : computed;

            const onMove = (moveEv) => {
                const dx = moveEv.clientX - startX;
                applySize(side, side === 'left' ? startWidth + dx : startWidth - dx);
            };
            const onUp = () => {
                draggingMode = null;
                setNativeCursor('default');
                el.classList.remove('is-dragging');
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

    function bindVResizer(el) {
        if (!el || el.dataset.bound === '1') return;
        el.dataset.bound = '1';

        el.addEventListener('dblclick', () => applySize('bottom', DEFAULTS.bottom));
        el.addEventListener('pointerover', () => setNativeCursor('ns'));
        el.addEventListener('pointerleave', () => { if (!draggingMode) setNativeCursor('default'); });

        el.addEventListener('pointerdown', (ev) => {
            ev.preventDefault();
            draggingMode = 'ns';
            setNativeCursor('ns');
            el.classList.add('is-dragging');
            document.documentElement.style.cursor = 'ns-resize';
            document.body.style.cursor = 'ns-resize';

            const startY = ev.clientY;
            const computed = parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--drawer-h'));
            const startH = Number.isNaN(computed) ? DEFAULTS.bottom : computed;

            const onMove = (moveEv) => {
                const dy = startY - moveEv.clientY;
                applySize('bottom', startH + dy);
            };
            const onUp = () => {
                draggingMode = null;
                setNativeCursor('default');
                el.classList.remove('is-dragging');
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

    function bindAll() {
        bindHResizer(document.querySelector('.resizer-left'), 'left');
        bindHResizer(document.querySelector('.resizer-right'), 'right');
        bindVResizer(document.querySelector('.resizer-bottom'));
    }

    function init(ref) {
        if (ref) dotNetRef = ref;
        restoreSizes();
        bindGlobalHoverCursor();
        bindAll();
    }

    return { init, bindAll, applySize };
})();
