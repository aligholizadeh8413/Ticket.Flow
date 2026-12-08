"use strict";

(() => {
  const profile = document.querySelector("#profileForm");
  const password = document.querySelector("#passwordForm");
  HelpDesk.request("/api/auth/me").then(user => {
    profile.elements.fullName.value = user.fullName;
    profile.elements.site.value = user.site;
    profile.querySelector("button").disabled = false;
  }).catch(error => HelpDesk.message(document.querySelector("#profileMessage"), error.message));

  function bind(form, path, messageId, success, clear) {
    form.addEventListener("submit", async event => {
      event.preventDefault();
      const button = event.submitter;
      button.disabled = true;
      const message = document.getElementById(messageId);
      try {
        await HelpDesk.request(path, "PUT", Object.fromEntries(new FormData(form)));
        if (clear) form.reset();
        HelpDesk.message(message, success);
      } catch (error) { HelpDesk.message(message, error.message); }
      finally { button.disabled = false; }
    });
  }
  bind(profile, "/api/users/me", "profileMessage", "مشخصات ذخیره شد.", false);
  bind(password, "/api/users/me/password", "passwordMessage", "رمز عبور تغییر کرد.", true);
})();
