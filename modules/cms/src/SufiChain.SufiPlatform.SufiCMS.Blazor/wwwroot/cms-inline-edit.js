// Runs inside the admin preview iframe (/cms/preview/{id}?edit=1). It never saves anything itself:
// it posts messages to the parent editor, which calls the inline-edit API and reloads the frame.
(function () {
    "use strict";

    // Deferred scripts report no currentScript. The preview frame still has the tagged script element.
    var script = document.currentScript;
    if (!script) {
        var inlineScripts = document.querySelectorAll("script[src*='cms-inline-edit']");
        script = inlineScripts.length ? inlineScripts[inlineScripts.length - 1] : null;
    }
    if (window.parent === window) {
        return;
    }

    var origin = window.location.origin;
    var pageId = script ? script.getAttribute("data-page-id") : "";
    var scrollKey = "cms-edit-scroll:" + pageId;
    var allowedInline = { B: true, STRONG: true, I: true, EM: true, A: true, BR: true };
    var labels = {};
    var toolbar = null;
    var inserter = null;
    var textAsk = null;
    var activeSection = null;
    var activeText = null;
    var editing = null;
    var originalHtml = "";

    var maxBridgeChars = 8000;

    function post(message) {
        message.pageId = pageId;
        ["outerHtml", "html", "src"].forEach(function (key) {
            if (typeof message[key] === "string" && message[key].length > maxBridgeChars) {
                delete message[key];
                message[key + "Omitted"] = true;
            }
        });
        window.parent.postMessage(message, origin);
    }

    function injectChrome() {
        var style = document.createElement("style");
        style.setAttribute("data-cms-editor-chrome", "");
        style.textContent =
            "[data-cms-id]{cursor:text}" +
            "img[data-cms-id]{cursor:pointer}" +
            "[data-cms-id]:hover{outline:1px dashed rgba(59,130,246,.7) !important;outline-offset:2px}" +
            "[data-cms-id][contenteditable=true]{outline:2px solid rgb(59,130,246) !important;outline-offset:2px}" +
            "[data-cms-section].cms-edit-active{outline:1px solid rgba(59,130,246,.5);outline-offset:-1px}" +
            ".cms-edit-toolbar,.cms-edit-inserter{position:fixed;z-index:2147483646;display:flex;width:max-content;max-width:calc(100vw - 8px);gap:2px;padding:2px;" +
            "background:#111827;border-radius:6px;box-shadow:0 4px 12px rgba(0,0,0,.25);font:12px/1 system-ui,sans-serif}" +
            ".cms-edit-toolbar button,.cms-edit-inserter button{all:unset;cursor:pointer;color:#fff;padding:6px 8px;border-radius:4px}" +
            ".cms-edit-toolbar button:hover,.cms-edit-inserter button:hover,.cms-edit-toolbar button:focus-visible,.cms-edit-inserter button:focus-visible{background:#374151}" +
            ".cms-edit-text-ask{padding:0;background:transparent;box-shadow:none}" +
            ".cms-edit-text-ask button{width:28px;height:28px;display:inline-flex;align-items:center;justify-content:center;padding:0;font-size:16px;line-height:1;background:#111827;border-radius:999px;box-shadow:0 4px 12px rgba(0,0,0,.25)}";
        document.head.appendChild(style);
    }

    function button(container, action, text, title) {
        var element = document.createElement("button");
        element.type = "button";
        element.textContent = text;
        element.title = title || text;
        element.setAttribute("aria-label", title || text);
        element.setAttribute("data-action", action);
        container.appendChild(element);
        return element;
    }

    function buildToolbar() {
        toolbar = document.createElement("div");
        toolbar.className = "cms-edit-toolbar";
        toolbar.setAttribute("role", "toolbar");
        toolbar.setAttribute("data-cms-editor-chrome", "");
        button(toolbar, "MoveUp", "\u2191", labels.moveUp);
        button(toolbar, "MoveDown", "\u2193", labels.moveDown);
        button(toolbar, "Duplicate", "\u29C9", labels.duplicate);
        button(toolbar, "SaveAsTemplate", "\u2606", labels.saveAsTemplate);
        button(toolbar, "Ask", labels.askAi || "AI", labels.askAi);
        button(toolbar, "Delete", "\u2715", labels.remove);
        toolbar.style.display = "none";
        toolbar.addEventListener("mousedown", function (event) { event.preventDefault(); });
        toolbar.addEventListener("click", onToolbarClick);
        document.body.appendChild(toolbar);

        inserter = document.createElement("div");
        inserter.className = "cms-edit-inserter";
        inserter.setAttribute("data-cms-editor-chrome", "");
        button(inserter, "Insert", "+ " + (labels.addSection || ""), labels.addSection);
        inserter.style.display = "none";
        inserter.addEventListener("mousedown", function (event) { event.preventDefault(); });
        inserter.addEventListener("click", function () {
            if (activeSection) {
                post({ type: "cms:insert", afterSectionId: activeSection.getAttribute("data-cms-section") });
            }
        });
        document.body.appendChild(inserter);

        textAsk = document.createElement("div");
        textAsk.className = "cms-edit-toolbar cms-edit-text-ask";
        textAsk.setAttribute("role", "toolbar");
        textAsk.setAttribute("data-cms-editor-chrome", "");
        button(textAsk, "AskText", "\u2726", labels.askAi);
        textAsk.style.display = "none";
        textAsk.addEventListener("mousedown", function (event) {
            event.preventDefault();
            event.stopPropagation();
        });
        textAsk.addEventListener("click", onTextAskClick);
        document.body.appendChild(textAsk);
    }

    function onTextAskClick(event) {
        event.preventDefault();
        event.stopPropagation();
        if (!activeText) {
            return;
        }

        var section = sectionOf(activeText);
        post({
            type: "cms:ask",
            sectionId: section ? section.getAttribute("data-cms-section") : null,
            elementId: activeText.getAttribute("data-cms-id"),
            outerHtml: cleanOuterHtml(activeText)
        });
    }

    function isAttachableText(element) {
        return element && element.tagName !== "IMG" && !element.closest("[data-cms-slot]");
    }

    function isRtl() {
        var site = document.querySelector(".cms-site");
        var dir = (site && (site.getAttribute("dir") || site.dir))
            || document.documentElement.getAttribute("dir")
            || document.dir
            || "";
        return dir.toLowerCase() === "rtl";
    }

    // Viewport coordinates. Inline-end keeps the control on the text in both LTR and RTL,
    // including when the host document direction and the page direction differ.
    function placeAtInlineEnd(chrome, rect) {
        chrome.style.display = "flex";
        chrome.style.position = "fixed";
        chrome.style.right = "auto";
        chrome.style.bottom = "auto";
        chrome.style.width = "max-content";
        var width = Math.max(chrome.offsetWidth || 0, 28);
        var top = Math.max(4, Math.min(rect.top + 2, window.innerHeight - 36));
        var left = isRtl() ? rect.left + 4 : rect.right - width - 4;
        chrome.style.top = top + "px";
        chrome.style.left = Math.max(4, Math.min(left, window.innerWidth - width - 4)) + "px";
    }

    function positionTextAsk(element) {
        if (!textAsk) {
            return;
        }

        placeAtInlineEnd(textAsk, element.getBoundingClientRect());
    }

    function hideTextAsk() {
        activeText = null;
        if (textAsk) {
            textAsk.style.display = "none";
        }
    }

    function positionChrome(section) {
        if (!toolbar) {
            return;
        }

        var rect = section.getBoundingClientRect();
        placeAtInlineEnd(toolbar, rect);
        inserter.style.display = "flex";
        inserter.style.position = "fixed";
        inserter.style.right = "auto";
        inserter.style.top = Math.max(4, Math.min(rect.bottom - 14, window.innerHeight - 36)) + "px";
        inserter.style.left = Math.max(4, Math.min(rect.left + rect.width / 2 - 40, window.innerWidth - 88)) + "px";
    }

    function setActiveSection(section) {
        if (activeSection === section) {
            return;
        }

        if (activeSection) {
            activeSection.classList.remove("cms-edit-active");
        }

        activeSection = section;
        if (section) {
            section.classList.add("cms-edit-active");
            positionChrome(section);
        }
    }

    function onToolbarClick(event) {
        var target = event.target.closest("button[data-action]");
        if (!target || !activeSection) {
            return;
        }

        var action = target.getAttribute("data-action");
        var sectionId = activeSection.getAttribute("data-cms-section");
        if (action === "Ask") {
            post({ type: "cms:ask", sectionId: sectionId, elementId: null, outerHtml: cleanOuterHtml(activeSection) });
        } else if (action === "SaveAsTemplate") {
            post({ type: "cms:save-template", sectionId: sectionId });
        } else {
            post({ type: "cms:section", sectionId: sectionId, action: action });
        }
    }

    function cleanOuterHtml(element) {
        var clone = element.cloneNode(true);
        clone.classList.remove("cms-edit-active");
        if (!clone.getAttribute("class")) {
            clone.removeAttribute("class");
        }
        clone.querySelectorAll("[contenteditable]").forEach(function (node) { node.removeAttribute("contenteditable"); });
        return clone.outerHTML;
    }

    function sectionOf(element) {
        return element ? element.closest("[data-cms-section]") : null;
    }

    function sanitizeInline(root) {
        Array.prototype.slice.call(root.querySelectorAll("*")).forEach(function (node) {
            if (!allowedInline[node.tagName]) {
                node.replaceWith.apply(node, Array.prototype.slice.call(node.childNodes));
                return;
            }

            Array.prototype.slice.call(node.attributes).forEach(function (attribute) {
                var keep = node.tagName === "A" && (attribute.name === "href" || attribute.name === "target" || attribute.name === "rel");
                if (!keep) {
                    node.removeAttribute(attribute.name);
                }
            });

            if (node.tagName === "A" && /^\s*javascript:/i.test(node.getAttribute("href") || "")) {
                node.removeAttribute("href");
            }
        });
        return root.innerHTML;
    }

    function beginEdit(element) {
        if (editing === element) {
            return;
        }

        endEdit();
        editing = element;
        originalHtml = element.innerHTML;
        element.setAttribute("contenteditable", "true");
        element.focus();
    }

    function endEdit() {
        if (!editing) {
            return;
        }

        var element = editing;
        editing = null;
        element.removeAttribute("contenteditable");
        var html = sanitizeInline(element);
        if (html !== originalHtml) {
            post({ type: "cms:text", elementId: element.getAttribute("data-cms-id"), html: html });
        }
    }

    function onClick(event) {
        if (event.target.closest("[data-cms-editor-chrome]")) {
            return;
        }

        var element = event.target.closest("[data-cms-id]");
        if (element && !element.closest("[data-cms-slot]")) {
            event.preventDefault();
            if (element.tagName === "IMG") {
                endEdit();
                post({
                    type: "cms:image",
                    sectionId: sectionOf(element) ? sectionOf(element).getAttribute("data-cms-section") : null,
                    elementId: element.getAttribute("data-cms-id"),
                    src: element.getAttribute("src"),
                    alt: element.getAttribute("alt"),
                    outerHtml: element.outerHTML
                });
                return;
            }

            beginEdit(element);
            return;
        }

        if (event.target.closest("a")) {
            event.preventDefault();
        }
    }

    function onKeyDown(event) {
        if (!editing) {
            return;
        }

        if (event.key === "Escape") {
            editing.innerHTML = originalHtml;
            editing.blur();
        } else if (event.key === "Enter") {
            event.preventDefault();
            document.execCommand("insertLineBreak");
        } else if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
            event.preventDefault();
            var href = window.prompt(labels.linkPrompt || "URL", "https://");
            if (href && !/^\s*javascript:/i.test(href)) {
                document.execCommand("createLink", false, href);
            }
        } else if ((event.ctrlKey || event.metaKey) && ["u", "s"].indexOf(event.key.toLowerCase()) >= 0) {
            event.preventDefault();
        }
    }

    function onPaste(event) {
        if (!editing) {
            return;
        }

        event.preventDefault();
        var text = (event.clipboardData || window.clipboardData).getData("text/plain");
        document.execCommand("insertText", false, text);
    }

    function onMouseOver(event) {
        if (event.target.closest("[data-cms-editor-chrome]")) {
            return;
        }

        var element = event.target.closest("[data-cms-id]");
        if (isAttachableText(element)) {
            activeText = element;
            positionTextAsk(element);
        } else {
            hideTextAsk();
        }

        var section = sectionOf(event.target);
        if (section) {
            setActiveSection(section);
        }
    }

    function onMessage(event) {
        if (event.origin !== origin || event.source !== window.parent || !event.data) {
            return;
        }

        if (event.data.type === "cms:init") {
            labels = event.data.labels || {};
            if (!toolbar) {
                buildToolbar();
            } else {
                refreshLabels();
            }
        }
    }

    function titled(action) {
        var map = {
            MoveUp: labels.moveUp,
            MoveDown: labels.moveDown,
            Duplicate: labels.duplicate,
            SaveAsTemplate: labels.saveAsTemplate,
            Ask: labels.askAi,
            AskText: labels.askAi,
            Delete: labels.remove,
            Insert: labels.addSection
        };
        return map[action] || "";
    }

    function refreshLabels() {
        [toolbar, textAsk, inserter].forEach(function (container) {
            if (!container) {
                return;
            }

            container.querySelectorAll("button[data-action]").forEach(function (button) {
                var action = button.getAttribute("data-action");
                var title = titled(action);
                if (title) {
                    button.title = title;
                    button.setAttribute("aria-label", title);
                }
                if (action === "Ask") {
                    button.textContent = labels.askAi || "AI";
                } else if (action === "Insert") {
                    button.textContent = "+ " + (labels.addSection || "");
                }
            });
        });
    }

    function start() {
        injectChrome();
        if (document.body && !toolbar) {
            buildToolbar();
        }
        document.addEventListener("click", onClick, true);
        document.addEventListener("keydown", onKeyDown, true);
        document.addEventListener("paste", onPaste, true);
        document.addEventListener("mouseover", onMouseOver, true);
        document.addEventListener("focusout", function (event) {
            if (editing && event.target === editing) {
                endEdit();
            }
        }, true);
        document.addEventListener("submit", function (event) { event.preventDefault(); }, true);
        window.addEventListener("message", onMessage);
        window.addEventListener("resize", function () {
            if (activeSection) { positionChrome(activeSection); }
            if (activeText) { positionTextAsk(activeText); }
        });
        window.addEventListener("beforeunload", function () {
            try { sessionStorage.setItem(scrollKey, String(window.scrollY)); } catch (e) { }
        });

        try {
            var saved = parseInt(sessionStorage.getItem(scrollKey) || "0", 10);
            if (saved > 0) {
                window.scrollTo(0, saved);
            }
        } catch (e) { }

        post({ type: "cms:ready" });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", start);
    } else {
        start();
    }
})();
