(function () {
    document.addEventListener('DOMContentLoaded', () => {
        const widget = document.getElementById('smartTestAiWidget');
        if (!widget) return;

        const mode = widget.dataset.mode || 'teacher';
        const toggleBtn = document.getElementById('aiToggleBtn');
        const closeBtn = document.getElementById('aiCloseBtn');
        const panel = document.getElementById('aiChatPanel');
        const form = document.getElementById('aiChatForm');
        const input = document.getElementById('aiPromptInput');
        const messages = document.getElementById('aiMessages');
        const sendBtn = document.getElementById('aiSendBtn');

        function escapeHtml(text) {
            return text
                .replace(/&/g, '&amp;')
                .replace(/</g, '&lt;')
                .replace(/>/g, '&gt;')
                .replace(/"/g, '&quot;')
                .replace(/'/g, '&#39;');
        }

        function formatMarkdown(text) {
            let safe = escapeHtml(text);

            // Inline code: `code`
            safe = safe.replace(/`([^`]+)`/g, '<code class="px-1 rounded bg-light border text-dark">$1</code>');

            // Bold: **text**
            safe = safe.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');

            // Italic: *text* (only single asterisks not part of bold)
            safe = safe.replace(/(?<!\*)\*([^*\n]+)\*(?!\*)/g, '<em>$1</em>');

            return safe;
        }

        function appendMessage(text, isUser) {
            const bubble = document.createElement('div');
            bubble.className = isUser
                ? 'p-2 rounded bg-primary text-white align-self-end'
                : 'p-2 rounded bg-white border align-self-start';
            bubble.style.maxWidth = '90%';
            bubble.style.whiteSpace = 'pre-wrap';

            if (isUser) {
                bubble.textContent = text;
            } else {
                bubble.innerHTML = formatMarkdown(text);
            }

            messages.appendChild(bubble);
            messages.scrollTop = messages.scrollHeight;
            return bubble;
        }

        function getPageContext() {
            const main = document.querySelector('main') || document.body;
            const titleEl = document.querySelector('h1, h2, h3');
            const title = titleEl ? titleEl.textContent.trim() : '';
            const snippet = (main.innerText || '').slice(0, 800);
            return title ? `${title}\n${snippet}` : snippet;
        }

        toggleBtn.addEventListener('click', () => {
            panel.classList.toggle('d-none');
            if (!panel.classList.contains('d-none')) {
                setTimeout(() => input.focus(), 100);
            }
        });

        closeBtn.addEventListener('click', () => {
            panel.classList.add('d-none');
        });

        form.addEventListener('submit', async (e) => {
            e.preventDefault();
            const prompt = input.value.trim();
            if (!prompt) return;

            appendMessage(prompt, true);
            input.value = '';
            sendBtn.disabled = true;
            const loadingBubble = appendMessage('Мисля...', false);

            try {
                const res = await fetch('/Tests/AskAi', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({
                        prompt: prompt,
                        mode: mode,
                        context: getPageContext()
                    })
                });

                const data = await res.json().catch(() => ({}));
                loadingBubble.innerHTML = formatMarkdown(data.answer || `Грешка (${res.status}).`);
            } catch (err) {
                loadingBubble.textContent = 'Грешка при връзката със сървъра.';
            } finally {
                sendBtn.disabled = false;
                messages.scrollTop = messages.scrollHeight;
            }
        });
    });
})();
