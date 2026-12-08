/* =========================================================
   theme.js — Light / Dark mode toggle
   ---------------------------------------------------------
   The initial theme is set by the tiny inline script in the
   <head> of base.html (before the CSS loads, to avoid the
   flash of the wrong theme). This file handles everything
   that happens after that:

   - toggling via any element with [data-theme-toggle]
   - saving the choice in localStorage ("Aiodesk-theme")
   - following the OS theme until the user picks one manually
   - keeping several open tabs in sync
   - keeping aria attributes of the toggle button up to date
   - firing a "themechange" event (useful for redrawing charts)

   Load it with:  <script src=".../theme.js" defer></script>
   ========================================================= */

(function () {
  "use strict";

  var STORAGE_KEY = "Aiodesk-theme";
  var THEMES = ["light", "dark"];
  var root = document.documentElement;
  var media = window.matchMedia
    ? window.matchMedia("(prefers-color-scheme: dark)")
    : null;

  /* ---------- storage (safe: can throw in private mode) ---------- */

  function readStored() {
    try {
      var value = localStorage.getItem(STORAGE_KEY);
      return THEMES.indexOf(value) !== -1 ? value : null;
    } catch (e) {
      return null;
    }
  }

  function writeStored(theme) {
    try {
      localStorage.setItem(STORAGE_KEY, theme);
    } catch (e) {
      /* ignore: the theme still applies for this page view */
    }
  }

  /* ---------- helpers ---------- */

  function systemTheme() {
    return media && media.matches ? "dark" : "light";
  }

  function currentTheme() {
    var attr = root.getAttribute("data-theme");
    return THEMES.indexOf(attr) !== -1 ? attr : readStored() || systemTheme();
  }

  function syncToggles(theme) {
    var buttons = document.querySelectorAll("[data-theme-toggle]");
    var isDark = theme === "dark";
    for (var i = 0; i < buttons.length; i++) {
      buttons[i].setAttribute("aria-pressed", String(isDark));
      buttons[i].setAttribute(
        "aria-label",
        isDark ? "تغییر به تم روشن" : "تغییر به تم تاریک",
      );
      buttons[i].setAttribute(
        "title",
        isDark ? "تغییر به تم روشن" : "تغییر به تم تاریک",
      );
    }
  }

  /* ---------- core ---------- */

  function applyTheme(theme, persist) {
    if (THEMES.indexOf(theme) === -1) return;

    var changed = root.getAttribute("data-theme") !== theme;
    root.setAttribute("data-theme", theme);
    if (persist) writeStored(theme);
    syncToggles(theme);

    if (changed) {
      document.dispatchEvent(
        new CustomEvent("themechange", { detail: { theme: theme } }),
      );
    }
  }

  function toggleTheme() {
    applyTheme(currentTheme() === "dark" ? "light" : "dark", true);
  }

  /* ---------- events ---------- */

  // Delegated click: works even if the button is added later.
  document.addEventListener("click", function (event) {
    var target = event.target;
    if (target && target.closest && target.closest("[data-theme-toggle]")) {
      toggleTheme();
    }
  });

  // Follow the OS theme only while the user has not chosen manually.
  if (media) {
    var onSystemChange = function (event) {
      if (!readStored()) applyTheme(event.matches ? "dark" : "light", false);
    };
    if (media.addEventListener)
      media.addEventListener("change", onSystemChange);
    else if (media.addListener) media.addListener(onSystemChange); // old Safari
  }

  // Another tab changed the theme.
  window.addEventListener("storage", function (event) {
    if (event.key !== STORAGE_KEY) return;
    var next =
      THEMES.indexOf(event.newValue) !== -1 ? event.newValue : systemTheme();
    applyTheme(next, false);
  });

  /* ---------- init ---------- */

  // Make sure data-theme exists even if the <head> snippet is missing.
  if (THEMES.indexOf(root.getAttribute("data-theme")) === -1) {
    root.setAttribute("data-theme", readStored() || systemTheme());
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", function () {
      syncToggles(currentTheme());
    });
  } else {
    syncToggles(currentTheme());
  }

  /* ---------- public API (optional) ---------- */

  window.AiodeskTheme = {
    get: currentTheme,
    set: function (theme) {
      applyTheme(theme, true);
    },
    toggle: toggleTheme,
  };
})();
