var SufiLiveChatPalette = (function () {
  "use strict";

  function sanitizeColor(value) {
    if (value == null || value === "") return null;
    var text = String(value).trim();
    if (/^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$/.test(text)) {
      return text.toLowerCase();
    }
    var match = /^(rgb|rgba)\(\s*(\d{1,3})\s*,\s*(\d{1,3})\s*,\s*(\d{1,3})\s*(?:,\s*(\d*\.?\d+)\s*)?\)$/i.exec(text);
    if (!match) return null;
    var isRgba = match[1].toLowerCase() === "rgba";
    var channels = [Number(match[2]), Number(match[3]), Number(match[4])];
    if (channels.some(function (n) { return n > 255; })) return null;
    if (isRgba === (match[5] == null)) return null;
    if (!isRgba) {
      return "rgb(" + channels.join(", ") + ")";
    }
    var alpha = Number(match[5]);
    if (!Number.isFinite(alpha) || alpha < 0 || alpha > 1) return null;
    return "rgba(" + channels.join(", ") + ", " + String(alpha) + ")";
  }

  function appendColor(url, key, value) {
    var color = sanitizeColor(value);
    return color ? url + "&" + key + "=" + encodeURIComponent(color) : url;
  }

  function buildChatUrl(base, token, culture, theme, palette) {
    var url = String(base || "").replace(/\/+$/, "") + "/support/chat?embedToken=" + encodeURIComponent(token) + "&embed=1";
    if (culture) {
      url += "&culture=" + encodeURIComponent(culture);
    }
    var mode = String(theme || "").toLowerCase();
    if (mode === "dark" || mode === "light") {
      url += "&theme=" + mode;
    }
    var colors = palette || {};
    url = appendColor(url, "lcPrimary", colors.primaryColor);
    url = appendColor(url, "lcText", colors.textColor);
    url = appendColor(url, "lcAccent", colors.accent);
    url = appendColor(url, "lcBg", colors.background);
    url = appendColor(url, "lcSurface", colors.surface);
    return url;
  }

  function paletteFromSources(fromAttr, fromData, fromWindow) {
    function explicitColor(key) {
      var value = null;
      [fromAttr, fromData, fromWindow].forEach(function (source) {
        if (source && source[key] != null && source[key] !== "") {
          value = source[key];
        }
      });
      return sanitizeColor(value);
    }
    return {
      primaryColor: explicitColor("primaryColor"),
      textColor: explicitColor("textColor"),
      accent: explicitColor("accent"),
      background: explicitColor("background"),
      surface: explicitColor("surface")
    };
  }

  return { sanitizeColor: sanitizeColor, buildChatUrl: buildChatUrl, paletteFromSources: paletteFromSources };
})();

if (typeof module === "object" && module.exports) {
  module.exports = SufiLiveChatPalette;
}

