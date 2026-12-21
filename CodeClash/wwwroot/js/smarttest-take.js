(function () {
            const form = document.getElementById('smartTestForm');
            const timeSpentInput = document.getElementById('timeSpentInput');
            const exitAttemptsInput = document.getElementById('exitAttemptsInput');
            const totalDisplay = document.getElementById('testTimerDisplay');
            const totalBadge = document.getElementById('testTimerBadge');
            const qDisplay = document.getElementById('questionTimerDisplay');
            const progressBar = document.getElementById('examProgressBar');
            const warnBanner = document.getElementById('examWarningBanner');
            const exitBadge = document.getElementById('exitAttemptsBadge');
            const warnText = document.getElementById('warnText');
            const langBtn = document.getElementById('langToggleBtn');

            const cards = Array.from(document.querySelectorAll('.question-card'));
            const totalQuestions = cards.length;
            const totalDurationSec = window.smartTestTakeConfig.totalDurationSec;
            const questionLimitSec = window.smartTestTakeConfig.questionLimitSec;
            const onePerPage = window.smartTestTakeConfig.onePerPage;
            const strictMode = window.smartTestTakeConfig.strictMode;

            let remainingTotal = totalDurationSec;
            let elapsedSeconds = 0;
            let currentIdx = 0;
            let remainingQuestion = questionLimitSec;
            let exitAttempts = 0;
            let isSubmitting = false;
            let currentLang = 'bg';

            const i18n = {
                bg: {
                    maxPts: 'Макс. точки',
                    strict: 'Стриктен режим',
                    qTimer: 'Въпрос',
                    totalTimer: 'Общо',
                    qNum: 'Въпрос',
                    pts: 'т.',
                    prev: 'Предишен',
                    next: 'Следващ въпрос',
                    submit: 'Предай теста',
                    warnTitle: 'Внимание!',
                    warnMsg: 'Засечен е опит за излизане от теста. При 3-ти опит тестът се предава автоматично.'
                },
                en: {
                    maxPts: 'Max points',
                    strict: 'Strict mode',
                    qTimer: 'Question',
                    totalTimer: 'Total',
                    qNum: 'Question',
                    pts: 'pts',
                    prev: 'Previous',
                    next: 'Next question',
                    submit: 'Submit test',
                    warnTitle: 'Warning!',
                    warnMsg: 'Exit attempt detected. On the 3rd attempt the test will be submitted automatically.'
                }
            };

            function applyLang(lang) {
                const t = i18n[lang];
                document.getElementById('lblMaxPts').textContent = t.maxPts;
                const sb = document.getElementById('lblStrictBadge');
                if (sb) sb.textContent = t.strict;
                const qt = document.getElementById('lblQTimer');
                if (qt) qt.textContent = t.qTimer;
                document.getElementById('lblTotalTimer').textContent = t.totalTimer;
                document.getElementById('warnTitle').textContent = t.warnTitle;
                warnText.textContent = t.warnMsg;
                document.querySelectorAll('.lbl-q-num').forEach(el => el.textContent = t.qNum);
                document.querySelectorAll('.lbl-pts').forEach(el => el.textContent = t.pts);
                document.querySelectorAll('.lbl-prev').forEach(el => el.textContent = t.prev);
                document.querySelectorAll('.lbl-next').forEach(el => el.textContent = t.next);
                document.querySelectorAll('.lbl-submit').forEach(el => el.textContent = t.submit);
                langBtn.textContent = lang.toUpperCase();
            }

            langBtn?.addEventListener('click', () => {
                currentLang = currentLang === 'bg' ? 'en' : 'bg';
                applyLang(currentLang);
            });

            function submitTestNow() {
                if (isSubmitting) return;
                isSubmitting = true;
                timeSpentInput.value = Math.max(1, elapsedSeconds);
                exitAttemptsInput.value = exitAttempts;
                form.submit();
            }

            form.addEventListener('submit', () => {
                isSubmitting = true;
                timeSpentInput.value = Math.max(1, elapsedSeconds);
                exitAttemptsInput.value = exitAttempts;
            });

            function formatMMSS(sec) {
                const m = Math.floor(sec / 60);
                const s = sec % 60;
                return String(m).padStart(2, '0') + ':' + String(s).padStart(2, '0');
            }

            function updateProgress() {
                if (!progressBar || totalQuestions === 0) return;
                const pct = Math.round(((currentIdx + 1) / totalQuestions) * 100);
                progressBar.style.width = pct + '%';
            }

            function showCard(index) {
                cards.forEach((c, idx) => c.classList.toggle('d-none', idx !== index));
                currentIdx = index;
                remainingQuestion = questionLimitSec;
                if (qDisplay) qDisplay.textContent = remainingQuestion;
                updateProgress();
            }

            if (onePerPage) {
                updateProgress();
                document.querySelectorAll('.btn-next').forEach(btn => {
                    btn.addEventListener('click', () => {
                        if (currentIdx < totalQuestions - 1) showCard(currentIdx + 1);
                    });
                });
                document.querySelectorAll('.btn-prev').forEach(btn => {
                    btn.addEventListener('click', () => {
                        if (currentIdx > 0) showCard(currentIdx - 1);
                    });
                });
            }

            totalDisplay.textContent = formatMMSS(remainingTotal);
            setInterval(() => {
                if (isSubmitting) return;
                elapsedSeconds++;
                remainingTotal = Math.max(0, remainingTotal - 1);
                totalDisplay.textContent = formatMMSS(remainingTotal);

                if (remainingTotal <= 60) {
                    totalBadge.className = 'badge bg-danger fs-6 px-3 py-2 font-monospace';
                }

                if (remainingTotal <= 0) {
                    submitTestNow();
                    return;
                }

                if (questionLimitSec > 0 && onePerPage) {
                    remainingQuestion = Math.max(0, remainingQuestion - 1);
                    if (qDisplay) qDisplay.textContent = remainingQuestion;
                    if (remainingQuestion <= 0) {
                        if (currentIdx < totalQuestions - 1) {
                            showCard(currentIdx + 1);
                        } else {
                            submitTestNow();
                        }
                    }
                }
            }, 1000);

            if (strictMode) {
                const overlay = document.getElementById('strictStartOverlay');
                const startBtn = document.getElementById('startFullscreenExamBtn');
                let examStarted = false;

                const enterFullscreen = () => {
                    const el = document.documentElement;
                    const req = el.requestFullscreen || el.webkitRequestFullscreen || el.msRequestFullscreen;
                    if (req && !document.fullscreenElement && !document.webkitFullscreenElement) {
                        return req.call(el).catch(() => {});
                    }
                    return Promise.resolve();
                };

                enterFullscreen().then(() => {
                    if (document.fullscreenElement || document.webkitFullscreenElement) {
                        examStarted = true;
                        overlay?.classList.add('d-none');
                    }
                });

                startBtn?.addEventListener('click', () => {
                    enterFullscreen().finally(() => {
                        examStarted = true;
                        overlay?.classList.add('d-none');
                    });
                });

                let lastPenaltyAt = 0;
                function registerExitAttempt() {
                    if (isSubmitting || !examStarted) return;
                    const now = Date.now();
                    if (now - lastPenaltyAt < 1200) return;
                    lastPenaltyAt = now;

                    exitAttempts++;
                    exitAttemptsInput.value = exitAttempts;
                    warnBanner.classList.remove('d-none');
                    warnBanner.classList.add('d-flex');
                    exitBadge.textContent = exitAttempts + ' / 3';

                    if (exitAttempts >= 3) {
                        submitTestNow();
                    }
                }

                document.addEventListener('visibilitychange', () => {
                    if (document.hidden) registerExitAttempt();
                });

                window.addEventListener('blur', () => {
                    registerExitAttempt();
                });

                document.addEventListener('fullscreenchange', () => {
                    if (!document.fullscreenElement && elapsedSeconds > 2) {
                        registerExitAttempt();
                    }
                });
            }
        })();
    
            // --- Виртуална смяна на клавиатурна подредба (EN <-> BG Фонетична по физически клавиш e.code) ---
            const codeToEn = {
                'KeyA':['a','A'],'KeyB':['b','B'],'KeyC':['c','C'],'KeyD':['d','D'],'KeyE':['e','E'],
                'KeyF':['f','F'],'KeyG':['g','G'],'KeyH':['h','H'],'KeyI':['i','I'],'KeyJ':['j','J'],
                'KeyK':['k','K'],'KeyL':['l','L'],'KeyM':['m','M'],'KeyN':['n','N'],'KeyO':['o','O'],
                'KeyP':['p','P'],'KeyQ':['q','Q'],'KeyR':['r','R'],'KeyS':['s','S'],'KeyT':['t','T'],
                'KeyU':['u','U'],'KeyV':['v','V'],'KeyW':['w','W'],'KeyX':['x','X'],'KeyY':['y','Y'],
                'KeyZ':['z','Z'],
                'BracketLeft':['[','{'],'BracketRight':[']','}'],'Backslash':['\\','|'],'Backquote':['`','~']
            };

            const codeToBg = {
                'KeyA':['а','А'],'KeyB':['б','Б'],'KeyC':['ц','Ц'],'KeyD':['д','Д'],'KeyE':['е','Е'],
                'KeyF':['ф','Ф'],'KeyG':['г','Г'],'KeyH':['х','Х'],'KeyI':['и','И'],'KeyJ':['й','Й'],
                'KeyK':['к','К'],'KeyL':['л','Л'],'KeyM':['м','М'],'KeyN':['н','Н'],'KeyO':['о','О'],
                'KeyP':['п','П'],'KeyQ':['я','Я'],'KeyR':['р','Р'],'KeyS':['с','С'],'KeyT':['т','Т'],
                'KeyU':['у','У'],'KeyV':['ж','Ж'],'KeyW':['в','В'],'KeyX':['ь','Ь'],'KeyY':['ъ','Ъ'],
                'KeyZ':['з','З'],
                'BracketLeft':['ш','Ш'],'BracketRight':['щ','Щ'],'Backslash':['ю','Ю'],'Backquote':['ч','Ч']
            };

            let inputLang = 'BG';
            const langBtn = document.getElementById('langToggleBtn') || Array.from(document.querySelectorAll('button')).find(b => b.textContent.trim() === 'BG' || b.textContent.trim() === 'EN');

            const updateLangBtn = () => {
                if (!langBtn) return;
                langBtn.textContent = inputLang;
                langBtn.title = inputLang === 'BG'
                    ? 'Въвеждане: Български (фонетична). Кликни за EN.'
                    : 'Въвеждане: English (латиница). Кликни за BG.';
            };

            if (langBtn) {
                inputLang = langBtn.textContent.trim() === 'EN' ? 'EN' : 'BG';
                updateLangBtn();
                langBtn.addEventListener('click', (e) => {
                    e.preventDefault();
                    inputLang = inputLang === 'BG' ? 'EN' : 'BG';
                    updateLangBtn();
                });
            }

            document.addEventListener('keydown', (e) => {
                if (e.ctrlKey || e.metaKey || e.altKey) return;

                const target = e.target;
                if (!target || (target.tagName !== 'TEXTAREA' && !(target.tagName === 'INPUT' && target.type === 'text'))) {
                    return;
                }

                const map = inputLang === 'BG' ? codeToBg : codeToEn;
                const pair = map[e.code];
                if (!pair) return;

                const isUpper = e.shiftKey || (e.getModifierState && e.getModifierState('CapsLock'));
                const mapped = isUpper ? pair[1] : pair[0];

                e.preventDefault();
                const start = target.selectionStart ?? target.value.length;
                const end = target.selectionEnd ?? target.value.length;
                const val = target.value;
                target.value = val.slice(0, start) + mapped + val.slice(end);
                target.selectionStart = target.selectionEnd = start + mapped.length;
                target.dispatchEvent(new Event('input', { bubbles: true }));
            });
