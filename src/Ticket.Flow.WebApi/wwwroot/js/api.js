"use strict";

const HelpDesk = {
  async request(path, method = "GET", data, allowUnauthorized = false) {
    try {
      const headers = { Accept: "application/json" };
      if (method !== "GET") {
        const { token } = await HelpDesk.request("/api/auth/csrf");
        headers["X-CSRF-TOKEN"] = token;
      }
      if (data !== undefined) headers["Content-Type"] = "application/json";
      const response = await fetch(path, {
        method, headers, credentials: "same-origin",
        body: data === undefined ? undefined : JSON.stringify(data)
      });
      if (response.status === 401 && !allowUnauthorized) location.assign("/login");
      if (response.status === 204) return null;
      const result = await response.json().catch(() => null);
      if (!response.ok) {
        const fields = Object.keys(result?.errors ?? {}).filter(key => key && !key.startsWith("$"));
        const labels = { title: "عنوان", description: "توضیحات", password: "رمز عبور", username: "نام کاربری", fullName: "نام کامل", site: "واحد سازمانی", newPassword: "رمز عبور جدید" };
        const hint = fields.map(key => labels[key[0].toLowerCase() + key.slice(1)]).filter(Boolean).join("، ");
        throw new Error(result?.detail ?? (hint ? `فیلدهای نامعتبر: ${hint}` : result?.title) ?? "انجام درخواست ممکن نبود.");
      }
      return result;
    } catch (error) {
      if (error instanceof TypeError) throw new Error("ارتباط با سرور برقرار نشد.");
      throw error;
    }
  },

  element(tag, text, className = "") {
    const element = document.createElement(tag);
    element.textContent = text ?? "—";
    if (className) element.className = className;
    return element;
  },

  message(element, value) {
    element.textContent = value ?? "";
    element.hidden = !value;
  }
};

document.addEventListener("click", event => {
  const close = event.target.closest("[data-close-dialog]");
  if (close) close.closest("dialog").close();
});
