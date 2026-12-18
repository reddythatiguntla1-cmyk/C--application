const API = "/api";

const STATUS_ACTIONS = {
  Confirmed: [
    { to: "CheckedIn", label: "Check in" },
    { to: "Cancelled", label: "Cancel", cls: "danger" },
  ],
  CheckedIn: [{ to: "CheckedOut", label: "Check out" }],
  CheckedOut: [],
  Cancelled: [],
};

const app = document.getElementById("app");
const toastEl = document.getElementById("toast");

// ---------- helpers ----------

function esc(value) {
  return String(value ?? "").replace(/[&<>"']/g, (c) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}

function money(value) {
  return "₹" + Number(value).toLocaleString("en-IN", { minimumFractionDigits: 0, maximumFractionDigits: 2 });
}

function todayIso() {
  const d = new Date();
  d.setMinutes(d.getMinutes() - d.getTimezoneOffset());
  return d.toISOString().slice(0, 10);
}

function addDaysIso(iso, days) {
  const d = new Date(iso + "T00:00:00");
  d.setDate(d.getDate() + days);
  return d.toISOString().slice(0, 10);
}

function toast(message, isError = false) {
  toastEl.textContent = message;
  toastEl.className = "toast show" + (isError ? " error" : "");
  clearTimeout(toast.timer);
  toast.timer = setTimeout(() => (toastEl.className = "toast"), 3000);
}

async function api(path, options = {}) {
  const response = await fetch(API + path, {
    headers: { "Content-Type": "application/json", Accept: "application/json" },
    ...options,
    body: options.body ? JSON.stringify(options.body) : undefined,
  });

  if (response.status === 204) return null;

  const text = await response.text();
  const data = text ? JSON.parse(text) : null;

  if (!response.ok) {
    const message = data?.error || data?.title || `Request failed (${response.status})`;
    throw new Error(message);
  }
  return data;
}

function badge(status) {
  return `<span class="badge ${esc(status)}">${esc(status)}</span>`;
}

// ---------- routing ----------

const routes = {
  dashboard: renderDashboard,
  book: renderBook,
  bookings: renderBookings,
  rooms: renderRooms,
};

function currentRoute() {
  const name = (location.hash.replace("#", "").split("?")[0]) || "dashboard";
  return routes[name] ? name : "dashboard";
}

async function navigate() {
  const route = currentRoute();
  document.querySelectorAll(".topbar nav a").forEach((a) =>
    a.classList.toggle("active", a.dataset.route === route));
  app.innerHTML = '<p class="loading">Loading...</p>';
  try {
    await routes[route]();
  } catch (err) {
    app.innerHTML = `<div class="panel"><p class="error">${esc(err.message)}</p></div>`;
  }
}

// ---------- dashboard ----------

async function renderDashboard() {
  const d = await api("/dashboard");
  app.innerHTML = `
    <h1>Dashboard</h1>
    <div class="cards">
      ${statCard(d.totalRooms, "Total rooms")}
      ${statCard(d.roomsAvailableTonight, "Available tonight")}
      ${statCard(d.occupiedTonight, "Occupied tonight")}
      ${statCard(d.checkInsToday, "Check-ins today")}
      ${statCard(d.checkOutsToday, "Check-outs today")}
      ${statCard(d.upcomingBookings, "Upcoming bookings")}
      ${statCard(money(d.revenueThisMonth), "Revenue this month")}
    </div>
    <div class="panel">
      <h2>Recent bookings</h2>
      ${bookingsTable(d.recentBookings, false)}
    </div>`;
  bindStatusButtons(app, renderDashboard);
}

function statCard(value, label) {
  return `<div class="card"><div class="stat-value">${esc(value)}</div><div class="stat-label">${esc(label)}</div></div>`;
}

// ---------- bookings ----------

async function renderBookings() {
  const query = location.hash.split("?")[1] || "";
  const filter = new URLSearchParams(query).get("status") || "";
  const bookings = await api("/bookings" + (filter ? `?status=${filter}` : ""));
  const statuses = ["", "Confirmed", "CheckedIn", "CheckedOut", "Cancelled"];

  app.innerHTML = `
    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px">
      <h1>Bookings</h1>
      <label style="flex-direction:row;align-items:center;gap:8px">Status
        <select id="statusFilter">
          ${statuses.map((s) => `<option value="${s}" ${s === filter ? "selected" : ""}>${s || "All"}</option>`).join("")}
        </select>
      </label>
    </div>
    <div class="panel">${bookingsTable(bookings, true)}</div>`;

  document.getElementById("statusFilter").addEventListener("change", (e) => {
    const value = e.target.value;
    history.replaceState(null, "", value ? `#bookings?status=${value}` : "#bookings");
    renderBookings();
  });
  bindStatusButtons(app, renderBookings);
}

function bookingsTable(bookings, showAll) {
  if (!bookings || bookings.length === 0) {
    return '<p class="empty">No bookings found.</p>';
  }
  return `
    <table>
      <thead><tr>
        <th>#</th><th>Guest</th><th>Room</th><th>Check-in</th><th>Check-out</th>
        <th>Guests</th><th>Total</th><th>Status</th><th>Actions</th>
      </tr></thead>
      <tbody>
        ${bookings.map((b) => `
          <tr>
            <td>${b.id}</td>
            <td><strong>${esc(b.guestName)}</strong><br><small>${esc(b.guestEmail)} · ${esc(b.guestPhone)}</small></td>
            <td>${esc(b.roomNumber)}</td>
            <td>${esc(b.checkIn)}</td>
            <td>${esc(b.checkOut)}</td>
            <td>${b.guests}</td>
            <td>${money(b.totalAmount)}</td>
            <td>${badge(b.status)}</td>
            <td>${statusButtons(b)}</td>
          </tr>`).join("")}
      </tbody>
    </table>`;
}

function statusButtons(booking) {
  const actions = STATUS_ACTIONS[booking.status] || [];
  if (actions.length === 0) return "—";
  return actions.map((a) =>
    `<button class="small ${a.cls || ""}" data-booking="${booking.id}" data-to="${a.to}">${a.label}</button>`
  ).join(" ");
}

function bindStatusButtons(root, refresh) {
  root.querySelectorAll("button[data-booking]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      btn.disabled = true;
      try {
        await api(`/bookings/${btn.dataset.booking}/status`, {
          method: "PATCH",
          body: { status: btn.dataset.to },
        });
        toast("Booking updated.");
        refresh();
      } catch (err) {
        toast(err.message, true);
        btn.disabled = false;
      }
    });
  });
}

