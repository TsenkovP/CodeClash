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

        if (insertBtn && typeof window.addQuestionCard === 'function') {
            insertBtn.classList.remove('d-none');
        }

        function escapeHtml(text) {
            return String(text ?? '')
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

        function normalizeKeys(obj) {
            const normalized = {};
            if (!obj || typeof obj !== 'object') return normalized;
            for (const [k, v] of Object.entries(obj)) {
                normalized[k.toLowerCase().replace(/[^a-z0-9]/g, '')] = v;
            }
            return normalized;
        }

        function extractText(val) {
            if (val === undefined || val === null) return '';
            if (typeof val === 'string' || typeof val === 'number' || typeof val === 'boolean') {
                return String(val);
            }
            if (typeof val === 'object') {
                const o = normalizeKeys(val);
                return String(
                    o.text ?? o.value ?? o.label ?? o.option ?? o.answer ?? o.content ?? o.title ?? o.name ?? ''
                );
            }
            return '';
        }

        function fillQuestionCard(rawQ) {
            const q = normalizeKeys(rawQ);
            const rawType = String(q.type || 'SingleChoice').toLowerCase();
            const qType = rawType.includes('open') ? 'OpenAnswer' : 'SingleChoice';

            window.addQuestionCard(qType);

            const cards = document.querySelectorAll('.create-q-card');
            const card = cards[cards.length - 1];
            if (!card) return false;

            const text = extractText(
                q.text ?? q.question ?? q.questiontext ?? q.prompt ?? q.title ??
                q.statement ?? q.body ?? q.content ?? q.description ?? q.task
            );
            const points = Number(q.points) || 5;

            setField(card, 'Text', text);
            setField(card, 'Points', points);

            if (qType === 'SingleChoice') {
                const opts = Array.isArray(q.options) ? q.options : [];
                setField(card, 'OptionA', extractText(q.optiona ?? q.a ?? opts[0]));
                setField(card, 'OptionB', extractText(q.optionb ?? q.b ?? opts[1]));
                setField(card, 'OptionC', extractText(q.optionc ?? q.c ?? opts[2]));
                setField(card, 'OptionD', extractText(q.optiond ?? q.d ?? opts[3]));

                let correctIdx = q.correctoptionindex ?? q.correctindex ?? q.correct;
                if (correctIdx === undefined && opts.length > 0) {
                    const foundIdx = opts.findIndex(opt => {
                        if (!opt || typeof opt !== 'object') return false;
                        const o = normalizeKeys(opt);
                        return o.iscorrect === true || o.correct === true;
                    });
                    correctIdx = foundIdx !== -1 ? foundIdx : 0;
                }
                setField(card, 'CorrectOptionIndex', String(correctIdx ?? 0));
                setField(card, 'Explanation', extractText(q.explanation ?? q.rationale ?? q.note));
            } else {
                setField(card, 'ExpectedOpenAnswer', extractText(q.expectedopenanswer ?? q.expectedanswer ?? q.answer));
            }

            card.scrollIntoView({ behavior: 'smooth', block: 'center' });
            return text || `(липсва условие; ключове: ${Object.keys(rawQ || {}).join(', ')})`;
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
                            prompt: `${topic} (ако не е посочен брой, създай 1 качествен тестов въпрос)`,
                            mode: 'teacher-question',
                            context: getPageContext()
                        })
                    });

                    const data = await res.json().catch(() => ({}));
                    const rawAnswer = (data.answer || '').trim();
                    const firstBracket = rawAnswer.indexOf('[');
                    const lastBracket = rawAnswer.lastIndexOf(']');
                    const firstBrace = rawAnswer.indexOf('{');
                    const lastBrace = rawAnswer.lastIndexOf('}');

                    let jsonText = '';
                    if (firstBracket !== -1 && lastBracket > firstBracket && (firstBrace === -1 || firstBracket < firstBrace)) {
                        jsonText = rawAnswer.slice(firstBracket, lastBracket + 1);
                    } else if (firstBrace !== -1 && lastBrace > firstBrace) {
                        jsonText = rawAnswer.slice(firstBrace, lastBrace + 1);
                    } else {
                        loadingBubble.textContent = rawAnswer || 'Празен отговор от AI.';
                        return;
                    }

                    const parsed = JSON.parse(jsonText);
                    const questions = Array.isArray(parsed) ? parsed : [parsed];
                    const insertedList = [];

                    for (const q of questions) {
                        const resText = fillQuestionCard(q);
                        if (resText) insertedList.push(resText);
                    }

                    if (insertedList.length === 1) {
                        loadingBubble.innerHTML = formatMarkdown(`✅ Вмъкнах нов въпрос: **${insertedList[0]}**`);
                    } else if (insertedList.length > 1) {
                        loadingBubble.innerHTML = formatMarkdown(`✅ Вмъкнах **${insertedList.length}** нови въпроса.`);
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
