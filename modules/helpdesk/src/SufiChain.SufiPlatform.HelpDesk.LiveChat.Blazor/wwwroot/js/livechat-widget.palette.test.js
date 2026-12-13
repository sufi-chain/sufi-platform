"use strict";

const assert = require("assert");
const palette = require("./livechat-widget.js");

function mergeConfig_ParsesPaletteFromDataLivechatConfig() {
  const parsed = palette.paletteFromSources(
    {
      primaryColor: "#7c3aed",
      accent: "#22d3ee",
      background: "#050712",
      surface: "rgba(255, 255, 255, 0.06)",
      theme: "dark"
    },
    {},
    {});
  assert.strictEqual(parsed.primaryColor, "#7c3aed");
  assert.strictEqual(parsed.accent, "#22d3ee");
  assert.strictEqual(parsed.background, "#050712");
  assert.strictEqual(parsed.surface, "rgba(255, 255, 255, 0.06)");
}

function sanitizeColor_AcceptsHexAndRgb() {
  assert.strictEqual(palette.sanitizeColor("#7C3AED"), "#7c3aed");
  assert.strictEqual(palette.sanitizeColor("#fff"), "#fff");
  assert.strictEqual(palette.sanitizeColor("rgb(124, 58, 237)"), "rgb(124, 58, 237)");
  assert.strictEqual(palette.sanitizeColor("rgba(255, 255, 255, 0.06)"), "rgba(255, 255, 255, 0.06)");
}

function sanitizeColor_RejectsCssInjection() {
  ["red;}body{display:none", "url(x)", "var(--x)", "expression(1)", "rgb(999, 0, 0)"].forEach(function (value) {
    assert.strictEqual(palette.sanitizeColor(value), null, value);
  });
}

function buildChatUrl_AddsOnlySanitizedPalette() {
  const url = palette.buildChatUrl("https://host.example", "tok", "fa", "dark", {
    primaryColor: "#7c3aed",
    accent: "red;}body{display:none",
    background: "#050712"
  });
  assert.ok(url.includes("lcPrimary=" + encodeURIComponent("#7c3aed")), url);
  assert.ok(url.includes("lcBg=" + encodeURIComponent("#050712")), url);
  assert.ok(url.includes("theme=dark"), url);
  assert.ok(!url.includes("lcAccent"), url);
  assert.ok(!url.includes("display:none"), url);
}

function buildChatUrl_NoPalette_UnchangedFromToday() {
  const url = palette.buildChatUrl("https://host.example/", "tok", "en", null, {});
  assert.strictEqual(url, "https://host.example/support/chat?embedToken=tok&embed=1&culture=en");
}

[
  mergeConfig_ParsesPaletteFromDataLivechatConfig,
  sanitizeColor_AcceptsHexAndRgb,
  sanitizeColor_RejectsCssInjection,
  buildChatUrl_AddsOnlySanitizedPalette,
  buildChatUrl_NoPalette_UnchangedFromToday
].forEach(function (test) {
  test();
});

console.log("livechat palette tests passed");
