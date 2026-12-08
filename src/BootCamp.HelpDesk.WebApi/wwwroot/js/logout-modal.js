"use strict";

const logoutDialog = document.querySelector("#logoutDialog");
document.querySelector("#logoutButton").addEventListener("click", () => {
  HelpDesk.message(document.querySelector("#logoutError"));
  logoutDialog.showModal();
});
document.querySelector("#logoutForm").addEventListener("submit", async event => {
  event.preventDefault();
  const button = event.currentTarget.querySelector("[type=submit]");
  button.disabled = true;
  try {
    await HelpDesk.request("/api/auth/logout", "POST");
    location.assign("/login");
  } catch (error) {
    HelpDesk.message(document.querySelector("#logoutError"), error.message);
  } finally {
    button.disabled = false;
  }
});
