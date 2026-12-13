/* Mobile menu for the editor preview. Edit mode does not load the published page script,
   which is where setupCmsNavigation lives. The nav is a sibling of details.cms-nav-toggle,
   so a click on a menu link is outside the toggle and closes it. */
(function () {
    "use strict";

    if (document.documentElement.hasAttribute("data-cms-nav-script")) {
        return;
    }

    document.documentElement.setAttribute("data-cms-nav-script", "");

    var toggles = Array.prototype.slice.call(document.querySelectorAll(".cms-header details.cms-nav-toggle"));
    if (toggles.length === 0) {
        return;
    }

    function close(except) {
        toggles.forEach(function (details) {
            if (details !== except && details.open) {
                details.open = false;
            }
        });
    }

    toggles.forEach(function (details) {
        var summary = details.querySelector("summary");
        var sync = function () {
            if (summary) {
                summary.setAttribute("aria-expanded", details.open ? "true" : "false");
            }
        };
        sync();
        details.addEventListener("toggle", sync);
        details.addEventListener("click", function (event) {
            var target = event.target;
            if (target && target.closest && target.closest(".cms-nav a")) {
                details.open = false;
            }
        });
    });

    document.addEventListener("keydown", function (event) {
        if (event.key !== "Escape") {
            return;
        }

        var open = toggles.find(function (details) { return details.open; });
        if (!open) {
            return;
        }

        open.open = false;
        var summary = open.querySelector("summary");
        if (summary) {
            summary.focus();
        }
    });

    document.addEventListener("pointerdown", function (event) {
        var target = event.target;
        if (!target || !target.closest || !target.closest(".cms-nav-toggle")) {
            close();
        }
    });

    window.matchMedia("(min-width: 821px)").addEventListener("change", function (event) {
        if (event.matches) {
            close();
        }
    });
})();
