// #464: messages from the /support/chat iframe to the host-page widget (livechat-widget.js).
// The host checks event.source and event.origin, so the payload carries no data beyond its type.
var MSG_EXPAND = "sufi-lc:expand";
var MSG_COLLAPSE = "sufi-lc:collapse";
var MSG_EXPAND_ACK = "sufi-lc:expand-ack";

// Brief drops (a phone tab in the background) should not flash the banner.
var RECONNECT_SHOW_DELAY_MS = 1500;
var RECONNECTED_HOLD_MS = 1200;
var HOST_EXPAND_ACK_MS = 400;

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

function inIframe() {
  try {
    return window.parent && window.parent !== window;
  } catch (_) {
    return true;
  }
}

var scrollLock = null;

function lockPageScroll(on) {
  if (typeof document === "undefined") return;
  if (on) {
    if (scrollLock) return;
    scrollLock = {
      html: document.documentElement.style.overflow,
      body: document.body.style.overflow
    };
    document.documentElement.style.overflow = "hidden";
    document.body.style.overflow = "hidden";
    return;
  }
  if (!scrollLock) return;
  document.documentElement.style.overflow = scrollLock.html;
  document.body.style.overflow = scrollLock.body;
  scrollLock = null;
}

function applyPageOverlay(expanded) {
  var layout = document.querySelector(".livechat-embed-layout");
  if (layout) {
    layout.classList.toggle("livechat-embed-layout--expanded", !!expanded);
  }
  lockPageScroll(!!expanded);
}

var expandAck = null;

function onParentMessage(event) {
  if (!event || event.source !== window.parent) return;
  var type = event.data && typeof event.data === "object" ? event.data.type : null;
  if (type === MSG_EXPAND_ACK && expandAck) {
    var resolve = expandAck;
    expandAck = null;
    resolve(true);
  }
}

function waitForHostAck() {
  return new Promise(function (resolve) {
    var timer = setTimeout(function () {
      if (expandAck) {
        expandAck = null;
        resolve(false);
      }
    }, HOST_EXPAND_ACK_MS);
    expandAck = function () {
      clearTimeout(timer);
      resolve(true);
    };
  });
}

var fullscreenOwned = false;

function requestFullscreen() {
  var el = document.documentElement;
  var req = el.requestFullscreen || el.webkitRequestFullscreen;
  if (!req) return Promise.resolve(false);
  return Promise.resolve(req.call(el)).then(function () {
    fullscreenOwned = true;
    return true;
  }).catch(function () {
    fullscreenOwned = false;
    return false;
  });
}

function exitFullscreen() {
  fullscreenOwned = false;
  if (!document.fullscreenElement && !document.webkitFullscreenElement) {
    return Promise.resolve(false);
  }
  var exit = document.exitFullscreen || document.webkitExitFullscreen;
  if (!exit) return Promise.resolve(false);
  return Promise.resolve(exit.call(document)).then(function () { return true; }).catch(function () { return false; });
}

/**
 * Expands the visitor chat.
 * Same document: a fixed full-viewport overlay on the embed layout (CSS :has + this class).
 * Inside the widget iframe: ask the host (sufi-lc:expand) to cover the page. Fullscreen API
 * is only the fallback when that host does not acknowledge, and an in-iframe overlay is the
 * last resort when fullscreen is refused.
 */
export function setChatExpanded(expanded) {
  var on = !!expanded;
  if (!inIframe()) {
    applyPageOverlay(on);
    if (!on) return exitFullscreen().then(function () { return "page"; });
    return Promise.resolve("page");
  }

  post(on ? MSG_EXPAND : MSG_COLLAPSE);
  return waitForHostAck().then(function (acked) {
    if (acked) {
      applyPageOverlay(false);
      return exitFullscreen().then(function () { return "host"; });
    }
    if (!on) {
      applyPageOverlay(false);
      return exitFullscreen().then(function () { return "iframe-overlay"; });
    }
    return requestFullscreen().then(function (ok) {
      if (ok) {
        applyPageOverlay(false);
        return "fullscreen";
      }
      applyPageOverlay(true);
      return "iframe-overlay";
    });
  });
}

