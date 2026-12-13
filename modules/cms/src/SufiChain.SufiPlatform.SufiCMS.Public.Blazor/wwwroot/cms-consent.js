// SufiCMS cookie.consent block: reveals the banner until the visitor chooses, then stores the choice.
(function () {
  "use strict";

  var cookieName = "sufi_cms_consent";

  function readChoice() {
    var match = document.cookie.match(new RegExp("(?:^|; )" + cookieName + "=([^;]*)"));
    return match ? decodeURIComponent(match[1]) : null;
  }

  function store(choice) {
    var secure = window.location.protocol === "https:" ? "; Secure" : "";
    document.cookie = cookieName + "=" + choice + "; Max-Age=" + 60 * 60 * 24 * 365 + "; Path=/; SameSite=Lax" + secure;
    document.dispatchEvent(new CustomEvent("sufi-cms-consent", { detail: { choice: choice } }));
  }

  function init() {
    var banners = document.querySelectorAll("[data-cms-cookie-consent]");
    if (!banners.length || readChoice()) {
      return;
    }

    Array.prototype.forEach.call(banners, function (banner) {
      banner.hidden = false;
      banner.addEventListener("click", function (event) {
        var button = event.target.closest("[data-cms-consent]");
        if (!button) {
          return;
        }

        store(button.getAttribute("data-cms-consent") === "granted" ? "granted" : "denied");
        Array.prototype.forEach.call(banners, function (b) {
          b.hidden = true;
        });
      });
    });
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
})();
