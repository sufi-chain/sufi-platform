// Shared keyboard inset. Same 150px threshold as hooshvare-assistant-safe-area.js.
// Sets --sufi-keyboard-inset on the document root. Desktop and a closed keyboard stay at 0.

const keyboardInsetMinPx = 150;
let installed = false;

export function keyboardInsetPx() {
  const viewport = window.visualViewport;
  if (!viewport || window.innerWidth > 768) {
    return 0;
  }

  const overlap = window.innerHeight - viewport.height - viewport.offsetTop;
  if (!Number.isFinite(overlap) || overlap < keyboardInsetMinPx) {
    return 0;
  }

  return Math.round(overlap);
}

export function installKeyboardInset() {
  if (installed || typeof document === "undefined") {
    return;
  }

  installed = true;

  function apply() {
    document.documentElement.style.setProperty("--sufi-keyboard-inset", keyboardInsetPx() + "px");
  }

  apply();
  window.addEventListener("orientationchange", apply);
  if (window.visualViewport) {
    window.visualViewport.addEventListener("resize", apply);
    window.visualViewport.addEventListener("scroll", apply);
  }
}
