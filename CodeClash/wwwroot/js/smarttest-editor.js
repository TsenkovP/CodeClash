(function () {
    function reindexQuestions() {
        const container = document.getElementById('questionsContainer');
        if (!container) return;
        const cards = container.querySelectorAll('.create-q-card');
        cards.forEach((card, idx) => {
            card.querySelectorAll('[name^="Questions["]').forEach(el => {
                el.name = el.name.replace(/Questions\[\d+\]/, `Questions[${idx}]`);
            });
            const badge = card.querySelector('.badge');
            if (badge && badge.textContent.includes('Въпрос #')) {
                badge.textContent = badge.textContent.replace(/Въпрос #\d+/, `Въпрос #${idx + 1}`);
            }
        });
        if (typeof window.qIndex !== 'undefined') {
            window.qIndex = cards.length;
        }
    }

    function attachRemoveButton(card) {
        if (card.querySelector('.btn-remove-question')) return;
        const rightGroup = card.querySelector('.d-flex.justify-content-between .d-flex.align-items-center.gap-2')
            || card.querySelector('.d-flex.justify-content-between');
        if (!rightGroup) return;

        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'btn btn-sm btn-outline-danger btn-remove-question';
        btn.textContent = 'Премахни';
        btn.title = 'Изтрий този въпрос';
        btn.addEventListener('click', () => {
            card.remove();
            reindexQuestions();
        });
        rightGroup.appendChild(btn);
    }

    function focusNewQuestion(card) {
        card.scrollIntoView({ behavior: 'smooth', block: 'center' });
        card.classList.add('border', 'border-primary', 'shadow');

        const firstInput = card.querySelector('textarea, input[type="text"]');
        if (firstInput) {
            setTimeout(() => firstInput.focus({ preventScroll: true }), 350);
        }

        setTimeout(() => {
            card.classList.remove('border', 'border-primary', 'shadow');
        }, 1800);
    }

    document.addEventListener('DOMContentLoaded', () => {
        const container = document.getElementById('questionsContainer');
        if (!container) return;

        container.querySelectorAll('.create-q-card').forEach(attachRemoveButton);

        const observer = new MutationObserver(mutations => {
            mutations.forEach(m => {
                m.addedNodes.forEach(node => {
                    if (node.nodeType === 1 && node.classList.contains('create-q-card')) {
                        attachRemoveButton(node);
                        focusNewQuestion(node);
                    }
                });
            });
        });
        observer.observe(container, { childList: true });

        const form = container.closest('form');
        if (form) {
            form.addEventListener('submit', reindexQuestions);
        }
    });

    window.reindexQuestions = reindexQuestions;
})();