// ---------- new booking ----------

async function renderBook() {
  const checkIn = todayIso();
  const checkOut = addDaysIso(checkIn, 1);

  app.innerHTML = `
    <h1>New Booking</h1>
    <div class="panel">
      <h2>1. Find available rooms</h2>
      <form id="searchForm" class="form-grid">
        <label>Check-in <input type="date" name="checkIn" value="${checkIn}" min="${checkIn}" required /></label>
        <label>Check-out <input type="date" name="checkOut" value="${checkOut}" min="${addDaysIso(checkIn, 1)}" required /></label>
        <label>Guests <input type="number" name="guests" value="1" min="1" max="10" required /></label>
        <div style="align-self:end"><button type="submit">Search</button></div>
      </form>
      <p id="searchError" class="error"></p>
    </div>
    <div id="results"></div>`;

  const form = document.getElementById("searchForm");
  form.addEventListener("submit", (e) => {
    e.preventDefault();
    searchRooms(new FormData(form));
  });
  form.elements.checkIn.addEventListener("change", (e) => {
    form.elements.checkOut.min = addDaysIso(e.target.value, 1);
    if (form.elements.checkOut.value <= e.target.value) {
      form.elements.checkOut.value = addDaysIso(e.target.value, 1);
    }
  });
}

async function searchRooms(form) {
  const params = new URLSearchParams({
    checkIn: form.get("checkIn"),
    checkOut: form.get("checkOut"),
    guests: form.get("guests"),
  });
  const errorEl = document.getElementById("searchError");
  const results = document.getElementById("results");
  errorEl.textContent = "";
  results.innerHTML = '<p class="loading">Searching...</p>';

  try {
    const rooms = await api("/rooms/available?" + params.toString());
    if (rooms.length === 0) {
      results.innerHTML = '<div class="panel"><p class="empty">No rooms available for these dates.</p></div>';
      return;
    }

    results.innerHTML = `
      <div class="panel">
        <h2>2. Choose a room</h2>
        <div class="room-grid">
          ${rooms.map((r) => `
            <div class="card room-card">
              <h3>Room ${esc(r.roomNumber)} · ${esc(r.roomType)}</h3>
              <div class="meta">Floor ${r.floor} · Up to ${r.capacity} guests<br>${esc(r.amenities || "")}</div>
              <div class="price">${money(r.pricePerNight)} / night</div>
              <div class="actions"><button class="small" data-select="${r.id}"
                data-room="${esc(r.roomNumber)}" data-rate="${r.pricePerNight}">Select</button></div>
            </div>`).join("")}
        </div>
      </div>
      <div id="guestForm"></div>`;

    results.querySelectorAll("button[data-select]").forEach((btn) => {
      btn.addEventListener("click", () => showGuestForm(
        { id: btn.dataset.select, number: btn.dataset.room, rate: Number(btn.dataset.rate) },
        params));
    });
  } catch (err) {
    errorEl.textContent = err.message;
    results.innerHTML = "";
  }
}