(function () {
  "use strict";

  if (typeof document === "undefined") {
    return;
  }

  if (window.__sufiLiveChatWidgetLoaded) {
    return;
  }
  window.__sufiLiveChatWidgetLoaded = true;

  var SCRIPT =
    document.currentScript ||
    document.querySelector('script[data-livechat-token][src*="livechat-widget.js"]');

  if (!SCRIPT) {
    return;
  }

  var DEFAULTS = {
    position: "BottomRight",
    offsetX: 20,
    offsetY: 20,
    zIndex: 999999,
    primaryColor: "#0067A5",
    textColor: "#FFFFFF",
    accent: null,
    background: null,
    surface: null,
    launcherSizePx: 56,
    launcherIconUrl: null,
    launcherIconEmoji: "💬",
    showLauncherLabel: false,
    launcherLabel: null,
    panelWidthPx: 380,
    panelHeightPx: 580,
    panelBorderRadiusPx: 16,
    headerTitle: null,
    starterText: null,
    fontFamily: null,
    customCss: null,
    culture: null,
    theme: null,
    loadTimeoutMs: 15000
  };

  // #464: built-in chrome strings follow the page culture instead of hard-coded English.
  var STRINGS = {
    fa: {
      launcherLabel: "گفت‌وگو با پشتیبانی",
      headerTitle: "پشتیبانی",
      loading: "در حال بارگذاری گفت‌وگو…",
      close: "بستن گفت‌وگو",
      error: "گفت‌وگو بارگذاری نشد.",
      retry: "تلاش دوباره"
    },
    ar: {
      launcherLabel: "تحدث مع الدعم",
      headerTitle: "الدعم",
      loading: "جارٍ تحميل المحادثة…",
      close: "إغلاق المحادثة",
      error: "تعذر تحميل المحادثة.",
      retry: "إعادة المحاولة"
    },
    es: {
      launcherLabel: "Chatear con soporte",
      headerTitle: "Soporte",
      loading: "Cargando el chat…",
      close: "Cerrar chat",
      error: "No se pudo cargar el chat.",
      retry: "Reintentar"
    },
    en: {
      launcherLabel: "Chat with support",
      headerTitle: "Support",
      loading: "Loading chat…",
      close: "Close chat",
      error: "The chat could not be loaded.",
      retry: "Try again"
    }
  };

  function resolveStrings(culture) {
    var lang = String(culture || "").toLowerCase().split(/[-_]/)[0];
    return STRINGS[lang] || STRINGS.en;
  }

  // Messages the /support/chat iframe posts to the host page (#464).
  var MSG_READY = "sufi-lc:ready";
  var MSG_CLOSE = "sufi-lc:close";
  var MSG_EXPAND = "sufi-lc:expand";
  var MSG_COLLAPSE = "sufi-lc:collapse";
  var MSG_EXPAND_ACK = "sufi-lc:expand-ack";

  function camelizeKey(key) {
    if (!key) return key;
    return key.charAt(0).toLowerCase() + key.slice(1);
  }

  function normalizeConfigObject(raw) {
    if (!raw || typeof raw !== "object") {
      return {};
    }
    var out = {};
    Object.keys(raw).forEach(function (key) {
      out[camelizeKey(key)] = raw[key];
    });
    return out;
  }

  function parseJsonAttr(value) {
    if (!value) return {};
    try {
      return normalizeConfigObject(JSON.parse(value));
    } catch (_) {
      return {};
    }
  }

  function readDataOverrides(el) {
    var map = {
      position: el.getAttribute("data-livechat-position"),
      offsetX: el.getAttribute("data-livechat-offset-x"),
      offsetY: el.getAttribute("data-livechat-offset-y"),
      zIndex: el.getAttribute("data-livechat-z-index"),
      primaryColor: el.getAttribute("data-livechat-primary-color"),
      textColor: el.getAttribute("data-livechat-text-color"),
      accent: el.getAttribute("data-livechat-accent"),
      background: el.getAttribute("data-livechat-background"),
      surface: el.getAttribute("data-livechat-surface"),
      launcherSizePx: el.getAttribute("data-livechat-launcher-size"),
      launcherIconUrl: el.getAttribute("data-livechat-icon-url"),
      launcherIconEmoji: el.getAttribute("data-livechat-icon-emoji"),
      showLauncherLabel: el.getAttribute("data-livechat-show-label"),
      launcherLabel: el.getAttribute("data-livechat-label"),
      panelWidthPx: el.getAttribute("data-livechat-panel-width"),
      panelHeightPx: el.getAttribute("data-livechat-panel-height"),
      panelBorderRadiusPx: el.getAttribute("data-livechat-panel-radius"),
      headerTitle: el.getAttribute("data-livechat-header-title"),
      starterText: el.getAttribute("data-livechat-starter-text"),
      fontFamily: el.getAttribute("data-livechat-font-family"),
      culture: el.getAttribute("data-livechat-culture"),
      theme: el.getAttribute("data-livechat-theme"),
      loadTimeoutMs: el.getAttribute("data-livechat-load-timeout")
    };
    var out = {};
    Object.keys(map).forEach(function (key) {
      if (map[key] != null && map[key] !== "") {
        out[key] = map[key];
      }
    });
    return out;
  }

  function toNumber(value, fallback) {
    var n = Number(value);
    return Number.isFinite(n) ? n : fallback;
  }

  function toBool(value, fallback) {
    if (value == null || value === "") return fallback;
    if (typeof value === "boolean") return value;
    var s = String(value).toLowerCase();
    if (s === "true" || s === "1" || s === "yes") return true;
    if (s === "false" || s === "0" || s === "no") return false;
    return fallback;
  }

  function mergeConfig() {
    var fromAttr = parseJsonAttr(SCRIPT.getAttribute("data-livechat-config"));
    var fromData = readDataOverrides(SCRIPT);
    var fromWindow = normalizeConfigObject(window.SufiLiveChatConfig || {});
    var merged = Object.assign({}, DEFAULTS, fromAttr, fromData, fromWindow);
    merged.embedPalette = SufiLiveChatPalette.paletteFromSources(fromAttr, fromData, fromWindow);

    merged.offsetX = toNumber(merged.offsetX, DEFAULTS.offsetX);
    merged.offsetY = toNumber(merged.offsetY, DEFAULTS.offsetY);
    merged.zIndex = toNumber(merged.zIndex, DEFAULTS.zIndex);
    merged.launcherSizePx = toNumber(merged.launcherSizePx, DEFAULTS.launcherSizePx);
    merged.panelWidthPx = toNumber(merged.panelWidthPx, DEFAULTS.panelWidthPx);
    merged.panelHeightPx = toNumber(merged.panelHeightPx, DEFAULTS.panelHeightPx);
    merged.panelBorderRadiusPx = toNumber(merged.panelBorderRadiusPx, DEFAULTS.panelBorderRadiusPx);
    merged.showLauncherLabel = toBool(merged.showLauncherLabel, DEFAULTS.showLauncherLabel);
    merged.position = String(merged.position || DEFAULTS.position);
    merged.loadTimeoutMs = toNumber(merged.loadTimeoutMs, DEFAULTS.loadTimeoutMs);
    merged.culture =
      merged.culture || document.documentElement.getAttribute("lang") || navigator.language || "en";
    var strings = resolveStrings(merged.culture);
    merged.strings = strings;
    merged.launcherLabel = merged.launcherLabel || strings.launcherLabel;
    merged.headerTitle = merged.headerTitle || strings.headerTitle;
    ["primaryColor", "textColor", "accent", "background", "surface"].forEach(function (key) {
      var sanitized = SufiLiveChatPalette.sanitizeColor(merged[key]);
      merged[key] = sanitized || (key === "primaryColor" || key === "textColor" ? DEFAULTS[key] : null);
    });
    return merged;
  }

  function originOf(url) {
    try {
      return new URL(url, window.location.href).origin;
    } catch (_) {
      return null;
    }
  }

  function positionClass(position) {
    switch (String(position)) {
      case "BottomLeft":
      case "1":
        return "sufi-lc--bl";
      case "TopRight":
      case "2":
        return "sufi-lc--tr";
      case "TopLeft":
      case "3":
        return "sufi-lc--tl";
      default:
        return "sufi-lc--br";
    }
  }

  function resolveAssetBase(scriptEl, hostBase) {
    var src = scriptEl.getAttribute("src") || "";
    if (src) {
      try {
        var url = new URL(src, window.location.href);
        return url.href.replace(/\/js\/livechat-widget\.js(?:\?.*)?$/i, "");
      } catch (_) {}
    }
    return (hostBase || "").replace(/\/+$/, "") +
      "/_content/SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor";
  }

  function ensureCss(assetBase) {
    var id = "sufi-lc-widget-css";
    if (document.getElementById(id)) return;
    var link = document.createElement("link");
    link.id = id;
    link.rel = "stylesheet";
    link.href = assetBase + "/css/livechat-widget.css?v=464";
    document.head.appendChild(link);
  }

  function applyCssVars(root, cfg) {
    root.style.setProperty("--sufi-lc-primary", SufiLiveChatPalette.sanitizeColor(cfg.primaryColor) || DEFAULTS.primaryColor);
    root.style.setProperty("--sufi-lc-text", SufiLiveChatPalette.sanitizeColor(cfg.textColor) || DEFAULTS.textColor);
    root.style.setProperty("--sufi-lc-offset-x", cfg.offsetX + "px");
    root.style.setProperty("--sufi-lc-offset-y", cfg.offsetY + "px");
    root.style.setProperty("--sufi-lc-z", String(cfg.zIndex));
    root.style.setProperty("--sufi-lc-launcher-size", cfg.launcherSizePx + "px");
    root.style.setProperty("--sufi-lc-panel-w", cfg.panelWidthPx + "px");
    root.style.setProperty("--sufi-lc-panel-h", cfg.panelHeightPx + "px");
    root.style.setProperty("--sufi-lc-radius", cfg.panelBorderRadiusPx + "px");
    if (cfg.fontFamily) {
      root.style.setProperty("--sufi-lc-font", cfg.fontFamily);
    }
  }

  function buildChatUrl(base, token, culture, theme, palette) {
    return SufiLiveChatPalette.buildChatUrl(base, token, culture, theme, palette);
  }

  var base = (SCRIPT.getAttribute("data-livechat-base") || "").trim();
  var token = (SCRIPT.getAttribute("data-livechat-token") || "").trim();
  if (!base || !token) {
    console.warn("[SufiLiveChat] Missing data-livechat-base or data-livechat-token.");
    return;
  }

  var cfg = mergeConfig();
  var assetBase = resolveAssetBase(SCRIPT, base);
  ensureCss(assetBase);

  function mount() {
    if (document.getElementById("sufi-lc-root")) {
      return;
    }

    var root = document.createElement("div");
    root.id = "sufi-lc-root";
    root.className = positionClass(cfg.position);
    applyCssVars(root, cfg);

    if (cfg.customCss) {
      var style = document.createElement("style");
      style.setAttribute("data-sufi-lc-custom", "1");
      style.textContent = String(cfg.customCss);
      root.appendChild(style);
    }

    var teaser = null;
    if (cfg.starterText) {
      teaser = document.createElement("div");
      teaser.className = "sufi-lc-teaser";
      teaser.textContent = String(cfg.starterText);
      root.appendChild(teaser);
    }

    var launcher = document.createElement("button");
    launcher.type = "button";
    launcher.className = "sufi-lc-launcher" + (cfg.showLauncherLabel ? " sufi-lc-launcher--labeled" : "");
    launcher.setAttribute("aria-label", cfg.launcherLabel);
    launcher.title = cfg.launcherLabel;

    var icon = document.createElement("span");
    icon.className = "sufi-lc-launcher-icon";
    if (cfg.launcherIconUrl) {
      var img = document.createElement("img");
      img.src = String(cfg.launcherIconUrl);
      img.alt = "";
      icon.appendChild(img);
    } else {
      icon.textContent = cfg.launcherIconEmoji || DEFAULTS.launcherIconEmoji;
    }
    launcher.appendChild(icon);

    if (cfg.showLauncherLabel) {
      var label = document.createElement("span");
      label.textContent = cfg.launcherLabel;
      launcher.appendChild(label);
    }

    var panel = document.createElement("div");
    panel.className = "sufi-lc-panel";
    panel.hidden = true;

    var bar = document.createElement("div");
    bar.className = "sufi-lc-panel-bar";
    var title = document.createElement("span");
    title.textContent = cfg.headerTitle;
    var closeBtn = document.createElement("button");
    closeBtn.type = "button";
    closeBtn.setAttribute("aria-label", cfg.strings.close);
    closeBtn.title = cfg.strings.close;
    closeBtn.textContent = "✕";
    bar.appendChild(title);
    bar.appendChild(closeBtn);

    var loading = document.createElement("div");
    loading.className = "sufi-lc-loading";
    loading.setAttribute("role", "status");
    loading.setAttribute("aria-live", "polite");
    var spinner = document.createElement("span");
    spinner.className = "sufi-lc-spinner";
    spinner.setAttribute("aria-hidden", "true");
    var loadingText = document.createElement("span");
    loadingText.textContent = cfg.strings.loading;
    loading.appendChild(spinner);
    loading.appendChild(loadingText);

    var errorBox = document.createElement("div");
    errorBox.className = "sufi-lc-error";
    errorBox.setAttribute("role", "alert");
    errorBox.hidden = true;
    var errorText = document.createElement("p");
    errorText.textContent = cfg.strings.error;
    var retryBtn = document.createElement("button");
    retryBtn.type = "button";
    retryBtn.className = "sufi-lc-retry";
    retryBtn.textContent = cfg.strings.retry;
    errorBox.appendChild(errorText);
    errorBox.appendChild(retryBtn);

    var frame = document.createElement("iframe");
    frame.className = "sufi-lc-frame";
    frame.title = cfg.headerTitle;
    frame.setAttribute("allow", "clipboard-write; fullscreen");
    frame.setAttribute("allowfullscreen", "");
    frame.hidden = true;

    panel.appendChild(bar);
    panel.appendChild(loading);
    panel.appendChild(errorBox);
    panel.appendChild(frame);
    root.appendChild(launcher);
    root.appendChild(panel);
    document.body.appendChild(root);

    var frameOrigin = originOf(base);
    var state = "idle"; // idle | loading | ready | error
    var timeoutId = null;

    function clearLoadTimeout() {
      if (timeoutId) {
        clearTimeout(timeoutId);
        timeoutId = null;
      }
    }

    function showReady() {
      clearLoadTimeout();
      state = "ready";
      loading.hidden = true;
      loading.style.display = "none";
      errorBox.hidden = true;
      frame.hidden = false;
      // Single header: the iframe renders the team header with its own close button.
      bar.hidden = true;
      panel.classList.add("sufi-lc-panel--ready");
    }

    function showError() {
      clearLoadTimeout();
      state = "error";
      loading.hidden = true;
      loading.style.display = "none";
      frame.hidden = true;
      bar.hidden = false;
      errorBox.hidden = false;
      panel.classList.remove("sufi-lc-panel--ready");
    }

    function startLoad() {
      state = "loading";
      bar.hidden = false;
      errorBox.hidden = true;
      loading.hidden = false;
      loading.style.display = "";
      frame.hidden = true;
      clearLoadTimeout();
      timeoutId = setTimeout(function () {
        if (state === "loading") {
          showError();
        }
      }, cfg.loadTimeoutMs);
      // Reassigning src reloads the iframe on retry.
      frame.src = buildChatUrl(base, token, cfg.culture, cfg.theme, cfg.embedPalette);
    }

    window.addEventListener("message", function (event) {
      if (!event || event.source !== frame.contentWindow) return;
      if (frameOrigin && event.origin !== frameOrigin) return;
      var type = event.data && typeof event.data === "object" ? event.data.type : event.data;
      if (type === MSG_READY && state !== "ready") {
        showReady();
      } else if (type === MSG_CLOSE) {
        closePanel();
      } else if (type === MSG_EXPAND) {
        setHostExpanded(true);
      } else if (type === MSG_COLLAPSE) {
        setHostExpanded(false);
      }
    });

    var scrollLock = null;

    function lockPageScroll(on) {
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

    function setHostExpanded(expanded) {
      root.classList.toggle("sufi-lc-root--expanded", !!expanded);
      lockPageScroll(!!expanded);
      try {
        if (frame.contentWindow) {
          frame.contentWindow.postMessage(
            { type: MSG_EXPAND_ACK, expanded: !!expanded },
            frameOrigin || "*");
        }
      } catch (_) {}
    }

    function openPanel() {
      panel.hidden = false;
      launcher.hidden = true;
      if (teaser) teaser.hidden = true;

      if (state === "idle") {
        startLoad();
      }
    }

    function closePanel() {
      setHostExpanded(false);
      panel.hidden = true;
      launcher.hidden = false;
      if (teaser) teaser.hidden = false;
    }

    launcher.addEventListener("click", openPanel);
    if (teaser) {
      teaser.style.cursor = "pointer";
      teaser.addEventListener("click", openPanel);
    }
    closeBtn.addEventListener("click", closePanel);
    retryBtn.addEventListener("click", startLoad);

    window.SufiLiveChat = window.SufiLiveChat || {};
    window.SufiLiveChat.open = openPanel;
    window.SufiLiveChat.close = closePanel;
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", mount);
  } else {
    mount();
  }
})();