var chromeRef = null;
var chromeBound = false;

export function bindChatChrome(dotNetRef) {
  chromeRef = dotNetRef;
  if (chromeBound || typeof document === "undefined") return;
  chromeBound = true;
  window.addEventListener("message", onParentMessage);
  document.addEventListener("keydown", function (event) {
    if (event.key !== "Escape" || !chromeRef) return;
    chromeRef.invokeMethodAsync("CollapseChatFromHost");
  });
  document.addEventListener("fullscreenchange", function () {
    if (document.fullscreenElement || !fullscreenOwned || !chromeRef) return;
    fullscreenOwned = false;
    chromeRef.invokeMethodAsync("CollapseChatFromHost");
  });
}

function suppressForeignReconnectUi(banner) {
  var nodes = document.querySelectorAll("#components-reconnect-modal");
  for (var i = 0; i < nodes.length; i++) {
    if (nodes[i] === banner) continue;
    nodes[i].removeAttribute("id");
    nodes[i].hidden = true;
    nodes[i].style.display = "none";
    if (typeof nodes[i].close === "function") {
      try { nodes[i].close(); } catch (_) {}
    }
  }
}

var retryInFlight = false;

async function retryReconnect(banner) {
  if (retryInFlight || typeof Blazor === "undefined" || !Blazor.reconnect) return;
  retryInFlight = true;
  try {
    var successful = await Blazor.reconnect();
    if (!successful && Blazor.resumeCircuit) {
      var resumed = await Blazor.resumeCircuit();
      if (!resumed) {
        banner.dataset.phase = "rejected";
      }
    }
  } catch (_) {
    banner.dataset.phase = "failed";
    banner.classList.add("livechat-reconnect-banner--visible");
    banner.removeAttribute("hidden");
  } finally {
    retryInFlight = false;
  }
}

async function resumeCircuit(banner) {
  if (typeof Blazor === "undefined" || !Blazor.resumeCircuit) return;
  try {
    var successful = await Blazor.resumeCircuit();
    if (!successful) banner.dataset.phase = "rejected";
  } catch (_) {
    banner.dataset.phase = "resume-failed";
  }
}