function showGuestForm(room, params) {
  const checkIn = params.get("checkIn");
  const checkOut = params.get("checkOut");
  const nights = Math.round((new Date(checkOut) - new Date(checkIn)) / 86400000);

  const container = document.getElementById("guestForm");
  container.innerHTML = `
    <div class="panel">
      <h2>3. Guest details</h2>
      <p>Room ${esc(room.number)} · ${nights} night(s) · Estimated total
        <strong>${money(nights * room.rate)}</strong></p>
      <form id="bookingForm" class="form-grid">
        <label>Full name <input name="guestName" required maxlength="200" /></label>
        <label>Email <input type="email" name="guestEmail" required maxlength="200" /></label>
        <label>Phone <input name="guestPhone" maxlength="30" /></label>
        <div></div>
        <div class="actions" style="grid-column:1/-1">
          <button type="submit">Confirm booking</button>
          <button type="button" class="secondary" id="cancelGuest">Cancel</button>
        </div>
        <p id="bookingError" class="error" style="grid-column:1/-1"></p>
      </form>
    </div>`;

  container.scrollIntoView({ behavior: "smooth" });
  document.getElementById("cancelGuest").addEventListener("click", () => (container.innerHTML = ""));

  document.getElementById("bookingForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const f = new FormData(e.target);
    const submit = e.target.querySelector("button[type=submit]");
    submit.disabled = true;
    try {
      const booking = await api("/bookings", {
        method: "POST",
        body: {
          roomId: Number(room.id),
          guestName: f.get("guestName").trim(),
          guestEmail: f.get("guestEmail").trim(),
          guestPhone: (f.get("guestPhone") || "").trim(),
          checkIn,
          checkOut,
          guests: Number(params.get("guests")),
        },
      });
      toast(`Booking #${booking.id} confirmed for ${booking.guestName}.`);
      location.hash = "#bookings";
    } catch (err) {
      document.getElementById("bookingError").textContent = err.message;
      submit.disabled = false;
    }
  });
}

// ---------- rooms ----------

async function renderRooms() {
  const rooms = await api("/rooms");
  app.innerHTML = `
    <h1>Rooms</h1>
    <div class="room-grid">
      ${rooms.map((r) => `
        <div class="card room-card">
          <h3>Room ${esc(r.roomNumber)} ${badge(r.status)}</h3>
          <div class="meta">${esc(r.roomType)} · Floor ${r.floor} · Up to ${r.capacity} guests<br>${esc(r.amenities || "")}</div>
          <div class="price">${money(r.pricePerNight)} / night</div>
          <div class="actions">
            <button class="small secondary" data-room-toggle="${r.id}" data-next="${r.status === "Available" ? "Maintenance" : "Available"}">
              Mark ${r.status === "Available" ? "Maintenance" : "Available"}
            </button>
          </div>
        </div>`).join("")}
    </div>`;

  app.querySelectorAll("button[data-room-toggle]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const room = rooms.find((r) => String(r.id) === btn.dataset.roomToggle);
      try {
        await api(`/rooms/${room.id}`, {
          method: "PUT",
          body: {
            roomNumber: room.roomNumber,
            roomType: room.roomType,
            floor: room.floor,
            capacity: room.capacity,
            pricePerNight: room.pricePerNight,
            status: btn.dataset.next,
            amenities: room.amenities,
          },
        });
        toast(`Room ${room.roomNumber} set to ${btn.dataset.next}.`);
        renderRooms();
      } catch (err) {
        toast(err.message, true);
      }
    });
  });
}

// ---------- boot ----------

window.addEventListener("hashchange", navigate);
navigate();
