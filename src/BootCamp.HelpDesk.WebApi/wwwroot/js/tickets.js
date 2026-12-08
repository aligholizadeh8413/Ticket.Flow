"use strict";

(() => {
  const find = id => document.getElementById(id);
  const pageSize = 10;
  const role = document.body.dataset.role;
  const admin = role === "Admin";
  const employee = role === "Employee";
  const labels = {
    text: { Open: "باز", InProgress: "در حال بررسی", Closed: "بسته", Low: "کم", Normal: "عادی",
      High: "زیاد", Critical: "بحرانی", Other: "سایر", Hardware: "سخت‌افزار", Software: "نرم‌افزار", Network: "شبکه" },
    statusClass: { Open: "not-fixed", InProgress: "in_progress", Closed: "closed" }
  };
  const dateFormat = new Intl.DateTimeFormat("fa-IR-u-ca-persian", { dateStyle: "medium", timeStyle: "short" });
  const numberFormat = new Intl.NumberFormat("fa-IR");
  const dialog = find("ticketDialog");
  const pageError = find("ticketsError");
  const dialogError = find("ticketDialogError");
  const fields = [...document.querySelectorAll("[data-filter]")];
  const ticketForm = find("ticketForm");
  let page = 1;
  let latestList = 0;
  let selected = null;
  let searchTimer;

  function tableRow(ticket) {
    const row = document.createElement("tr");
    const values = [ticket.id, ticket.title, ticket.requester.site, ticket.requester.fullName,
      labels.text[ticket.status], labels.text[ticket.priority], labels.text[ticket.category],
      dateFormat.format(new Date(ticket.createdAt))];
    values.forEach((value, index) => {
      const cell = HelpDesk.element("td", index === 4 || index === 5 ? "" : value);
      if (index === 4) cell.append(HelpDesk.element("span", value, "ticket-badge ticket-status-" + labels.statusClass[ticket.status]));
      if (index === 5) cell.append(HelpDesk.element("span", value, "ticket-badge ticket-priority-" + ticket.priority.toLowerCase()));
      row.append(cell);
    });
    const actions = document.createElement("td");
    const details = HelpDesk.element("button", "جزئیات", "ticket-toolbar-btn");
    details.type = "button";
    details.addEventListener("click", () => openTicket(ticket.id));
    actions.append(details);
    row.append(actions);
    return row;
  }

  async function loadTickets() {
    const requestId = ++latestList;
    const params = new URLSearchParams({ page, pageSize });
    for (const field of fields) if (field.value.trim()) params.set(field.dataset.filter, field.value.trim());
    HelpDesk.message(pageError);
    try {
      const result = await HelpDesk.request("/api/tickets?" + params);
      if (requestId !== latestList) return;
      if (page > 1 && page > result.totalPages) {
        page = Math.max(1, result.totalPages);
        return loadTickets();
      }
      const container = find(employee ? "portalTicketList" : "ticketsTableBody");
      container.replaceChildren(...result.items.map(ticket => employee
        ? portalCard(ticket, labels, dateFormat.format(new Date(ticket.createdAt)), () => openTicket(ticket.id))
        : tableRow(ticket)));
      find("ticketsEmpty").hidden = result.items.length > 0;
      find("previousPage").disabled = page <= 1;
      find("nextPage").disabled = page >= result.totalPages;
      find("pageInfo").textContent = `صفحهٔ ${numberFormat.format(page)} از ${numberFormat.format(Math.max(1, result.totalPages))} · ${numberFormat.format(result.totalCount)} تیکت`;
    } catch (error) {
      if (requestId === latestList) HelpDesk.message(pageError, error.message);
    }
  }

  async function loadStats() {
    if (employee) return;
    try {
      const stats = await HelpDesk.request("/api/tickets/stats");
      for (const [id, key] of Object.entries({ ticketTotal: "total", ticketNotFixed: "open",
        ticketInProgress: "inProgress", ticketResolved: "closed" })) {
        find(id).textContent = numberFormat.format(stats[key]);
      }
    } catch (error) { HelpDesk.message(pageError, error.message); }
  }

  async function loadPeople() {
    if (!admin) return;
    try {
      const [users, technicians] = await Promise.all([
        HelpDesk.request("/api/users"), HelpDesk.request("/api/users/technicians")
      ]);
      for (const [id, source] of [
        ["ticketRequester", users.filter(user => user.isActive)], ["requesterFilter", users],
        ["ticketAssignee", technicians], ["assigneeFilter", users.filter(user => user.role === "Technician")]
      ]) {
        const select = find(id);
        select.replaceChildren(select.options[0], ...source.map(user => new Option(user.fullName, user.id)));
      }
    } catch (error) { HelpDesk.message(pageError, error.message); }
  }

  function displayTicket(ticket) {
    selected = ticket;
    ticketForm.reset();
    HelpDesk.message(dialogError);
    find("ticketDetailsId").textContent = ticket ? "#" + ticket.id : "";
    find("ticketDialogTitle").textContent = ticket ? "جزئیات تیکت" : "تیکت جدید";
    find("ticketManagement").hidden = !ticket;
    if (admin) find("requesterField").hidden = Boolean(ticket);
    const canEditText = admin || employee && (!ticket || ticket.status === "Open");
    find("ticketTitle").readOnly = !canEditText;
    find("ticketDescription").readOnly = !canEditText;
    find("ticketPriority").disabled = employee && Boolean(ticket);
    find("ticketCategory").disabled = employee && Boolean(ticket);
    find("saveTicket").hidden = employee && !canEditText;
    find("ticketPriority").value = ticket?.priority ?? "Normal";
    find("ticketCategory").value = ticket?.category ?? "Other";
    if (!ticket) return;
    find("ticketTitle").value = ticket.title;
    find("ticketDescription").value = ticket.description;
    const metadata = [
      `وضعیت: ${labels.text[ticket.status]}`, `درخواست‌دهنده: ${ticket.requester.fullName}`,
      `مسئول: ${ticket.assignee?.fullName ?? "تعیین نشده"}`,
      `آخرین تغییر: ${dateFormat.format(new Date(ticket.updatedAt))}`
    ];
    if (ticket.closedAt) metadata.push(`تاریخ بسته‌شدن: ${dateFormat.format(new Date(ticket.closedAt))}`);
    find("ticketMetadata").textContent = metadata.join(" · ");
    if (admin) {
      const select = find("ticketAssignee");
      select.querySelector("[data-inactive]")?.remove();
      if (ticket.assignee && !Array.from(select.options).some(option => option.value === String(ticket.assignee.id))) {
        const option = new Option(ticket.assignee.fullName + " (غیرفعال)", ticket.assignee.id);
        option.dataset.inactive = "";
        option.disabled = true;
        select.add(option);
      }
      select.value = ticket.assignee?.id ?? "";
    }
    if (!employee) {
      find("ticketStatus").value = ticket.status;
      find("statusForm").hidden = !admin && ticket.status === "Closed";
    }
  }

  async function openTicket(id) {
    try {
      displayTicket(await HelpDesk.request("/api/tickets/" + id));
      if (!dialog.open) dialog.showModal();
    } catch (error) { HelpDesk.message(pageError, error.message); }
  }

  async function mutate(request, close = false) {
    const buttons = [...dialog.querySelectorAll("button[type=submit], #deleteTicket")];
    if (buttons.some(control => control.disabled)) return;
    buttons.forEach(control => control.disabled = true);
    HelpDesk.message(dialogError);
    try {
      const ticket = await request();
      if (close) dialog.close();
      else if (dialog.open) displayTicket(ticket);
      await Promise.all([loadTickets(), loadStats()]);
    } catch (error) {
      HelpDesk.message(dialogError, error.message);
    } finally { buttons.forEach(control => control.disabled = false); }
  }

  ticketForm.addEventListener("submit", event => {
    event.preventDefault();
    const data = Object.fromEntries(new FormData(ticketForm));
    delete data.requesterId;
    if (!selected) {
      const requester = find("ticketRequester")?.value;
      if (requester) data.requesterId = Number(requester);
      mutate(() => HelpDesk.request("/api/tickets", "POST", data), true);
      return;
    }
    if (role === "Technician") { delete data.title; delete data.description; }
    data.version = selected.version;
    mutate(() => HelpDesk.request("/api/tickets/" + selected.id, "PUT", data));
  });
  find("assignForm")?.addEventListener("submit", event => {
    event.preventDefault();
    const id = find("ticketAssignee").value;
    mutate(() => HelpDesk.request(`/api/tickets/${selected.id}/assign`, "PUT",
      { assigneeId: id ? Number(id) : null, version: selected.version }));
  });
  find("statusForm")?.addEventListener("submit", event => {
    event.preventDefault();
    mutate(() => HelpDesk.request(`/api/tickets/${selected.id}/status`, "PUT",
      { status: find("ticketStatus").value, version: selected.version }));
  });
  find("deleteTicket")?.addEventListener("click", event => {
    if (confirm("این تیکت حذف شود؟")) mutate(() =>
      HelpDesk.request(`/api/tickets/${selected.id}?version=${selected.version}`, "DELETE"), true);
  });
  find("ticketCreateBtn")?.addEventListener("click", () => { displayTicket(null); dialog.showModal(); });
  find("ticketRefreshBtn")?.addEventListener("click", () => { loadTickets(); loadStats(); });
  find("nextPage").addEventListener("click", () => { page++; loadTickets(); });
  find("previousPage").addEventListener("click", () => { page--; loadTickets(); });
  for (const field of fields) field.addEventListener("input", () => {
    clearTimeout(searchTimer);
    page = 1;
    searchTimer = setTimeout(loadTickets, field.tagName === "SELECT" ? 0 : 250);
  });
  find("resetFilters").addEventListener("click", () => {
    for (const field of fields) field.value = "";
    page = 1;
    loadTickets();
  });
  const filterButton = find("filterButton");
  function showFilters(show) {
    find("ticketFiltersMenu").classList.toggle("show", show);
    filterButton.setAttribute("aria-expanded", String(show));
  }
  filterButton.addEventListener("click", () => showFilters(filterButton.getAttribute("aria-expanded") !== "true"));
  document.addEventListener("click", event => { if (!event.target.closest(".ticket-dropdown")) showFilters(false); });
  document.addEventListener("keydown", event => { if (event.key === "Escape") showFilters(false); });
  loadTickets();
  loadStats();
  loadPeople();
})();
