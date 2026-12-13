// Draft-preview half of a change review. The admin page posts the proposed content, styles, and
// scripts; this frame swaps them onto the live draft so the author sees the page, then restores it.
(function () {
    "use strict";

    if (window.parent === window) {
        return;
    }

    var origin = window.location.origin;
    var snapshot = null;
    var created = {};

    function styleEl(name) {
        return document.querySelector("style[data-cms-" + name + "]");
    }

    function scriptEl(name) {
        return document.querySelector("script[data-cms-" + name + "]");
    }

    function bodyEl() {
        return document.querySelector("[data-cms-page-body]");
    }

    function capture() {
        if (snapshot) {
            return;
        }

        var body = bodyEl();
        snapshot = {
            html: body ? body.innerHTML : null,
            "site-css": styleText("site-css"),
            "page-css": styleText("page-css"),
            tokens: styleText("tokens"),
            "site-js": scriptText("site-js"),
            "page-js": scriptText("page-js")
        };
    }

    function styleText(name) {
        var el = styleEl(name);
        return el ? el.textContent : null;
    }

    function scriptText(name) {
        var el = scriptEl(name);
        return el ? el.textContent : null;
    }

    function ensureStyle(name) {
        var el = styleEl(name);
        if (el) {
            return el;
        }

        el = document.createElement("style");
        el.setAttribute("data-cms-" + name, "");
        document.head.appendChild(el);
        created[name] = true;
        return el;
    }

    function expandHover(css) {
        return css.replace(/([^{}]+)\{/g, function (match, selectors) {
            if (selectors.indexOf(":hover") === -1 || selectors.indexOf("@") !== -1) {
                return match;
            }

            var extras = selectors.split(",").map(function (part) {
                var trimmed = part.trim();
                return trimmed.indexOf(":hover") === -1 ? "" : trimmed.replace(/:hover/g, ".cms-review-hover");
            }).filter(Boolean);

            return extras.length === 0 ? match : selectors + "," + extras.join(",") + "{";
        });
    }

    function writeStyle(name, value, forceHover) {
        if (value == null) {
            var current = styleEl(name);
            if (!current || !snapshot) {
                return;
            }

            if (snapshot[name] == null) {
                if (created[name]) {
                    current.remove();
                }

                return;
            }

            current.textContent = forceHover ? expandHover(snapshot[name]) : snapshot[name];
            return;
        }

        ensureStyle(name).textContent = forceHover ? expandHover(value) : value;
    }

    function writeScript(name, value) {
        var current = scriptEl(name);
        var next = value == null ? (snapshot ? snapshot[name] : null) : value;
        if (next == null) {
            if (current && created[name]) {
                current.remove();
            }

            return;
        }

        if (current && current.textContent === next) {
            return;
        }

        var fresh = document.createElement("script");
        fresh.setAttribute("data-cms-" + name, "");
        fresh.textContent = next;
        if (current) {
            current.replaceWith(fresh);
        } else {
            document.body.appendChild(fresh);
            created[name] = true;
        }
    }

    function writeHtml(value) {
        var body = bodyEl();
        if (!body || !snapshot) {
            return;
        }

        var next = value == null ? snapshot.html : value;
        if (next == null || body.innerHTML === next) {
            return;
        }

        body.innerHTML = next;
    }

    function clearHover() {
        document.querySelectorAll(".cms-review-hover").forEach(function (el) {
            el.classList.remove("cms-review-hover");
        });
    }

    function forceHoverOn() {
        document.documentElement.classList.add("cms-review-hover");
        if (document.body) {
            document.body.classList.add("cms-review-hover");
            document.body.querySelectorAll("*").forEach(function (el) {
                if (!el.closest("[data-cms-editor-chrome]")) {
                    el.classList.add("cms-review-hover");
                }
            });
        }
    }

    function apply(data) {
        capture();
        var hover = !!data.forceHover;
        if (!data.active) {
            writeHtml(null);
            writeStyle("site-css", null, hover);
            writeStyle("page-css", null, hover);
            writeStyle("tokens", null, hover);
            writeScript("site-js", null);
            writeScript("page-js", null);
        } else {
            writeHtml(data.html);
            writeStyle("site-css", data.siteCss, hover);
            writeStyle("page-css", data.pageCss, hover);
            writeStyle("tokens", data.tokenCss, hover);
            writeScript("site-js", data.siteJs);
            writeScript("page-js", data.pageJs);
        }

        if (hover) {
            forceHoverOn();
        } else {
            clearHover();
        }
    }

    window.addEventListener("message", function (event) {
        if (event.origin !== origin || event.source !== window.parent || !event.data || event.data.type !== "cms:review-style") {
            return;
        }

        apply(event.data);
    });
})();
