"use strict";

const loginForm = document.querySelector(".login-form");
loginForm.addEventListener("submit", async event => {
  event.preventDefault();
  const button = loginForm.querySelector("button");
  const errorBox = document.querySelector("#auth-form-error");
  button.disabled = true;
  HelpDesk.message(errorBox);
  try {
    await HelpDesk.request("/api/auth/login", "POST", Object.fromEntries(new FormData(loginForm)), true);
    location.assign("/");
  } catch (error) {
    HelpDesk.message(errorBox, error.message);
  } finally {
    button.disabled = false;
  }
});
