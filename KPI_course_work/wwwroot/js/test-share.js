(() => {
    async function copyTextToClipboard(text) {
        if (navigator.clipboard && window.isSecureContext) {
            try {
                await navigator.clipboard.writeText(text);
                return true;
            } catch {
                // If the window is not in focus, we use the fallback below.
            }
        }

        const textarea = document.createElement('textarea');
        textarea.value = text;
        textarea.style.position = 'fixed';
        textarea.style.opacity = '0';
        document.body.appendChild(textarea);
        textarea.focus();
        textarea.select();

        try {
            return document.execCommand('copy');
        } finally {
            document.body.removeChild(textarea);
        }
    }

    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('.share-test-btn');
        if (!btn) return;

        const url = btn.getAttribute('data-share-url');
        if (!url) return;

        const copied = await copyTextToClipboard(url);
        if (!copied) return;

        const originalText = btn.dataset.originalText || btn.textContent.trim();
        btn.dataset.originalText = originalText;

        btn.textContent = 'Скопійовано!';
        btn.classList.remove('btn-outline-primary');
        btn.classList.add('btn-success');

        const alertBox = document.getElementById('share-status-alert');
        if (alertBox) {
            alertBox.textContent = `Посилання скопійовано: ${url}`;
            alertBox.classList.remove('d-none');
        }

        clearTimeout(btn._resetTimer);
        btn._resetTimer = setTimeout(() => {
            btn.textContent = originalText;
            btn.classList.remove('btn-success');
            btn.classList.add('btn-outline-primary');
        }, 2000);
    });
})();