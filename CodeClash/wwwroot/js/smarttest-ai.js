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
        const insertBtn = document.getElementById('aiInsertQuestionBtn');

        // Показваме бутона за вмъкване само на страници с редактора (Create / Edit)
        if (insertBtn && typeof window.addQuestionCard === 'function') {
            insertBtn.classList.remove('d-none');
        }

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
            safe = safe.replace(/`([^`]+)`/g, '<code class="px-1 rounded bg-light border text-dark">$1</code>');
            safe = safe.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');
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

        function setField(card, suffix, value) {
            if (value === undefined || value === null) return;
            const el = card.querySelector(`[name$=".${suffix}"]`);
            if (el) el.value = value;
        }

        function fillQuestionCard(q) {
            const qType = q.type === 'OpenAnswer' ? 'OpenAnswer' : 'SingleChoice';
            window.addQuestionCard(qType);

            const cards = document.querySelectorAll('.create-q-card');
            const card = cards[cards.length - 1];
            if (!card) return false;

            setField(card, 'Text', q.text || '');
            setField(card, 'Points', q.points || 5);

            if (qType === 'SingleChoice') {
                setField(card, 'OptionA', q.optionA || '');
                setField(card, 'OptionB', q.optionB || '');
                setField(card, 'OptionC', q.optionC || '');
                setField(card, 'OptionD', q.optionD || '');
                setField(card, 'CorrectOptionIndex', String(q.correctOptionIndex ?? 0));
                setField(card, 'Explanation', q.explanation || '');
            } else {
                setField(card, 'ExpectedOpenAnswer', q.expectedOpenAnswer || '');
            }

            card.scrollIntoView({ behavior: 'smooth', block: 'center' });
            return true;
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
            if (insertBtn) insertBtn.disabled = true;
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
                if (insertBtn) insertBtn.disabled = false;
                messages.scrollTop = messages.scrollHeight;
            }
        });

        if (insertBtn) {
            insertBtn.addEventListener('click', async () => {
                const topic = input.value.trim() || 'цикли в C#';
                appendMessage(`Генерирай и вмъкни въпрос: ${topic}`, true);
                input.value = '';
                sendBtn.disabled = true;
                insertBtn.disabled = true;
                const loadingBubble = appendMessage('Генерирам въпрос...', false);

                try {
                    const res = await fetch('/Tests/AskAi', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify({
                            prompt: `Създай 1 качествен тестов въпрос на тема: ${topic}`,
                            mode: 'teacher-question',
                            context: getPageContext()
                        })
                    });

                    const data = await res.json().catch(() => ({}));
                    const rawAnswer = (data.answer || '').trim();
                    const firstBrace = rawAnswer.indexOf('{');
                    const lastBrace = rawAnswer.lastIndexOf('}');
                    const jsonText = (firstBrace !== -1 && lastBrace > firstBrace)
                        ? rawAnswer.slice(firstBrace, lastBrace + 1)
                        : rawAnswer;

                    if (firstBrace === -1 || lastBrace === -1) {
                        loadingBubble.textContent = rawAnswer || 'Празен отговор от AI.';
                        return;
                    }

                    const q = JSON.parse(jsonText);
                    if (fillQuestionCard(q)) {
                        loadingBubble.innerHTML = formatMarkdown(`✅ Вмъкнах нов въпрос: **${q.text}**`);
                    } else {
                        loadingBubble.textContent = 'Не успях да намеря новата карта за въпрос.';
                    }
                } catch (err) {
                    loadingBubble.textContent = 'Не успях да разчета JSON отговора от AI. Опитай отново.';
                } finally {
                    sendBtn.disabled = false;
                    insertBtn.disabled = false;
                    messages.scrollTop = messages.scrollHeight;
                }
            });
        }
    });
})();
