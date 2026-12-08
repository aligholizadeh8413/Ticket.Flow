/* AioDesk navigation. Logout remains handled by the existing logout-modal.js. */
document.addEventListener("DOMContentLoaded", () => {
  const shell = document.getElementById("appNavShell");
  if (!shell) return;
  const root = document.documentElement;
  const primary = shell.querySelector(".an-primary");
  const pin = document.getElementById("anPinButton");
  const fa = root.lang === "fa";
  let pinned = root.dataset.navPinned === "true";
  let suppressHover = false;
  function peek(open) {
    root.dataset.navPeek = String(open && !pinned);
  }
  function setPin(value, persist = true) {
    pinned = value;
    root.dataset.navPinned = String(value);
    peek(false);
    if (pin) {
      pin.setAttribute("aria-pressed", String(value));
      const text = value ? (fa ? "بستن منو" : "Unpin navigation") : (fa ? "باز نگه‌داشتن منو" : "Pin navigation");
      pin.title = text;
      pin.setAttribute("aria-label", text);
    }
    if (persist) {
      try { localStorage.setItem("Aiodesk-sidebar-pinned", value ? "1" : "0"); } catch (_) {}
    }
  }
  setPin(pinned, false);
  pin?.addEventListener("click", () => {
    const closing = pinned;
    suppressHover = closing;
    setPin(!pinned);
    if (closing) pin.blur();
  });
  // Only actual mouse movement opens it: no automatic expansion on page load.
  primary.addEventListener("pointermove", e => {
    if (e.pointerType === "mouse" && !suppressHover) peek(true);
  });
  primary.addEventListener("pointerleave", () => {
    suppressHover = false;
    peek(false);
  });
  let keyboard = false;
  document.addEventListener("keydown", e => {
    if (e.key === "Tab") keyboard = true;
  });
  document.addEventListener("pointerdown", () => { keyboard = false; });
  primary.addEventListener("focusin", () => {
    if (keyboard) { suppressHover = false; peek(true); }
  });
  primary.addEventListener("focusout", () => {
    queueMicrotask(() => {
      if (!primary.contains(document.activeElement)) peek(false);
    });
  });
  // Do not carry a temporary hover state into a new document or the back cache.
  shell.addEventListener("click", e => {
    const link = e.target.closest("a[href]");
    if (link && link.getAttribute("href") !== "/logout" && !link.dataset.settingsNav) {
      suppressHover = true;
    }
  });
  window.addEventListener("pageshow", () => {
    let stored = pinned;
    try { stored = localStorage.getItem("Aiodesk-sidebar-pinned") === "1"; } catch (_) {}
    setPin(stored, false);
    suppressHover = false;
  });
  requestAnimationFrame(() => requestAnimationFrame(() => root.classList.add("an-ready")));
});
