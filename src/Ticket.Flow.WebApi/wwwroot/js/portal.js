"use strict";

// Populate the original portal card structure with text nodes from the API.
function portalCard(ticket, labels, date, openDetails) {
  const card = document.querySelector("#portalTicketTemplate").content.firstElementChild.cloneNode(true);
  card.querySelector(".portal-ticket-id").textContent = "#" + ticket.id;
  card.querySelector(".portal-ticket-title").textContent = ticket.title;
  card.querySelector(".portal-ticket-desc").textContent = ticket.description;
  card.querySelector(".portal-ticket-date").textContent = date;
  const status = card.querySelector("[data-status-label]");
  status.textContent = labels.text[ticket.status];
  status.classList.add("portal-status-" + labels.statusClass[ticket.status]);
  const priority = card.querySelector("[data-priority-label]");
  priority.textContent = labels.text[ticket.priority];
  priority.classList.add("portal-priority-" + ticket.priority.toLowerCase());
  card.querySelector("button").addEventListener("click", openDetails);
  return card;
}
