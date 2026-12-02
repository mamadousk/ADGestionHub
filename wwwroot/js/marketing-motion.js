// The public landing page stays fully readable until these enhancements are ready.
(function () {
    "use strict";

    const page = document.querySelector(".marketing-page");
    if (!page) return;

    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
    const canObserve = "IntersectionObserver" in window;

    function onMotionPreferenceChange(callback) {
        if (reducedMotion.addEventListener) reducedMotion.addEventListener("change", callback);
        else reducedMotion.addListener(callback);
    }

    function initDevices() {
        const scene = page.querySelector(".marketing-device-scene");
        const toggle = scene && scene.querySelector("[data-scene-motion-toggle]");
        if (!toggle) return;

        let userPaused = false;
        let inView = !canObserve;
        function update() {
            scene.classList.toggle("has-motion", !reducedMotion.matches);
            scene.classList.toggle("is-motion-paused", userPaused || !inView || document.hidden);
            toggle.hidden = reducedMotion.matches;
            toggle.setAttribute("aria-pressed", String(userPaused));
        }

        toggle.addEventListener("click", function () {
            userPaused = !userPaused;
            update();
        });
        document.addEventListener("visibilitychange", update);
        onMotionPreferenceChange(update);
        if (canObserve) {
            const observer = new IntersectionObserver(function (entries) {
                inView = entries[entries.length - 1].isIntersecting;
                update();
            });
            observer.observe(scene);
        }
        update();
    }

    function initEntrances() {
        if (!canObserve) return;
        const targets = document.querySelectorAll(
            ".public-topbar .public-nav, .marketing-page [data-landing-reveal], " +
            ".marketing-page [data-landing-stagger] > *, .marketing-page [data-landing-draw], .public-footer .row > div"
        );
        // Start just before the viewport edge. Only the items entering together share a stagger.
        const observer = new IntersectionObserver(function (entries) {
            let delay = 0;
            for (const entry of entries) {
                if (!entry.isIntersecting) continue;
                const target = entry.target;
                observer.unobserve(target);
                if (reducedMotion.matches || target.contains(document.activeElement)) continue;
                target.style.setProperty("--landing-delay", delay + "ms");
                target.classList.add("is-landing-entering");
                if (!target.hasAttribute("data-landing-draw")) delay = Math.min(delay + 65, 260);
            }
        }, { rootMargin: "0px 0px 28px 0px" });
        targets.forEach(function (target) { observer.observe(target); });

        function finish(event) {
            if (event.animationName !== "marketing-enter" && event.animationName !== "marketing-trace-draw") return;
            event.target.classList.remove("is-landing-entering");
            event.target.style.removeProperty("--landing-delay");
        }
        document.addEventListener("animationend", finish);
        document.addEventListener("animationcancel", finish);
    }

    function initReadingProgress() {
        const progress = document.querySelector(".marketing-reading-progress");
        const scrolling = document.scrollingElement;
        if (!progress || !scrolling) return;
        let pending = 0;

        function update() {
            if (pending || reducedMotion.matches) return;
            pending = requestAnimationFrame(function () {
                pending = 0;
                const range = scrolling.scrollHeight - scrolling.clientHeight;
                const ratio = range > 0 ? Math.min(1, Math.max(0, scrolling.scrollTop / range)) : 0;
                progress.style.setProperty("--landing-progress", String(ratio));
            });
        }
        function sync() {
            progress.hidden = reducedMotion.matches;
            update();
        }
        window.addEventListener("scroll", update, { passive: true });
        window.addEventListener("resize", update);
        if ("ResizeObserver" in window) new ResizeObserver(update).observe(document.body);
        onMotionPreferenceChange(sync);
        sync();
    }

    // The hero verb rotates: one word changes, the promise stays readable.
    function initHeroRotator() {
        const target = page.querySelector("[data-hero-rotator]");
        if (!target || reducedMotion.matches) return;
        const words = (target.dataset.heroWords || "").split("|").filter(Boolean);
        if (words.length < 2) return;
        let index = 0;
        let timer = 0;
        let swapTimer = 0;
        let enterTimer = 0;

        function swap() {
            if (reducedMotion.matches) return;
            index = (index + 1) % words.length;
            target.classList.add("is-leaving");
            swapTimer = window.setTimeout(function () {
                target.textContent = words[index];
                target.classList.remove("is-leaving");
                target.classList.add("is-entering");
                enterTimer = window.setTimeout(function () { target.classList.remove("is-entering"); }, 380);
            }, 260);
        }

        function start() {
            if (timer || reducedMotion.matches) return;
            timer = window.setInterval(swap, 3400);
        }
        function stop() {
            window.clearInterval(timer);
            window.clearTimeout(swapTimer);
            window.clearTimeout(enterTimer);
            timer = 0;
            swapTimer = 0;
            enterTimer = 0;
            target.classList.remove("is-leaving", "is-entering");
        }

        // Pause while the tab is hidden or the hero is off screen.
        document.addEventListener("visibilitychange", function () { document.hidden ? stop() : (!timer && start()); });
        if ("IntersectionObserver" in window) {
            new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) { entry.isIntersecting ? (!timer && start()) : stop(); });
            }, { threshold: 0.2 }).observe(target);
        } else {
            start();
        }
        onMotionPreferenceChange(function () {
            if (reducedMotion.matches) { stop(); target.textContent = words[0]; }
            else if (!timer) start();
        });
    }

    // The tour film: play/pause button, and pause when it leaves the screen.
    function initFilm() {
        const video = page.querySelector("#demo-video");
        if (!video) return;
        const button = page.querySelector("[data-film-toggle]");
        const label = page.querySelector("[data-film-label]");
        const play = function () {
            const started = video.play();
            if (started && started.catch) started.catch(function () { /* autoplay may be blocked */ });
        };
        const sync = function (playing) {
            video.classList.toggle("is-playing", playing);
            if (button) button.setAttribute("aria-pressed", String(playing));
            if (label) label.textContent = playing ? label.dataset.pause : label.dataset.play;
        };
        if (label) {
            label.dataset.play = label.textContent;
            label.dataset.pause = label.getAttribute("data-pause-label") || label.textContent;
        }
        if (button) {
            button.addEventListener("click", function () { video.paused ? play() : video.pause(); });
        }
        page.querySelectorAll("[data-film-seek]").forEach(function (chapter) {
            chapter.addEventListener("click", function () {
                const time = Number(chapter.dataset.filmSeek);
                if (!Number.isFinite(time) || time < 0) return;
                video.currentTime = time;
                video.scrollIntoView({ behavior: reducedMotion.matches ? "instant" : "smooth", block: "center" });
                video.focus({ preventScroll: true });
            });
        });
        video.addEventListener("play", function () { sync(true); });
        video.addEventListener("pause", function () { sync(false); });
        if ("IntersectionObserver" in window) {
            new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (!entry.isIntersecting && !video.paused) video.pause();
                });
            }, { threshold: 0.15 }).observe(video);
        }
    }

    initDevices();
    initEntrances();
    initReadingProgress();
    initHeroRotator();
    initFilm();
})();

// Monthly / yearly billing switch. Both prices are rendered server-side, so this
// only toggles visibility and works on the landing page and in the app.
(function () {
    "use strict";
    const groups = document.querySelectorAll("[data-billing-option]");
    if (!groups.length) return;
    const options = Array.from(groups);
    const prices = document.querySelectorAll("[data-price-for]");

    function show(period) {
        options.forEach(function (option) {
            const active = option.dataset.billingOption === period;
            option.classList.toggle("is-active", active);
            option.setAttribute("aria-pressed", String(active));
        });
        prices.forEach(function (price) {
            price.hidden = !price.dataset.priceFor.split(" ").includes(period);
        });
    }

    options.forEach(function (option) {
        option.addEventListener("click", function () { show(option.dataset.billingOption); });
    });
    show("monthly");
})();
