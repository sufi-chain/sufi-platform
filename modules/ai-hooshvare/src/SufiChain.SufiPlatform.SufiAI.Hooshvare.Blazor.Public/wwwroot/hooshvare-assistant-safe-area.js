// Hides the floating assistant while a page field is focused on a phone, and returns focus to the launcher on close.
// The hide rule matches @media (max-width: 768px). Wider shells keep the launcher.

const phoneMedia = "(max-width: 768px)";
const nestedDismissSelector = 'dialog, [role="menu"], [role="listbox"], .chat-composer-popover';
const reportDelayMs = 50;
// Browser chrome can shrink visualViewport without a keyboard. A software keyboard is taller.
const keyboardInsetMinPx = 150;

const textInputTypes = {
    button: true,
    submit: true,
    reset: true,
    checkbox: true,
    radio: true,
    file: true,
    hidden: true,
    range: true,
    color: true,
    image: true
};

function isInsideAssistant(node, root) {
    return !!(root && node && root.contains(node));
}

function isPageEditable(node, root) {
    if (!node || node === document.body || node === document.documentElement) {
        return false;
    }

    if (isInsideAssistant(node, root)) {
        return false;
    }

    const tag = (node.tagName || "").toLowerCase();
    if (tag === "textarea" || tag === "select") {
        return true;
    }

    if (tag === "input") {
        const type = (node.getAttribute("type") || "text").toLowerCase();
        return !textInputTypes[type];
    }

    if (node.isContentEditable) {
        return true;
    }

    return !!node.closest(
        '.sb-code-editor, .cm-editor, .monaco-editor, .sb-editor, [contenteditable="true"]'
    );
}

function isPhoneWidth() {
    return window.matchMedia(phoneMedia).matches;
}

export function bind(root, dotNetRef) {
    if (!root || !dotNetRef) {
        return;
    }

    const previous = root.__sufiAssistantSafeArea;
    if (previous) {
        previous.dispose();
    }

    let timer = 0;
    let lastHide = null;
    const shellQuery = window.matchMedia(phoneMedia);

    function keyboardInsetPx() {
        const viewport = window.visualViewport;
        if (!isPhoneWidth() || !viewport) {
            return 0;
        }

        const overlap = window.innerHeight - viewport.height - viewport.offsetTop;
        if (!Number.isFinite(overlap) || overlap < keyboardInsetMinPx) {
            return 0;
        }

        return Math.round(overlap);
    }

    function applyKeyboardInset() {
        const inset = keyboardInsetPx();
        document.documentElement.style.setProperty("--sufi-keyboard-inset", inset + "px");
    }

    function report() {
        applyKeyboardInset();
        const active = document.activeElement;
        const pageField = isPhoneWidth() && isPageEditable(active, root);
        const hide = pageField || keyboardInsetPx() > 0;
        if (hide === lastHide) {
            return;
        }

        lastHide = hide;
        const pending = dotNetRef.invokeMethodAsync("SetLauncherSuppressed", hide);
        if (pending && typeof pending.catch === "function") {
            pending.catch(function () {
                // The circuit can disconnect between focus and the callback.
                lastHide = null;
            });
        }
    }

    function schedule() {
        if (timer) {
            window.clearTimeout(timer);
        }

        timer = window.setTimeout(function () {
            timer = 0;
            report();
        }, reportDelayMs);
    }

    function onKeyDown(event) {
        if (!event || (event.key !== "Escape" && event.key !== "Esc")) {
            return;
        }

        const target = event.target;
        if (!target || !target.closest || !root.contains(target)) {
            return;
        }

        const fromTarget = target.closest(nestedDismissSelector);
        const inNested = !!(fromTarget && root.contains(fromTarget));
        const openList = root.querySelector('[role="menu"], [role="listbox"], .chat-composer-popover');
        root.__sufiAssistantNestedDismiss = inNested || !!(openList && root.contains(openList));
        if (!inNested && openList && root.contains(openList)) {
            target.dispatchEvent(new MouseEvent("click", { bubbles: true, cancelable: true }));
        }
    }

    function onShellChange() {
        schedule();
    }

    function onVisualViewport() {
        schedule();
    }

    document.addEventListener("focusin", schedule, true);
    document.addEventListener("focusout", schedule, true);
    document.addEventListener("keydown", onKeyDown, true);
    if (shellQuery.addEventListener) {
        shellQuery.addEventListener("change", onShellChange);
    } else if (shellQuery.addListener) {
        shellQuery.addListener(onShellChange);
    }

    function onOrientation() {
        schedule();
        window.setTimeout(schedule, 160);
    }

    window.addEventListener("orientationchange", onOrientation);
    if (window.visualViewport) {
        window.visualViewport.addEventListener("resize", onVisualViewport);
        window.visualViewport.addEventListener("scroll", onVisualViewport);
    }

    root.__sufiAssistantSafeArea = {
        dispose() {
            document.removeEventListener("focusin", schedule, true);
            document.removeEventListener("focusout", schedule, true);
            document.removeEventListener("keydown", onKeyDown, true);
            if (shellQuery.removeEventListener) {
                shellQuery.removeEventListener("change", onShellChange);
            } else if (shellQuery.removeListener) {
                shellQuery.removeListener(onShellChange);
            }

            window.removeEventListener("orientationchange", onOrientation);
            if (window.visualViewport) {
                window.visualViewport.removeEventListener("resize", onVisualViewport);
                window.visualViewport.removeEventListener("scroll", onVisualViewport);
            }

            document.documentElement.style.removeProperty("--sufi-keyboard-inset");
            if (timer) {
                window.clearTimeout(timer);
            }

            if (root.__sufiAssistantSafeArea && root.__sufiAssistantSafeArea.dispose === this.dispose) {
                delete root.__sufiAssistantSafeArea;
            }
        }
    };
    schedule();
}

export function consumeNestedDismiss(root) {
    const nested = !!(root && root.__sufiAssistantNestedDismiss);
    if (root) {
        root.__sufiAssistantNestedDismiss = false;
    }

    return nested;
}

export function focusLauncher(root) {
    if (!root || !root.querySelector) {
        return;
    }

    const button = root.querySelector(".hooshvare-chat-widget__launcher");
    if (button && typeof button.focus === "function") {
        button.focus();
    }
}

export function dispose(root) {
    const state = root && root.__sufiAssistantSafeArea;
    if (state && typeof state.dispose === "function") {
        state.dispose();
    }
}
