// Ticketing composer interop — mirrors chat inbox attach (popover + FileReader, not Blazor InputFile).

const MODULE_VERSION = "ticketing-composer-v1";
const LOG_PREFIX = "[ticketing-composer]";

function log(...args) {
  console.debug(LOG_PREFIX, ...args);
}

function logError(label, error) {
  console.error(LOG_PREFIX, label, error);
}

console.info(`${LOG_PREFIX} module loaded (version=${MODULE_VERSION})`);

function getDirection(element) {
  if (element && typeof getComputedStyle === "function") {
    const direction = getComputedStyle(element).direction;
    if (direction === "rtl" || direction === "ltr") {
      return direction;
    }
  }

  const rootDir = document.documentElement.getAttribute("dir");
  if (rootDir === "rtl" || rootDir === "ltr") {
    return rootDir;
  }

  return getComputedStyle(document.documentElement).direction || "ltr";
}

function isRtl(element) {
  return getDirection(element) === "rtl";
}

function clearHorizontalPosition(popover) {
  popover.style.left = "";
  popover.style.right = "";
  popover.style.insetInlineStart = "";
  popover.style.insetInlineEnd = "";
}

function createsFixedContainingBlock(style) {
  if (!style) {
    return false;
  }

  const willChange = String(style.willChange || "")
    .split(",")
    .map((part) => part.trim());
  if (style.transform !== "none") {
    return true;
  }
  if (style.perspective !== "none") {
    return true;
  }
  if (style.filter !== "none") {
    return true;
  }
  if (style.backdropFilter && style.backdropFilter !== "none") {
    return true;
  }
  if (style.webkitBackdropFilter && style.webkitBackdropFilter !== "none") {
    return true;
  }
  if (willChange.some((part) => part === "transform" || part === "perspective" || part === "filter" || part === "backdrop-filter")) {
    return true;
  }

  return /(paint|layout|strict|content)/.test(style.contain || "");
}

function getFixedContainingBlockRect(element) {
  let parent = element ? element.parentElement : null;
  while (parent && parent !== document.documentElement && parent !== document.body) {
    if (createsFixedContainingBlock(getComputedStyle(parent))) {
      return parent.getBoundingClientRect();
    }
    parent = parent.parentElement;
  }

  return {
    left: 0,
    top: 0,
    right: window.innerWidth,
    bottom: window.innerHeight,
    width: window.innerWidth,
    height: window.innerHeight,
  };
}

function applyHorizontalPosition(popover, rect, padding, rtl, container) {
  clearHorizontalPosition(popover);

  if (rtl) {
    popover.style.right = `${container.right - rect.right + padding}px`;
  } else {
    popover.style.left = `${rect.left - container.left + padding}px`;
  }
}

function clampHorizontalPosition(popover, rtl, container, edgePadding) {
  const width = popover.offsetWidth;
  if (!width) {
    return;
  }

  const maxInset = Math.max(container.width - width - edgePadding, edgePadding);

  if (rtl) {
    const current = parseFloat(popover.style.right) || 0;
    popover.style.right = `${Math.min(Math.max(current, edgePadding), maxInset)}px`;
    return;
  }

  const current = parseFloat(popover.style.left) || 0;
  popover.style.left = `${Math.min(Math.max(current, edgePadding), maxInset)}px`;
}

export function positionOverlayPopover(anchor, popover, shell, mode) {
  if (!anchor || !popover) {
    return;
  }

  const gap = 8;
  const edgePadding = 8;
  const anchorRect = anchor.getBoundingClientRect();
  const shellRect =
    shell && typeof shell.getBoundingClientRect === "function"
      ? shell.getBoundingClientRect()
      : null;
  const bounds = shellRect ?? anchorRect;
  const container = getFixedContainingBlockRect(popover);
  const rtl = isRtl(anchor || shell);
  const alignMode = mode === "shell" ? "shell" : "anchor";
  const alignRect = alignMode === "shell" ? bounds : anchorRect;
  const inlinePadding = alignMode === "shell" ? edgePadding : 0;

  popover.style.position = "fixed";
  popover.style.zIndex = "2000";
  popover.style.margin = "0";
  popover.style.top = "auto";
  popover.style.bottom = `${container.bottom - anchorRect.top + gap}px`;
  applyHorizontalPosition(popover, alignRect, inlinePadding, rtl, container);
  popover.setAttribute("dir", rtl ? "rtl" : "ltr");

  if (alignMode === "shell") {
    popover.style.maxWidth = `${Math.max(bounds.width - edgePadding * 2, 160)}px`;
  } else {
    popover.style.maxWidth = "";
  }

  clampHorizontalPosition(popover, rtl, container, edgePadding);
}

/**
 * Read selected files as base64 (browser FileReader — does not use Blazor BrowserFileStream).
 */
export async function readInputFiles(input) {
  log("readInputFiles()", { hasInput: !!input, fileCount: input?.files?.length ?? 0 });

  if (!input || !input.files || input.files.length === 0) {
    return [];
  }

  try {
    const files = Array.from(input.files);
    const payloads = await Promise.all(files.map(readFileAsPayload));
    input.value = "";
    log("readInputFiles() done", { count: payloads.length });
    return payloads;
  } catch (error) {
    logError("readInputFiles() failed", error);
    throw error;
  }
}

function readFileAsPayload(file) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      resolve({
        name: file.name,
        type: file.type || "application/octet-stream",
        base64: extractBase64(reader.result),
      });
    };
    reader.onerror = () => {
      reject(reader.error ?? new Error("Failed to read file."));
    };
    reader.readAsDataURL(file);
  });
}

function extractBase64(dataUrl) {
  if (typeof dataUrl !== "string") {
    return "";
  }
  const comma = dataUrl.indexOf(",");
  return comma >= 0 ? dataUrl.slice(comma + 1) : dataUrl;
}
