// Admin-side half of the inline-edit bridge. Messages are accepted only from the attached preview
// iframe on the same origin and forwarded to .NET as JSON.
const handlers = new WeakMap();

export function attach(iframe, dotnet, labels) {
    detach(iframe);
    const sendInit = () => {
        try {
            if (iframe.contentWindow) {
                iframe.contentWindow.postMessage({ type: "cms:init", labels: labels || {} }, window.location.origin);
            }
        } catch {
            // The frame can be mid-navigation.
        }
    };
    const handler = event => {
        if (!iframe.isConnected || event.source !== iframe.contentWindow || event.origin !== window.location.origin) {
            return;
        }

        const data = event.data;
        if (!data || typeof data.type !== "string" || !data.type.startsWith("cms:")) {
            return;
        }

        if (data.type === "cms:ready") {
            sendInit();
        }

        const maxBridgeChars = 8000;
        const payload = Object.assign({}, data);
        ["outerHtml", "html", "src"].forEach(key => {
            if (typeof payload[key] === "string" && payload[key].length > maxBridgeChars) {
                delete payload[key];
                payload[key + "Omitted"] = true;
            }
        });
        let json = JSON.stringify(payload);
        if (json.length > maxBridgeChars) {
            delete payload.outerHtml;
            delete payload.html;
            delete payload.src;
            payload.outerHtmlOmitted = true;
            json = JSON.stringify(payload);
        }

        dotnet.invokeMethodAsync("OnEditorMessageAsync", json).catch(() => { });
    };

    window.addEventListener("message", handler);
    iframe.addEventListener("load", sendInit);
    handlers.set(iframe, { handler, sendInit });
    sendInit();
}

export function detach(iframe) {
    const attached = iframe ? handlers.get(iframe) : null;
    if (attached) {
        window.removeEventListener("message", attached.handler);
        iframe.removeEventListener("load", attached.sendInit);
        handlers.delete(iframe);
    }
}

export function reload(iframe) {
    if (!iframe) {
        return;
    }

    try {
        iframe.contentWindow.location.reload();
    } catch {
        const src = iframe.src;
        iframe.src = "about:blank";
        iframe.src = src;
    }
}

export async function copyText(text) {
    await navigator.clipboard.writeText(text);
}

export function applyReview(iframe, payload) {
    if (!iframe || !iframe.contentWindow) {
        return;
    }

    const message = Object.assign({ type: "cms:review-style", active: false }, payload || {});
    iframe.contentWindow.postMessage(message, window.location.origin);
}

export function focusComposer() {
    const field = document.querySelector(
        ".hooshvare-editor-bubble .sb-conversation-composer__textarea, .cms-assistant-drawer .sb-conversation-composer__textarea");
    if (!field) {
        return false;
    }

    field.focus();
    return true;
}
