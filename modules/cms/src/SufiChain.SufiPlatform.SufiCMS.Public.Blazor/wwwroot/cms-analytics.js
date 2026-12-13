// SufiCMS page analytics for static pages. Configuration comes from the script tag's data attributes:
// data-page-id, data-culture, data-endpoint, data-consent-required ("true" when the cookie.consent block gates tracking).
(function () {
  "use strict";

  var script = document.currentScript;
  if (!script || window.__sufiCmsAnalytics) {
    return;
  }

  window.__sufiCmsAnalytics = true;

  var config = {
    pageId: script.getAttribute("data-page-id") || null,
    culture: script.getAttribute("data-culture") || null,
    endpoint: script.getAttribute("data-endpoint") || "/api/cms/public/analytics/capture",
    consentRequired: script.getAttribute("data-consent-required") === "true"
  };

  var consentCookie = "sufi_cms_consent";
  var started = false;
  var maxScroll = 0;
  var scrollTimer = 0;

  function readCookie(name) {
    var match = document.cookie.match(new RegExp("(?:^|; )" + name.replace(/[.$?*|{}()[\]\\/+^]/g, "\\$&") + "=([^;]*)"));
    return match ? decodeURIComponent(match[1]) : null;
  }

  function hasConsent() {
    return !config.consentRequired || readCookie(consentCookie) === "granted";
  }

  function sessionKey() {
    try {
      var key = window.sessionStorage.getItem("sufi-cms-session");
      if (!key) {
        key = Math.random().toString(36).slice(2) + Date.now().toString(36);
        window.sessionStorage.setItem("sufi-cms-session", key);
      }

      return key;
    } catch (e) {
      return null;
    }
  }

  function send(type, extra) {
    var body = {
      pageId: config.pageId,
      route: window.location.pathname,
      type: type,
      culture: config.culture,
      referrer: document.referrer || null,
      sessionKey: sessionKey()
    };

    for (var name in extra) {
      if (Object.prototype.hasOwnProperty.call(extra, name)) {
        body[name] = extra[name];
      }
    }

    var headers = { "Content-Type": "application/json" };
    var xsrf = script.getAttribute("data-request-verification-token") || readCookie("XSRF-TOKEN");
    if (xsrf) {
      headers.RequestVerificationToken = xsrf;
    }

    try {
      window.fetch(config.endpoint, {
        method: "POST",
        headers: headers,
        body: JSON.stringify(body),
        credentials: "same-origin",
        keepalive: true
      }).catch(function () { });
    } catch (e) {
      // Analytics must never break the page.
    }
  }

  function onClick(event) {
    var target = event.target && event.target.closest
      ? event.target.closest("[data-cms-analytics-key], a, button")
      : null;
    if (!target) {
      return;
    }

    var section = target.closest("[data-cms-section]");
    var key = target.getAttribute("data-cms-analytics-key")
      || target.getAttribute("href")
      || (target.textContent || "").trim()
      || target.tagName;
    if (section) {
      key = section.getAttribute("data-cms-section") + ":" + key;
    }

    send(1, { trackKey: key.slice(0, 256) });
  }

  function onScroll() {
    var height = document.documentElement.scrollHeight - window.innerHeight;
    if (height <= 0) {
      return;
    }

    var depth = Math.min(100, Math.round((window.scrollY / height) * 100));
    if (depth <= maxScroll || depth < 25) {
      return;
    }

    maxScroll = depth;
    window.clearTimeout(scrollTimer);
    scrollTimer = window.setTimeout(function () {
      send(2, { scrollDepth: maxScroll });
    }, 500);
  }

  function start() {
    if (started || !hasConsent()) {
      return;
    }

    started = true;
    send(0, {});
    document.addEventListener("click", onClick, true);
    window.addEventListener("scroll", onScroll, { passive: true });
  }

  document.addEventListener("sufi-cms-consent", start);
  start();
})();
