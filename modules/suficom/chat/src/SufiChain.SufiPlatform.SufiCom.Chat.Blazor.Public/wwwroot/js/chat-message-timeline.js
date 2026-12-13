// Chat message timeline interop — auto-scroll behavior.
//
// The scroll element is not always the messages container itself: some hosts
// (e.g. the visitor chat shell) let a parent element scroll while the timeline's
// inner messages container is overflow:visible. To stay correct everywhere we
// scroll the element when it is itself scrollable, otherwise its nearest
// scrollable ancestor.
//
// Stick-to-bottom: once the user is near the bottom, MutationObserver keeps them
// pinned while tall AI/markdown content grows. scrollToBottomIfNear alone fails
// for tall new bubbles because distanceFromBottom is measured AFTER the DOM
// already grew past the threshold.
//
// Bump MODULE_VERSION whenever this file changes so browsers do not serve a
// stale cached ES module (the version is mirrored in the ?v= cache-bust query
// configured in ChatMessageTimelineJsInterop).

import { installKeyboardInset } from "./sufi-keyboard-inset.js";

const MODULE_VERSION = "chat-message-timeline-v2";
installKeyboardInset();
console.info(`[chat-message-timeline] module loaded (version=${MODULE_VERSION})`);

const stickState = new WeakMap();

function isElement(el) {
  return !!el && typeof el === "object" && el.nodeType === 1;
}

function isScrollable(el) {
  if (!isElement(el) || el === document.body || el === document.documentElement) {
    return false;
  }
  var style = getComputedStyle(el);
  if (style.overflowY === "hidden" || style.overflowY === "visible") {
    return false;
  }
  return el.scrollHeight - el.clientHeight > 1;
}

function resolveScrollElement(element) {
  if (!isElement(element)) {
    return null;
  }
  if (isScrollable(element)) {
    return element;
  }
  var node = element.parentElement;
  while (node) {
    // A history drawer is a dialog. Scrolling past it moves the page behind the drawer.
    if (node.tagName === "DIALOG") {
      return isScrollable(node) ? node : null;
    }
    if (isScrollable(node)) {
      return node;
    }
    node = node.parentElement;
  }
  // First layout has no overflow yet. Keep this element so the first overflow can pin.
  return element;
}

function distanceFromBottom(target) {
  return target.scrollHeight - target.scrollTop - target.clientHeight;
}

function pinBottom(target) {
  target.scrollTop = target.scrollHeight;
}

function schedulePin(target) {
  requestAnimationFrame(function () {
    pinBottom(target);
    requestAnimationFrame(function () {
      pinBottom(target);
    });
  });
}

/**
 * Watch the messages container for DOM growth and keep the viewport pinned
 * while the user remains near the bottom (ChatGPT-style stick-to-bottom).
 */
export function ensureAutoScroll(element, thresholdPx) {
  if (!isElement(element) || stickState.has(element)) {
    return;
  }

  var target = resolveScrollElement(element) || element;
  var threshold = typeof thresholdPx === "number" && thresholdPx >= 0 ? thresholdPx : 140;
  var state = {
    stick: true,
    threshold: threshold,
    target: target,
    raf: 0,
    mo: null,
    onScroll: null
  };

  state.onScroll = function () {
    state.stick = distanceFromBottom(state.target) <= state.threshold;
  };
  state.target.addEventListener("scroll", state.onScroll, { passive: true });

  state.mo = new MutationObserver(function () {
    // Re-resolve in case layout changed which ancestor scrolls.
    var next = resolveScrollElement(element) || element;
    if (next !== state.target) {
      state.target.removeEventListener("scroll", state.onScroll);
      state.target = next;
      state.target.addEventListener("scroll", state.onScroll, { passive: true });
    }

    // userScrolledUp_newMessage_doesNotYank
    if (!state.stick) {
      return;
    }
    // firstOverflow_notScrolledUp_pinsToNewest


    if (state.raf) {
      cancelAnimationFrame(state.raf);
    }
    state.raf = requestAnimationFrame(function () {
      state.raf = 0;
      schedulePin(state.target);
    });
  });

  state.mo.observe(element, {
    childList: true,
    subtree: true,
    characterData: true
  });

  // orientationChange_atBottom_keepsNewestInView — only while already near the bottom.
  state.onViewport = function () {
    if (!state.stick) {
      return;
    }
    schedulePin(state.target);
  };
  window.addEventListener("orientationchange", state.onViewport);
  if (window.visualViewport) {
    window.visualViewport.addEventListener("resize", state.onViewport);
  }

  stickState.set(element, state);
}

export function disposeAutoScroll(element) {
  if (!isElement(element)) {
    return;
  }
  var state = stickState.get(element);
  if (!state) {
    return;
  }
  if (state.mo) {
    state.mo.disconnect();
  }
  if (state.onScroll && state.target) {
    state.target.removeEventListener("scroll", state.onScroll);
  }
  if (state.onViewport) {
    window.removeEventListener("orientationchange", state.onViewport);
    if (window.visualViewport) {
      window.visualViewport.removeEventListener("resize", state.onViewport);
    }
  }
  if (state.raf) {
    cancelAnimationFrame(state.raf);
  }
  stickState.delete(element);
}

// Scrolls to the newest message only when the user is already near the bottom,
// so reading history is never interrupted.
// previousScrollHeight compensates for content already appended this render:
// without it, a tall new bubble makes distanceFromBottom > threshold even when
// the user was pinned before the message arrived.
export function scrollToBottomIfNear(element, thresholdPx, previousScrollHeight) {
  var target = resolveScrollElement(element);
  if (!target) {
    return;
  }

  var state = stickState.get(element);
  if (state && state.stick) {
    state.stick = true;
    schedulePin(target);
    return;
  }

  var threshold = typeof thresholdPx === "number" && thresholdPx >= 0 ? thresholdPx : 120;
  var growth =
    typeof previousScrollHeight === "number" && previousScrollHeight >= 0
      ? Math.max(0, target.scrollHeight - previousScrollHeight)
      : 0;
  var distance = distanceFromBottom(target);
  var distanceBeforeGrowth = distance - growth;

  if (distanceBeforeGrowth > threshold) {
    return;
  }

  if (state) {
    state.stick = true;
  }
  schedulePin(target);
}

// Forces a scroll to the newest message regardless of position.
// Used on initial load so the conversation opens at the end, not the start.
export function scrollToBottom(element) {
  var target = resolveScrollElement(element);
  if (!target) {
    return;
  }
  var state = stickState.get(element);
  if (state) {
    state.stick = true;
  }
  pinBottom(target);
  schedulePin(target);
}

export function getScrollMetrics(element) {
  var target = resolveScrollElement(element);
  if (!target) {
    return {
      scrollHeight: 0,
      scrollTop: 0,
      clientHeight: 0,
      distanceFromBottom: 0
    };
  }
  return {
    scrollHeight: target.scrollHeight,
    scrollTop: target.scrollTop,
    clientHeight: target.clientHeight,
    distanceFromBottom: distanceFromBottom(target)
  };
}
