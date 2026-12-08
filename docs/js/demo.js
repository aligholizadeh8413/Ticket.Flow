"use strict";

// Keep the sample data separate from the real application and other Pages projects.
const demoKey = "BootCamp.HelpDesk.pages.v1";
const roles = { Admin: 1, Technician: 2, Employee: 4 };
const actorRole = document.body.dataset.role;
const actorId = roles[actorRole];
const users = [
  { id: 1, fullName: "مدیر نمونه", site: "پشتیبانی", role: "Admin", isActive: true },
  { id: 2, fullName: "سارا احمدی (نمونه)", site: "فناوری اطلاعات", role: "Technician", isActive: true },
  { id: 3, fullName: "مهدی محمدی (نمونه)", site: "فناوری اطلاعات", role: "Technician", isActive: true },
  { id: 4, fullName: "رضا اکبری (نمونه)", site: "مالی", role: "Employee", isActive: true },
  { id: 5, fullName: "مریم کریمی (نمونه)", site: "اداری", role: "Employee", isActive: true }
];

const statuses = ["Open", "InProgress", "Closed"];
const priorities = ["Normal", "High", "Low", "Critical"];
const categories = ["Hardware", "Software", "Network", "Other"];
const examples = [
  ["چاپگر واحد مالی", "چاپگر هنگام ارسال سند کاغذ را نمی‌کشد."],
  ["اتصال به شبکه", "اتصال به شبکهٔ داخلی قطع و وصل می‌شود."],
  ["نصب نرم‌افزار حسابداری", "برای سیستم جدید به نصب نرم‌افزار نیاز است."],
  ["خطای ورود به سیستم", "برنامه هنگام باز شدن پیام خطا نشان می‌دهد."],
  ["مشکل ویدئو پروژکتور", "تصویر دستگاه در اتاق جلسه نمایش داده نمی‌شود."],
  ["به‌روزرسانی مرورگر", "مرورگر سیستم به آخرین نسخه نیاز دارد."],
  ["اسکنر مشترک", "اسکنر از فهرست دستگاه‌ها حذف شده است."],
  ["دسترسی به پوشهٔ مشترک", "دسترسی به پوشهٔ واحد مالی بررسی شود."],
  ["قطع صدای تماس", "صدا در تماس داخلی قطع می‌شود."],
  ["تعویض کیبورد", "چند کلید صفحه‌کلید کار نمی‌کند."],
  ["پیام خطای برنامه", "برنامه هنگام بازکردن گزارش بسته می‌شود."],
  ["شبکهٔ بی‌سیم اتاق جلسه", "اتصال دستگاه به شبکهٔ بی‌سیم برقرار نمی‌شود."]
];

function sampleData() {
  const tickets = examples.map(([title, description], index) => {
    const status = statuses[index % statuses.length];
    const stamp = new Date(Date.UTC(2026, 10, 28 + index, 8, 30)).toISOString();
    return {
      id: examples.length - index, title, description, status,
      priority: priorities[index % priorities.length], category: categories[index % categories.length],
      requesterId: index % 4 === 3 ? 5 : 4, assigneeId: status === "Open" ? null : index % 4 === 3 ? 3 : 2,
      createdAt: stamp, updatedAt: stamp, closedAt: status === "Closed" ? stamp : null, version: 1
    };
  });
  return { nextId: tickets.length + 1, tickets };
}

let sessionData = sampleData();

function readData() {
  try {
    const stored = JSON.parse(localStorage.getItem(demoKey));
    if (stored && Array.isArray(stored.tickets)) return stored;
  } catch {
    // The demo still works in this tab when browser storage is unavailable.
  }
  return sessionData;
}

function saveData(data) {
  sessionData = data;
  try { localStorage.setItem(demoKey, JSON.stringify(data)); } catch {}
}

function visible(ticket) {
  return actorRole === "Admin"
    || actorRole === "Technician" && ticket.assigneeId === actorId
    || actorRole === "Employee" && ticket.requesterId === actorId;
}

function person(id) {
  return users.find(user => user.id === id) ?? null;
}

function response(ticket) {
  return { ...ticket, requester: person(ticket.requesterId), assignee: person(ticket.assigneeId) };
}

function ticketPage(tickets, params) {
  const search = (params.get("search") ?? "").trim().toLowerCase();
  const filtered = tickets.filter(ticket => {
    if (search && ![ticket.title, ticket.description].some(text => text.toLowerCase().includes(search))) return false;
    for (const field of ["status", "priority", "category", "assigneeId", "requesterId"]) {
      if (params.has(field) && params.get(field) !== String(ticket[field])) return false;
    }
    return !params.has("site") || person(ticket.requesterId).site === params.get("site");
  }).sort((a, b) => b.createdAt.localeCompare(a.createdAt) || b.id - a.id);
  const page = Math.max(1, Number(params.get("page")) || 1);
  const pageSize = Math.min(100, Math.max(1, Number(params.get("pageSize")) || 10));
  const start = (page - 1) * pageSize;
  return { items: filtered.slice(start, start + pageSize).map(response), page, pageSize,
    totalCount: filtered.length, totalPages: Math.ceil(filtered.length / pageSize) };
}

