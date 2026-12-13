// Places the language popover under the globe. Light dismiss and Escape are built into the popover.
(function () {
  "use strict";

  if (window.__cmsLanguageSwitcher) {
    return;
  }

  window.__cmsLanguageSwitcher = true;

  document.addEventListener("toggle", function (event) {
    var panel = event.target;
    if (!panel.classList || !panel.classList.contains("cms-language-switcher__panel")) {
      return;
    }

    if (event.newState !== "open") {
      panel.style.top = "";
      panel.style.left = "";
      panel.style.right = "";
      return;
    }

    var button = document.querySelector("[popovertarget=\"" + panel.id + "\"]");
    if (!button) {
      return;
    }

    var rect = button.getBoundingClientRect();
    var site = document.querySelector(".cms-site");
    var rtl = site && getComputedStyle(site).direction === "rtl";
    panel.style.position = "fixed";
    panel.style.margin = "0";
    panel.style.inset = "auto";
    panel.style.top = Math.round(rect.bottom + 8) + "px";
    if (rtl) {
      panel.style.left = Math.round(rect.left) + "px";
      panel.style.right = "auto";
    } else {
      panel.style.left = "auto";
      panel.style.right = Math.round(window.innerWidth - rect.right) + "px";
    }
  }, true);
})();
