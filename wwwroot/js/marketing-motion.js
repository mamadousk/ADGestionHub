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

    // The public hero is static (no animated decoration); this hook is kept
    // as a no-op so the landing page remains readable without enhancements.
    function initDevices() {
        const scene = page.querySelector(".pub-device-scene");
        const toggle = scene && scene.querySelector("[data-scene-motion-toggle]");
        if (!toggle) return;
    }

    function initEntrances() {
        if (!canObserve) return;
        const targets = document.querySelectorAll(
            ".pub-header .pub-header-inner, .marketing-page [data-landing-reveal], " +
            ".marketing-page [data-landing-stagger] > *, .pub-footer .pub-footer-col"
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

    initDevices();
    initEntrances();
    initReadingProgress();
})();
