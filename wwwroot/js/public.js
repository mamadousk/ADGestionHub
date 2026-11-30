// Site public AD Gestion Hub — navigation mobile et état du header.
// Chargé uniquement sur la page d'accueil publique (ViewData["Marketing"]).
(function () {
    "use strict";

    var header = document.getElementById("pubHeader");
    var toggle = document.querySelector("[data-pub-menu-toggle]");
    var panel = document.getElementById("pubMobileNav");

    if (toggle && panel) {
        function closeMenu(restoreFocus) {
            if (panel.hidden) return;
            panel.hidden = true;
            toggle.setAttribute("aria-expanded", "false");
            toggle.setAttribute("aria-label", "Ouvrir le menu");
            if (restoreFocus) toggle.focus({ preventScroll: true });
        }

        toggle.addEventListener("click", function () {
            var willOpen = panel.hidden;
            panel.hidden = !willOpen;
            toggle.setAttribute("aria-expanded", String(willOpen));
            toggle.setAttribute("aria-label", willOpen ? "Fermer le menu" : "Ouvrir le menu");
            if (willOpen) {
                var firstLink = panel.querySelector("a");
                if (firstLink) firstLink.focus({ preventScroll: true });
            }
        });

        panel.addEventListener("click", function (event) {
            if (event.target.closest("a")) closeMenu(false);
        });

        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && !panel.hidden) {
                event.preventDefault();
                closeMenu(true);
            }
        });

        document.addEventListener("focusin", function (event) {
            if (!panel.hidden && !panel.contains(event.target) && event.target !== toggle) {
                closeMenu(false);
            }
        });

        window.addEventListener("resize", function () {
            if (window.innerWidth >= 992) closeMenu(false);
        });
    }

    if (header) {
        function onScroll() {
            header.classList.toggle("is-scrolled", window.scrollY > 8);
        }
        window.addEventListener("scroll", onScroll, { passive: true });
        onScroll();
    }
})();
