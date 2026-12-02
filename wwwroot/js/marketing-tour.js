// Interactive product tour and voice-over for the public landing page.
// The demo is a real state machine: visitors can click through the same screens
// the narration describes, or let the guided tour drive them.
(function () {
    "use strict";

    var root = document.querySelector("[data-tour]");
    if (!root) return;

    var reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
    var lang = root.dataset.tourLang === "en" ? "en" : "fr";
    var locale = lang === "en" ? "en-US" : "fr-FR";
    var currency = "CDF";
    var money = function (value) {
        return new Intl.NumberFormat(locale, { maximumFractionDigits: 0 }).format(value)
            .replace(/[\u202f\u00a0]/g, " ") + " " + currency;
    };

    var tabs = Array.prototype.slice.call(root.querySelectorAll("[data-tour-tab]"));
    var panels = Array.prototype.slice.call(root.querySelectorAll("[data-tour-panel]"));
    var viewport = root.querySelector("[data-tour-viewport]");
    var cursor = root.querySelector("[data-tour-cursor]");
    var startOverlay = root.querySelector("[data-tour-start]");
    var playButton = root.querySelector("[data-tour-play]");
    var playLabel = root.querySelector("[data-tour-play-label]");
    if (!playButton || !playLabel || !tabs.length || !panels.length) return;
    var voiceButton = root.querySelector("[data-tour-voice]");
    var restartButton = root.querySelector("[data-tour-restart]");
    var fullButton = root.querySelector("[data-tour-fullscreen]");
    var shell = root.querySelector("[data-tour-shell]");
    var pathLabel = root.querySelector("[data-tour-path]");
    var progress = root.querySelector("[data-tour-progress] > i");
    var count = root.querySelector("[data-tour-count]");
    var captionTitle = root.querySelector("[data-tour-caption] strong");
    var captionText = root.querySelector("[data-tour-caption] span");
    var labels = {
        play: root.dataset.tourLabelPlay || "Play",
        pause: root.dataset.tourLabelPause || "Pause",
        resume: root.dataset.tourLabelResume || "Resume",
        replay: root.dataset.tourLabelReplay || "Replay",
        item: root.dataset.tourLabelItem || "item",
        items: root.dataset.tourLabelItems || "items"
    };

    var PRODUCT = {
        riz: { price: 24000, stock: 12, threshold: 8, name: "Riz 25 kg", node: null },
        huile: { price: 22500, stock: 24, threshold: 8, name: "Huile 5 L", node: null },
        sucre: { price: 3500, stock: 36, threshold: 10, name: "Sucre 1 kg", node: null }
    };
    var state = {
        index: 0,
        cart: { riz: 2 },
        payment: "deposit",
        deposit: 18000,
        // The demo starts with the seeded basket already confirmed, so all
        // four screens tell the same story: 214 000 CDF collected, 30 000 due.
        // Kept as a separate state so manual edits don't silently resync the story.
        confirmed: true,
        settled: false,
        playing: false,
        started: false,
        completed: false,
        voice: true,
        narrating: false,
        manual: false
    };
    var speechToken = 0;
    var autoToken = 0;
    var autoTimer = 0;
    var autoDeadline = 0;
    var autoRemaining = null;
    var scriptStartedAt = 0;
    var scriptElapsed = 0;
    var audioCtx = null;
    var guideTimers = [];

    // ------------------------------------------------------------------ helpers
    function each(selector, callback) {
        root.querySelectorAll(selector).forEach(callback);
    }

    function panel(index) {
        return root.querySelector('[data-tour-panel="' + index + '"]');
    }

    function total() {
        return Object.keys(state.cart).reduce(function (sum, key) {
            return sum + PRODUCT[key].price * state.cart[key];
        }, 0);
    }

    function items() {
        return Object.keys(state.cart).reduce(function (sum, key) { return sum + state.cart[key]; }, 0);
    }

    function balance() {
        if (!state.confirmed || state.settled) return 0;
        return Math.max(0, total() - (state.payment === "full" ? total() : state.payment === "credit" ? 0 : Math.min(state.deposit, total())));
    }

    function paid() {
        if (!state.confirmed) return 0;
        if (state.settled || state.payment === "full") return total();
        return state.payment === "credit" ? 0 : Math.min(state.deposit, total());
    }

    function riceLeft() {
        return Math.max(0, PRODUCT.riz.stock - (state.cart.riz || 0));
    }

    function beep(kind) {
        if (!state.voice || reducedMotion.matches) return;
        try {
            var Ctx = window.AudioContext || window.webkitAudioContext;
            if (!Ctx) return;
            audioCtx = audioCtx || new Ctx();
            if (audioCtx.state === "suspended") audioCtx.resume();
            var now = audioCtx.currentTime;
            var notes = kind === "success" ? [523.25, 659.25, 783.99] : [440, 554.37];
            notes.forEach(function (frequency, i) {
                var oscillator = audioCtx.createOscillator();
                var gain = audioCtx.createGain();
                oscillator.type = "sine";
                oscillator.frequency.value = frequency;
                gain.gain.setValueAtTime(0.0001, now + i * 0.07);
                gain.gain.exponentialRampToValueAtTime(0.045, now + i * 0.07 + 0.018);
                gain.gain.exponentialRampToValueAtTime(0.0001, now + i * 0.07 + 0.22);
                oscillator.connect(gain);
                gain.connect(audioCtx.destination);
                oscillator.start(now + i * 0.07);
                oscillator.stop(now + i * 0.07 + 0.24);
            });
        } catch (error) { /* sound is optional */ }
    }

    // -------------------------------------------------------------- voice-over
    // Professional narration uses the best local voice the operating system
    // exposes (never a remote service). It is fully optional and pausable.
    var voices = [];
    function loadVoices() {
        if (!("speechSynthesis" in window)) return;
        voices = window.speechSynthesis.getVoices() || [];
    }
    if ("speechSynthesis" in window) {
        loadVoices();
        window.speechSynthesis.addEventListener("voiceschanged", loadVoices);
    }

    function voiceScore(voice) {
        var name = (voice.name + " " + voice.voiceURI).toLowerCase();
        var score = 0;
        if (voice.lang && voice.lang.toLowerCase().indexOf(lang) === 0) score += 10;
        if (/natural|neural|premium|enhanced|wavenet|studio|online/.test(name)) score += 8;
        if (/google|microsoft|apple|samantha|amélie|amelie|thomas|audrey|aurélie|aurelie/.test(name)) score += 4;
        if (voice.localService) score += 1;
        return score;
    }

    function speak(text, onend) {
        if (!state.voice || !("speechSynthesis" in window) || !text) {
            if (onend) window.setTimeout(onend, 40);
            return;
        }
        stopSpeech();
        loadVoices();
        var utterance = new SpeechSynthesisUtterance(text);
        utterance.lang = locale;
        utterance.rate = lang === "fr" ? 0.94 : 0.96;
        utterance.pitch = 1;
        utterance.volume = 1;
        var candidates = voices.filter(function (voice) { return voice.lang && voice.lang.toLowerCase().indexOf(lang) === 0; });
        candidates.sort(function (a, b) { return voiceScore(b) - voiceScore(a); });
        if (candidates.length) utterance.voice = candidates[0];
        var token = ++speechToken;
        state.narrating = true;
        var finished = false;
        function done() {
            if (finished || token !== speechToken) return;
            finished = true;
            state.narrating = false;
            if (onend) onend();
        }
        utterance.onend = done;
        utterance.onerror = done;
        try { window.speechSynthesis.speak(utterance); } catch (error) { done(); }
    }

    function stopSpeech() {
        speechToken++;
        state.narrating = false;
        if ("speechSynthesis" in window) {
            try { window.speechSynthesis.cancel(); } catch (error) { /* ignore */ }
        }
    }

    // --------------------------------------------------------------- renderers
    function renderCart() {
        var countLabel = items() + " " + (items() > 1 ? labels.items : labels.item);
        each("[data-tour-cart-count]", function (node) { node.textContent = countLabel; });
        each("[data-tour-total]", function (node) { node.textContent = money(total()); });
        each("[data-tour-action-total]", function (node) { node.textContent = money(total()); });
        each("[data-tour-due]", function (node) {
            if (state.settled) node.textContent = money(0);
            else node.textContent = money(state.payment === "full" ? 0 : state.payment === "credit" ? total() : Math.max(0, total() - state.deposit));
        });
        each("[data-tour-deposit-row]", function (node) { node.hidden = state.payment !== "deposit"; });
        Object.keys(PRODUCT).forEach(function (key) {
            var qty = state.cart[key] || 0;
            var line = root.querySelector('[data-tour-line="' + key + '"]');
            if (line) line.hidden = qty === 0;
            each('[data-tour-qty-value="' + key + '"]', function (node) { node.textContent = qty; });
            each('[data-tour-line-total="' + key + '"]', function (node) { node.textContent = money(PRODUCT[key].price * qty); });
            var product = root.querySelector('[data-tour-product][data-product="' + key + '"]');
            if (product) product.setAttribute("aria-pressed", String(qty > 0));
        });
    }

    function renderStock() {
        var left = riceLeft();
        each("[data-tour-stock-value]", function (node) { node.textContent = left; });
        each("[data-tour-stock-count]", function (node) { node.textContent = left + " / " + PRODUCT.riz.stock; });
        each("[data-tour-stock-out]", function (node) {
            // textContent is already numeric in the fixture; keep the minus sign
            // but avoid duplicating it if the node carries a nested label.
            var soldRiz = state.cart.riz || 0;
            node.textContent = "−" + soldRiz;
        });
        each("[data-tour-gauge]", function (node) {
            node.style.width = Math.max(4, Math.min(100, (left / PRODUCT.riz.stock) * 100)) + "%";
            node.classList.toggle("is-low", left <= PRODUCT.riz.threshold);
        });
        var productStock = root.querySelector('[data-tour-product][data-product="riz"] .pro-pos-stock');
        if (productStock) {
            productStock.textContent = left + (lang === "fr" ? " en stock" : " in stock");
            productStock.classList.toggle("is-low", left <= PRODUCT.riz.threshold);
        }
        // Stock reflects the basket immediately; only confirming the sale
        // propagates it to the receivable and the dashboard.
    }

    function renderDebt() {
        var amountPaid = paid();
        var due = balance();
        each("[data-tour-debt-paid]", function (node) { node.textContent = money(amountPaid); });
        each("[data-tour-debt-due]", function (node) { node.textContent = money(due); });
        each("[data-tour-debt-status]", function (node) {
            node.textContent = due === 0 && state.confirmed ? (lang === "fr" ? "Soldée" : "Settled") : (lang === "fr" ? "Solde ouvert" : "Open balance");
        });
        var eventTitle = root.querySelector("[data-tour-debt-event-title]");
        var eventNote = root.querySelector("[data-tour-debt-event-note]");
        var eventAmount = root.querySelector("[data-tour-debt-event-amount]");
        if (eventTitle) eventTitle.textContent = due === 0 && state.confirmed ? (lang === "fr" ? "Solde réglé" : "Balance paid") : (lang === "fr" ? "Solde à encaisser" : "Balance to collect");
        if (eventNote) eventNote.textContent = due === 0 && state.confirmed ? (lang === "fr" ? "Aujourd’hui · Espèces" : "Today · Cash") : (lang === "fr" ? "Échéance : à réception" : "Due: on receipt");
        if (eventAmount) eventAmount.textContent = money(due === 0 && state.confirmed ? total() : due);
        each("[data-tour-debt-success]", function (node) { node.hidden = !(state.settled || (state.payment === "full" && state.confirmed)); });
        each('[data-tour-action="2"] [data-tour-action-label]', function (node) {
            node.textContent = due === 0 && state.confirmed ? (lang === "fr" ? "Voir le tableau de bord" : "Open the dashboard") : (lang === "fr" ? "Encaisser " : "Collect ") + money(due);
        });
        // Baseline: 214 000 CDF already collected, 30 000 CDF still due.
        // Confirming the basket replaces the seeded sale's contribution.
        each("[data-tour-report-sales]", function (node) {
            // The day's seeded sales (196 000 CDF) plus this basket.
            node.textContent = money(state.confirmed ? 196000 + total() : 196000);
        });
        each("[data-tour-report-collected]", function (node) {
            // 196 000 CDF baseline + the amount actually received on this sale.
            // money() already formats the currency: keep a single CDF suffix.
            node.textContent = money(state.confirmed ? 196000 + paid() : 196000);
        });
        each("[data-tour-report-due]", function (node) {
            node.textContent = money(state.confirmed ? due : 30000);
        });
        each("[data-tour-report-note]", function (node) {
            node.textContent = state.settled ? (lang === "fr" ? "3 règlements" : "3 payments") : (lang === "fr" ? "2 règlements" : "2 payments");
        });
        each("[data-tour-report-due-note]", function (node) {
            node.textContent = due === 0 && state.confirmed ? (lang === "fr" ? "Tout est à jour" : "All up to date") : (lang === "fr" ? "1 client" : "1 customer");
        });
    }

    function render() {
        renderCart();
        renderStock();
        renderDebt();
        each("[data-tour-pay]", function (button) {
            var active = button.dataset.tourPay === state.payment;
            button.classList.toggle("is-active", active);
            button.setAttribute("aria-pressed", String(active));
        });
    }

    function setCaption(index) {
        var target = panel(index);
        if (!target) return;
        var tab = tabs[index];
        var title = tab ? tab.querySelector("strong") : null;
        var text = tab ? tab.querySelector("small") : null;
        captionTitle.textContent = title ? title.textContent : "";
        captionText.textContent = text ? text.textContent : "";
    }

    function goTo(index, options) {
        options = options || {};
        var next = Math.max(0, Math.min(tabs.length - 1, index));
        state.index = next;
        root.dataset.tourStep = String(next);
        tabs.forEach(function (tab, i) {
            var active = i === next;
            tab.classList.toggle("is-active", active);
            tab.setAttribute("aria-selected", String(active));
            tab.tabIndex = active ? 0 : -1;
            tab.classList.toggle("is-complete", i < next || (state.completed && i === next));
        });
        panels.forEach(function (item, i) {
            var active = i === next;
            item.classList.toggle("is-active", active);
            item.hidden = !active;
        });
        if (pathLabel) pathLabel.textContent = panel(next).dataset.tourPath || "";
        if (count) count.textContent = String(next + 1).padStart(2, "0") + " / " + String(tabs.length).padStart(2, "0");
        if (progress) progress.style.transform = "scaleX(" + ((next + (state.playing ? 0.35 : 0)) / tabs.length) + ")";
        setCaption(next);
        render();
        stopGuide();
    }

    // ------------------------------------------------------- guided automation
    function moveCursorTo(target, duration, done) {
        if (!cursor || reducedMotion.matches || !target) {
            if (done) window.setTimeout(done, 80);
            return;
        }
        var view = viewport.getBoundingClientRect();
        var box = target.getBoundingClientRect();
        var x = box.left - view.left + box.width / 2;
        var y = box.top - view.top + box.height / 2;
        cursor.classList.add("is-visible");
        cursor.style.transitionDuration = duration + "ms";
        cursor.style.transform = "translate3d(" + x + "px," + y + "px,0)";
        var timer = window.setTimeout(function () { if (done) done(); }, duration + 30);
        guideTimers.push(timer);
    }

    function later(callback, delay) {
        var timer = window.setTimeout(function () {
            if (!state.playing && !state.manual) return;
            callback();
        }, delay);
        guideTimers.push(timer);
        return timer;
    }

    function stopGuide() {
        guideTimers.forEach(function (timer) { window.clearTimeout(timer); });
        guideTimers = [];
        if (cursor) cursor.classList.remove("is-visible", "is-pressing");
    }

    function press(target, callback) {
        moveCursorTo(target, 720, function () {
            if (cursor) cursor.classList.add("is-pressing");
            later(function () {
                if (cursor) cursor.classList.remove("is-pressing");
                if (target) target.classList.add("is-tour-pressed");
                later(function () { if (target) target.classList.remove("is-tour-pressed"); }, 260);
                beep("tap");
                if (callback) callback();
            }, 240);
        });
    }

    function narrateStep(index, callback) {
        var target = panel(index);
        var text = target ? target.dataset.tourNarration : "";
        if (!text) {
            if (callback) callback();
            return;
        }
        speak(text, function () { if (callback) callback(); });
    }

    function scriptFor(index, elapsed) {
        elapsed = elapsed || 0;
        function scriptAt(delay, callback) {
            // After a pause, replay only the actions that are still ahead.
            if (elapsed >= delay) return;
            later(callback, delay - elapsed);
        }
        if (index === 0) {
            scriptAt(2400, function () {
                var product = root.querySelector('[data-tour-product][data-product="riz"]');
                press(product, function () {
                    if (!state.cart.riz) state.cart.riz = 2;
                    render();
                });
            });
            scriptAt(4400, function () {
                var pay = root.querySelector('[data-tour-pay="deposit"]');
                press(pay, function () { state.payment = "deposit"; state.confirmed = true; render(); });
            });
            scriptAt(6500, function () {
                var action = root.querySelector('[data-tour-action="0"]');
                press(action, function () { state.confirmed = true; render(); });
            });
        } else if (index === 1) {
            scriptAt(1800, function () {
                var card = root.querySelector(".pro-stock-card");
                moveCursorTo(card, 900, function () {
                    each("[data-tour-gauge]", function (node) { node.classList.add("is-pulsing"); });
                });
            });
            scriptAt(4800, function () {
                var action = root.querySelector('[data-tour-action="1"]');
                press(action, function () { render(); });
            });
        } else if (index === 2) {
            scriptAt(3600, function () {
                var action = root.querySelector('[data-tour-action="2"]');
                press(action, function () { state.settled = true; state.confirmed = true; render(); beep("success"); });
            });
        } else if (index === 3) {
            scriptAt(1500, function () {
                var chart = root.querySelector(".pro-report-chart");
                moveCursorTo(chart, 1000, function () { if (cursor) cursor.classList.remove("is-visible"); });
            });
        }
    }

    function stepDelay(index) {
        return index === 0 ? 8200 : 6200;
    }

    function stepCeiling(index) {
        return index === 0 ? 16500 : 13500;
    }

    function advanceToNext(index, stepToken) {
        if (stepToken !== autoToken || !state.playing || state.index !== index) return;
        if (index < tabs.length - 1) {
            goTo(index + 1);
            narrateAndAdvance(index + 1);
        } else {
            finishTour();
        }
    }

    function armStepTimer(index, stepToken, wait) {
        window.clearTimeout(autoTimer);
        autoRemaining = wait;
        autoDeadline = Date.now() + wait;
        autoTimer = window.setTimeout(function () { advanceToNext(index, stepToken); }, wait);
    }

    function narrateAndAdvance(index) {
        // One source of truth per step: a minimum readable duration, an
        // optional narration callback and a hard ceiling. Stopping the voice
        // or muting it always leaves the timed progression in charge.
        var minDelay = stepDelay(index);
        var ceiling = stepCeiling(index);
        var started = Date.now();
        var stepToken = ++autoToken;
        window.clearTimeout(autoTimer);
        scriptElapsed = 0;
        scriptStartedAt = started;
        scriptFor(index, 0);
        if (state.voice && "speechSynthesis" in window) {
            // The ceiling only protects against a voice engine that never
            // calls onend; it is not the expected duration of the step.
            armStepTimer(index, stepToken, ceiling);
            narrateStep(index, function () {
                if (stepToken !== autoToken) return;
                var elapsed = Date.now() - started;
                armStepTimer(index, stepToken, Math.max(0, minDelay - elapsed));
            });
        } else {
            armStepTimer(index, stepToken, minDelay);
        }
    }

    function narrateOnly(index) {
        if (state.voice && "speechSynthesis" in window) narrateStep(index);
    }

    function startTour() {
        state.started = true;
        state.playing = true;
        state.completed = false;
        state.manual = false;
        root.dataset.tourState = "playing";
        if (startOverlay) startOverlay.hidden = true;
        playButton.setAttribute("aria-pressed", "true");
        playLabel.textContent = labels.pause;
        goTo(0);
        narrateAndAdvance(0);
    }

    function pauseTour() {
        if (!state.playing) return;
        var now = Date.now();
        state.playing = false;
        root.dataset.tourState = "paused";
        window.clearTimeout(autoTimer);
        autoToken++;
        // Keep the real remaining time of the current step, not the safety
        // ceiling that was armed while waiting for the voice engine.
        if (autoDeadline) autoRemaining = Math.max(0, autoDeadline - now);
        if (scriptStartedAt) scriptElapsed += now - scriptStartedAt;
        scriptStartedAt = 0;
        stopGuide();
        stopSpeech();
        playButton.setAttribute("aria-pressed", "false");
        playLabel.textContent = state.started ? labels.resume : labels.play;
    }

    function resumeTour() {
        state.playing = true;
        state.manual = false;
        root.dataset.tourState = "playing";
        playButton.setAttribute("aria-pressed", "true");
        playLabel.textContent = labels.pause;
        var index = state.index;
        goTo(index);
        var wait = autoRemaining === null ? stepDelay(index) : Math.max(0, autoRemaining);
        var stepToken = ++autoToken;
        armStepTimer(index, stepToken, wait);
        scriptStartedAt = Date.now();
        scriptFor(index, scriptElapsed);
    }

    function finishTour() {
        state.playing = false;
        state.completed = true;
        root.dataset.tourState = "complete";
        autoToken++;
        window.clearTimeout(autoTimer);
        stopGuide();
        playButton.setAttribute("aria-pressed", "false");
        playLabel.textContent = labels.replay;
        tabs.forEach(function (tab) { tab.classList.add("is-complete"); });
        if (progress) progress.style.transform = "scaleX(1)";
    }

    function restartTour() {
        window.clearTimeout(autoTimer);
        autoToken++;
        stopGuide();
        stopSpeech();
        state.cart = { riz: 2 };
        state.payment = "deposit";
        state.confirmed = true;
        state.settled = false;
        state.completed = false;
        state.manual = true;
        goTo(0);
        state.manual = false;
        startTour();
    }

    // ------------------------------------------------------------------ events
    playButton.addEventListener("click", function () {
        if (state.playing) pauseTour();
        else if (state.completed) restartTour();
        else if (state.started) resumeTour();
        else startTour();
    });

    if (startOverlay) startOverlay.addEventListener("click", startTour);

    if (voiceButton) {
        voiceButton.addEventListener("click", function () {
            state.voice = !state.voice;
            voiceButton.setAttribute("aria-pressed", String(state.voice));
            if (!state.voice) {
                // Muting the voice must hand control back to the timed
                // fallback instead of leaving the step waiting for a callback
                // that will never fire.
                stopSpeech();
                if (state.playing) {
                    var muteToken = ++autoToken;
                    armStepTimer(state.index, muteToken, 900);
                }
            } else if (state.playing) {
                goTo(state.index);
                narrateAndAdvance(state.index);
            } else {
                narrateOnly(state.index);
            }
        });
    }

    if (restartButton) restartButton.addEventListener("click", restartTour);

    if (fullButton && shell) {
        fullButton.addEventListener("click", function () {
            if (document.fullscreenElement) {
                if (document.exitFullscreen) document.exitFullscreen();
            } else if (shell.requestFullscreen) {
                shell.requestFullscreen().catch(function () { /* optional */ });
            }
        });
    }

    tabs.forEach(function (tab, index) {
        tab.addEventListener("click", function () {
            state.manual = true;
            state.started = true;
            state.completed = false;
            if (state.playing) pauseTour();
            goTo(index);
            autoRemaining = stepDelay(index);
            autoDeadline = 0;
            scriptElapsed = 0;
            scriptStartedAt = 0;
            narrateOnly(index);
            state.manual = false;
        });
        tab.addEventListener("keydown", function (event) {
            var next = null;
            if (event.key === "ArrowRight" || event.key === "ArrowDown") next = (index + 1) % tabs.length;
            if (event.key === "ArrowLeft" || event.key === "ArrowUp") next = (index - 1 + tabs.length) % tabs.length;
            if (event.key === "Home") next = 0;
            if (event.key === "End") next = tabs.length - 1;
            if (next === null) return;
            event.preventDefault();
            tabs[next].focus();
            tabs[next].click();
        });
    });

    each("[data-tour-product]", function (button) {
        button.addEventListener("click", function () {
            state.manual = true;
            var key = button.dataset.product;
            state.cart[key] = (state.cart[key] || 0) + 1;
            state.settled = false;
            state.confirmed = true;
            render();
            beep("tap");
            state.manual = false;
        });
    });

    each("[data-tour-qty]", function (button) {
        button.addEventListener("click", function () {
            state.manual = true;
            var key = button.dataset.tourQty;
            var delta = Number(button.dataset.tourDelta);
            state.cart[key] = Math.max(0, (state.cart[key] || 0) + delta);
            if (state.cart[key] === 0) delete state.cart[key];
            state.settled = false;
            state.confirmed = true;
            render();
            state.manual = false;
        });
    });

    each("[data-tour-pay]", function (button) {
        button.addEventListener("click", function () {
            state.manual = true;
            state.payment = button.dataset.tourPay;
            state.confirmed = true;
            state.settled = false;
            render();
            beep("tap");
            state.manual = false;
        });
    });

    each("[data-tour-action]", function (button) {
        button.addEventListener("click", function () {
            var index = Number(button.dataset.tourAction);
            if (index === 0) { state.confirmed = true; state.settled = false; beep("success"); }
            if (index === 1) { beep("tap"); }
            if (index === 2) {
                if (balance() > 0) { state.settled = true; beep("success"); }
                else beep("tap");
            }
            render();
            var next = Math.min(tabs.length - 1, index + 1);
            state.started = true;
            if (state.playing) pauseTour();
            goTo(next);
            autoRemaining = stepDelay(next);
            autoDeadline = 0;
            scriptElapsed = 0;
            scriptStartedAt = 0;
            narrateOnly(next);
        });
    });

    // The action on step 01 also reacts to the current balance in the label.
    function observeState() {
        render();
    }

    // Pause when the demo leaves the viewport or the tab is hidden.
    function pauseForVisibility() {
        if (!state.playing) return;
        if (document.hidden) pauseTour();
    }
    document.addEventListener("visibilitychange", pauseForVisibility);
    if ("IntersectionObserver" in window) {
        new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting && state.playing) pauseTour();
            });
        }, { threshold: 0.12 }).observe(root);
    }

    // The timeline reflects the chapter: one quarter per screen.
    var progressObserver = new MutationObserver(function () {
        if (!progress || state.completed) return;
        progress.style.transform = "scaleX(" + ((state.index + (state.playing ? 0.35 : 0)) / tabs.length) + ")";
    });
    progressObserver.observe(root, { attributes: true, attributeFilter: ["data-tour-step", "data-tour-state"] });

    render();
    observeState();
    goTo(0);
})();