export function installOfflineBanner() {
  var banner = document.getElementById("components-reconnect-modal");
  if (!banner) {
    banner = document.querySelector(".livechat-reconnect-banner");
  }
  if (!banner || banner.dataset.bound === "1") return;
  banner.dataset.bound = "1";
  suppressForeignReconnectUi(banner);
  if (document.body && typeof MutationObserver !== "undefined") {
    new MutationObserver(function () {
      suppressForeignReconnectUi(banner);
    }).observe(document.body, { childList: true });
  }

  var showTimer = 0;
  var hideTimer = 0;
  var revealed = false;

  function clearTimers() {
    if (showTimer) { clearTimeout(showTimer); showTimer = 0; }
    if (hideTimer) { clearTimeout(hideTimer); hideTimer = 0; }
  }

  function reveal(phase) {
    clearTimers();
    revealed = phase !== "reconnected";
    banner.dataset.phase = phase;
    banner.classList.add("livechat-reconnect-banner--visible");
    banner.removeAttribute("hidden");
  }

  function scheduleShow(phase) {
    if (revealed) {
      banner.dataset.phase = phase;
      return;
    }
    if (showTimer) return;
    showTimer = setTimeout(function () {
      showTimer = 0;
      if (banner.classList.contains("components-reconnect-show") ||
          banner.classList.contains("components-reconnect-retrying") ||
          banner.classList.contains("components-reconnect-paused")) {
        reveal(phase);
      }
    }, RECONNECT_SHOW_DELAY_MS);
  }

  function showReconnected() {
    clearTimers();
    if (!revealed) {
      banner.dataset.phase = "";
      banner.classList.remove("livechat-reconnect-banner--visible");
      banner.setAttribute("hidden", "");
      return;
    }
    reveal("reconnected");
    revealed = false;
    hideTimer = setTimeout(function () {
      hideTimer = 0;
      if (banner.dataset.phase !== "reconnected") return;
      banner.dataset.phase = "";
      banner.classList.remove("livechat-reconnect-banner--visible");
      banner.setAttribute("hidden", "");
    }, RECONNECTED_HOLD_MS);
  }

  function applyState(state) {
    if (state === "show" || state === "retrying") {
      scheduleShow("reconnecting");
    } else if (state === "paused") {
      reveal("paused");
    } else if (state === "hide") {
      showReconnected();
    } else if (state === "failed") {
      reveal("failed");
    } else if (state === "resume-failed") {
      reveal("resume-failed");
    } else if (state === "rejected") {
      reveal("rejected");
    }
  }

  banner.addEventListener("components-reconnect-state-changed", function (event) {
    var state = event.detail && event.detail.state;
    if (state) applyState(state);
  });

  var retryBtn = document.getElementById("components-reconnect-button");
  var reloadBtn = document.getElementById("components-reload-button");
  var resumeBtn = document.getElementById("components-resume-button");
  if (retryBtn) retryBtn.addEventListener("click", function () { retryReconnect(banner); });
  if (reloadBtn) reloadBtn.addEventListener("click", function () { location.reload(); });
  if (resumeBtn) resumeBtn.addEventListener("click", function () { resumeCircuit(banner); });

  document.addEventListener("visibilitychange", function () {
    if (document.visibilityState !== "visible") return;
    if (banner.classList.contains("components-reconnect-failed") ||
        banner.classList.contains("components-reconnect-resume-failed")) {
      retryReconnect(banner);
    }
  });

  function syncOffline() {
    var offline = typeof navigator !== "undefined" && navigator.onLine === false;
    if (offline) {
      reveal("offline");
      return;
    }
    if (banner.dataset.phase === "offline") {
      revealed = false;
      banner.dataset.phase = "";
      banner.classList.remove("livechat-reconnect-banner--visible");
      banner.setAttribute("hidden", "");
    }
  }
  window.addEventListener("online", syncOffline);
  window.addEventListener("offline", syncOffline);
  syncOffline();
}

/**
 * Quiet client retries for a short mobile background drop.
 * Does not replace Blazor's reconnection handler, so pause, resume, and a rejected
 * circuit keep the framework's behaviour. Call this only when the host has set
 * autostart="false" and does not call Blazor.start itself:
 *
 *   <script src="_framework/blazor.web.js" autostart="false"></script>
 *   <script type="module">
 *     import { startQuietCircuit } from "./_content/SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor/js/livechat-embed.js";
 *     startQuietCircuit();
 *   </script>
 *
 * The visitor layout already renders #components-reconnect-modal. A host that also
 * renders one (the .NET reconnect dialog) must remove it: document.getElementById
 * returns the first element, and that is the white English box.
 */
export function quietRetryDelay(previousAttempts, maxRetries) {
  if (typeof maxRetries === "number" && previousAttempts >= maxRetries) return null;
  if (previousAttempts <= 1) return 0;
  var exponent = Math.min(previousAttempts - 2, 4);
  return Math.min(15000, 1000 * Math.pow(2, exponent));
}

export function quietReconnectionOptions() {
  return {
    maxRetries: 20,
    retryIntervalMilliseconds: quietRetryDelay,
    dialogId: "components-reconnect-modal"
  };
}

export function startQuietCircuit(extra) {
  if (typeof Blazor === "undefined" || typeof Blazor.start !== "function") return;
  var circuit = Object.assign(
    { reconnectionOptions: quietReconnectionOptions() },
    extra && extra.circuit);
  return Blazor.start(Object.assign({}, extra, { circuit: circuit }));
}
