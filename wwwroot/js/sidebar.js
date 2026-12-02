// Sidebar runs independently of the other page interactions.
(function () {
    "use strict";
    function initSidebar() {
        var sidebar = document.getElementById("appSidebar");
        var toggle = document.querySelector("[data-sidebar-toggle]");
        var backdrop = document.querySelector("[data-sidebar-backdrop]");
        var closeButton = sidebar && sidebar.querySelector("[data-sidebar-close]");
        if (!sidebar || !toggle || !closeButton || !backdrop) return;

        var mobile = window.matchMedia("(max-width: 991.98px)");
        var activeLink = sidebar.querySelector(".sidebar-link.active");
        var open = false;
        var collapsed = false;
        try { collapsed = window.localStorage.getItem("adgh.sidebar.collapsed") === "true"; } catch (error) { /* optional preference */ }
        function syncDesktop() {
            document.body.classList.toggle("sidebar-collapsed", !mobile.matches && collapsed);
            toggle.setAttribute("aria-expanded", String(mobile.matches ? open : !collapsed));
            toggle.setAttribute("aria-label", mobile.matches ? "Menu" : (collapsed ? toggle.dataset.labelOpen : toggle.dataset.labelClose));
        }
        function revealActiveLink() {
            if (activeLink) activeLink.scrollIntoView({ block: "nearest", inline: "nearest" });
        }
        function close(restoreFocus) {
            if (!open) return;
            open = false;
            document.body.classList.remove("sidebar-open");
            toggle.setAttribute("aria-expanded", "false");
            if (restoreFocus && mobile.matches) toggle.focus({ preventScroll: true });
        }
        toggle.addEventListener("click", function () {
            if (!mobile.matches) {
                collapsed = !collapsed;
                try { window.localStorage.setItem("adgh.sidebar.collapsed", String(collapsed)); } catch (error) { /* optional preference */ }
                syncDesktop();
                if (!collapsed) revealActiveLink();
                return;
            }
            if (open) { close(true); return; }
            open = true;
            document.body.classList.add("sidebar-open");
            toggle.setAttribute("aria-expanded", "true");
            revealActiveLink();
            closeButton.focus({ preventScroll: true });
        });
        closeButton.addEventListener("click", function () {
            if (mobile.matches) { close(true); return; }
            collapsed = true;
            try { window.localStorage.setItem("adgh.sidebar.collapsed", "true"); } catch (error) { /* optional preference */ }
            syncDesktop();
            toggle.focus({ preventScroll: true });
        });
        backdrop.addEventListener("click", function () { close(true); });
        document.addEventListener("keydown", function (event) {
            if (open && event.key === "Escape" && !event.defaultPrevented) {
                event.preventDefault();
                close(true);
            }
        });
        // If keyboard focus leaves the disclosure, don't leave the backdrop over the page.
        document.addEventListener("focusin", function (event) {
            if (open && !sidebar.contains(event.target) && event.target !== toggle) close(false);
        });
        function syncViewport() {
            if (mobile.matches && sidebar.contains(document.activeElement)) toggle.focus({ preventScroll: true });
            close(false);
            syncDesktop();
            if (!mobile.matches && !collapsed) revealActiveLink();
        }
        if (mobile.addEventListener) mobile.addEventListener("change", syncViewport);
        else mobile.addListener(syncViewport);
        window.addEventListener("pageshow", function (event) { if (event.persisted) close(true); });
        syncDesktop();
        if (!mobile.matches && !collapsed) revealActiveLink();
    }

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initSidebar);
    else initSidebar();
})();
