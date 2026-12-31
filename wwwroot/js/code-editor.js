window.archStudioEditor = (function () {
    function attach(textareaId, gutterId, dotNetRef) {
        const ta = document.getElementById(textareaId);
        const gutter = document.getElementById(gutterId);
        if (!ta || ta.dataset.bound === '1') return;
        ta.dataset.bound = '1';

        const syncScroll = () => {
            if (gutter) gutter.scrollTop = ta.scrollTop;
        };
        ta.addEventListener('scroll', syncScroll);

        ta.addEventListener('keydown', (ev) => {
            // Ctrl+S / Cmd+S -> save
            if ((ev.ctrlKey || ev.metaKey) && ev.key.toLowerCase() === 's') {
                ev.preventDefault();
                if (dotNetRef) {
                    try { dotNetRef.invokeMethodAsync('SaveFromShortcutAsync'); } catch { }
                }
                return;
            }

            // Tab -> insert 4 spaces
            if (ev.key === 'Tab') {
                ev.preventDefault();
                const start = ta.selectionStart;
                const end = ta.selectionEnd;
                const val = ta.value;
                ta.value = val.substring(0, start) + '    ' + val.substring(end);
                ta.selectionStart = ta.selectionEnd = start + 4;
                ta.dispatchEvent(new Event('input', { bubbles: true }));
            }
        });
    }

    function scrollToLine(textareaId, lineNumber) {
        const ta = document.getElementById(textareaId);
        if (!ta || !lineNumber || lineNumber < 1) return;
        const lines = ta.value.split('\n');
        let pos = 0;
        const targetIdx = Math.min(lineNumber - 1, lines.length - 1);
        for (let i = 0; i < targetIdx; i++) {
            pos += lines[i].length + 1;
        }
        ta.focus();
        ta.setSelectionRange(pos, pos + (lines[targetIdx]?.length || 0));
        const lineHeight = parseFloat(getComputedStyle(ta).lineHeight) || 19.3;
        ta.scrollTop = Math.max(0, (targetIdx - 4) * lineHeight);
    }

    return { attach, scrollToLine };
})();
