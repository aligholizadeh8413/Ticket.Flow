"use strict";

(() => {
  const find = id => document.getElementById(id);
  const form = find("userForm");
  const dialog = find("userDialog");
  const errorBox = find("userError");
  const tabs = [...document.querySelectorAll("[data-user-role]")];
  let role = "Technician";
  let selected = null;
  let users = [];

  function render() {
    const rows = users.filter(user => user.role === role).map(user => {
      const row = document.createElement("tr");
      for (const cell of [user.fullName, user.username, user.site, user.isActive ? "فعال" : "غیرفعال"])
        row.append(HelpDesk.element("td", cell));
      const actions = document.createElement("td");
      const button = HelpDesk.element("button", "ویرایش", "ticket-toolbar-btn");
      button.type = "button";
      button.addEventListener("click", () => open(user));
      actions.append(button);
      row.append(actions);
      return row;
    });
    find("userRows").replaceChildren(...rows);
    find("emptyUsers").hidden = rows.length > 0;
  }

  async function load() {
    try {
      users = await HelpDesk.request("/api/users");
      HelpDesk.message(find("accountsError"));
      render();
    } catch (error) { HelpDesk.message(find("accountsError"), error.message); }
  }

  function open(user = null) {
    selected = user;
    form.reset();
    HelpDesk.message(errorBox);
    find("userDialogTitle").textContent = user ? "ویرایش حساب" : role === "Technician" ? "کارشناس جدید" : "کارمند جدید";
    find("userFullName").value = user?.fullName ?? "";
    find("userSite").value = user?.site ?? "";
    find("usernameField").hidden = Boolean(user);
    find("passwordField").hidden = Boolean(user);
    find("userUsername").disabled = Boolean(user);
    find("userPassword").disabled = Boolean(user);
    find("activeField").hidden = !user;
    find("userActive").disabled = !user;
    find("userActive").value = String(user?.isActive ?? true);
    dialog.showModal();
  }

  for (const tab of tabs) tab.addEventListener("click", () => {
    role = tab.dataset.userRole;
    tabs.forEach(item => item.setAttribute("aria-pressed", String(item === tab)));
    render();
  });
  find("createAccount").addEventListener("click", () => open());
  form.addEventListener("submit", async event => {
    event.preventDefault();
    const button = event.submitter;
    button.disabled = true;
    const data = Object.fromEntries(new FormData(form));
    HelpDesk.message(errorBox);
    try {
      if (selected) {
        data.isActive = data.isActive === "true";
        await HelpDesk.request("/api/users/" + selected.id, "PUT", data);
      } else {
        data.role = role;
        await HelpDesk.request("/api/users", "POST", data);
      }
      form.reset();
      dialog.close();
      await load();
    } catch (error) { HelpDesk.message(errorBox, error.message); }
    finally { button.disabled = false; }
  });
  load();
})();
