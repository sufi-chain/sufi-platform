// #464: messages from the /support/chat iframe to the host-page widget (livechat-widget.js).
// The host checks event.source and event.origin, so the payload carries no data beyond its type.
function post(type) {
  try {
    if (window.parent && window.parent !== window) {
      window.parent.postMessage({ type: type }, "*");
    }
  } catch (_) {
    // Never break the chat because the host is unreachable.
  }
}

export function notifyReady() {
  post("sufi-lc:ready");
}

export function requestClose() {
  post("sufi-lc:close");
}

export function installOfflineBanner() {
  var banner = document.getElementById("livechat-reconnect-banner");
  if (!banner || banner.dataset.bound === "1") {
    return;
  }

  banner.dataset.bound = "1";
  var sync = function () {
    var modal = document.getElementById("components-reconnect-modal");
    var reconnecting = modal &&
      (modal.classList.contains("components-reconnect-show") ||
        modal.classList.contains("components-reconnect-retrying") ||
        modal.classList.contains("components-reconnect-failed"));
    var offline = typeof navigator !== "undefined" && navigator.onLine === false;
    if (offline || reconnecting) {
      banner.removeAttribute("hidden");
    } else {
      banner.setAttribute("hidden", "");
    }
  };

  window.addEventListener("online", sync);
  window.addEventListener("offline", sync);
  var modal = document.getElementById("components-reconnect-modal");
  if (modal && typeof MutationObserver !== "undefined") {
    new MutationObserver(sync).observe(modal, { attributes: true, attributeFilter: ["class"] });
  }

  sync();
}