function ticketStats(tickets) {
  return {
    total: tickets.length,
    open: tickets.filter(ticket => ticket.status === "Open").length,
    inProgress: tickets.filter(ticket => ticket.status === "InProgress").length,
    closed: tickets.filter(ticket => ticket.status === "Closed").length
  };
}

function check(condition, message = "این عملیات برای نقش فعلی مجاز نیست.") {
  if (!condition) throw new Error(message);
}

function requiredText(value, max) {
  const text = value?.trim();
  check(text && text.length <= max, "عنوان و توضیحات معتبر وارد کنید.");
  return text;
}

function classification(ticket, input) {
  if (input.priority !== undefined) {
    check(priorities.includes(input.priority), "اولویت معتبر نیست.");
    ticket.priority = input.priority;
  }
  if (input.category !== undefined) {
    check(categories.includes(input.category), "دسته‌بندی معتبر نیست.");
    ticket.category = input.category;
  }
}

function createTicket(data, input) {
  check(actorRole !== "Technician");
  const now = new Date().toISOString();
  const requesterId = actorRole === "Admin" ? input.requesterId ?? actorId : actorId;
  check(person(requesterId), "درخواست‌دهنده معتبر نیست.");
  const ticket = { id: data.nextId, title: requiredText(input.title, 200),
    description: requiredText(input.description, 4000), requesterId, assigneeId: null,
    status: "Open", priority: "Normal", category: "Other", createdAt: now, updatedAt: now, closedAt: null, version: 1 };
  classification(ticket, input);
  data.nextId++;
  data.tickets.push(ticket);
  saveData(data);
  return response(ticket);
}

function updateTicket(ticket, action, input) {
  if (action === "assign") {
    check(actorRole === "Admin");
    check(input.assigneeId === null || person(input.assigneeId)?.role === "Technician", "یک کارشناس انتخاب کنید.");
    check(input.assigneeId !== null || ticket.status !== "InProgress", "تیکت در حال بررسی باید مسئول داشته باشد.");
    ticket.assigneeId = input.assigneeId;
  } else if (action === "status") {
    check(actorRole !== "Employee");
    check(statuses.includes(input.status), "وضعیت معتبر نیست.");
    if (ticket.status === input.status) return false;
    check(ticket.status !== "Closed" || actorRole === "Admin", "فقط مدیر می‌تواند تیکت را بازگشایی کند.");
    check(input.status !== "InProgress" || ticket.assigneeId !== null, "ابتدا تیکت را ارجاع دهید.");
    ticket.status = input.status;
    ticket.closedAt = input.status === "Closed" ? new Date().toISOString() : null;
  } else {
    if (actorRole === "Employee") check(ticket.status === "Open" && !input.priority && !input.category);
    if (actorRole === "Technician") check(!input.title && !input.description);
    if (input.title !== undefined) ticket.title = requiredText(input.title, 200);
    if (input.description !== undefined) ticket.description = requiredText(input.description, 4000);
    classification(ticket, input);
  }
  ticket.updatedAt = new Date().toISOString();
  ticket.version++;
  return true;
}

const HelpDesk = {
  // This adapter implements only the operations used by the static ticket views.
  async request(path, method = "GET", input = {}) {
    const [route, query] = path.split("?");
    const params = new URLSearchParams(query);
    const data = readData();
    const tickets = data.tickets.filter(visible);
    if (method === "GET" && route === "/api/tickets") return ticketPage(tickets, params);
    if (method === "GET" && route === "/api/tickets/stats") return ticketStats(tickets);
    if (method === "POST" && route === "/api/tickets") return createTicket(data, input);
    if (method === "GET" && route === "/api/users" && actorRole === "Admin") return users;
    if (method === "GET" && route === "/api/users/technicians" && actorRole === "Admin")
      return users.filter(user => user.role === "Technician");

    const match = route.match(/^\/api\/tickets\/(\d+)(?:\/(assign|status))?$/);
    const ticket = match && tickets.find(item => item.id === Number(match[1]));
    check(ticket, "تیکت پیدا نشد.");
    if (method === "GET") return response(ticket);
    const version = method === "DELETE" ? params.get("version") : input.version;
    check(Number(version) === ticket.version, "تیکت تغییر کرده است. جزئیات را دوباره باز کنید.");
    if (method === "DELETE") {
      check(actorRole === "Admin");
      data.tickets = data.tickets.filter(item => item.id !== ticket.id);
      saveData(data);
      return null;
    }
    check(method === "PUT");
    if (updateTicket(ticket, match[2], input)) saveData(data);
    return response(ticket);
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
document.querySelector("#resetDemo").addEventListener("click", () => {
  if (confirm("داده‌های نمونه به حالت اولیه برگردند؟")) {
    saveData(sampleData());
    location.reload();
  }
});
