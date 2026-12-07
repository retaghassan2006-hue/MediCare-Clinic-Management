// MediCare front-end helpers: theme toggle + SignalR toasts.
// NOTE: visual theme tokens live in wwwroot/css/site.css (single source of truth).

(function () {
  // ---- Dark / light mode (persisted in localStorage) ----
  var root = document.documentElement;
  var saved = null;
  try { saved = localStorage.getItem("medicare-theme"); } catch (e) { /* private mode */ }
  if (saved) root.setAttribute("data-bs-theme", saved);
  else if (window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches)
    root.setAttribute("data-bs-theme", "dark");

  document.querySelectorAll(".js-theme-toggle").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var next = root.getAttribute("data-bs-theme") === "dark" ? "light" : "dark";
      root.setAttribute("data-bs-theme", next);
      try { localStorage.setItem("medicare-theme", next); } catch (e) { /* ignore */ }
      updateThemeIcons();
    });
  });
  function updateThemeIcons() {
    var dark = root.getAttribute("data-bs-theme") === "dark";
    document.querySelectorAll(".js-theme-toggle .theme-moon").forEach(function (el) { el.style.display = dark ? "none" : ""; });
    document.querySelectorAll(".js-theme-toggle .theme-sun").forEach(function (el) { el.style.display = dark ? "" : "none"; });
  }
  updateThemeIcons();

  // ---- Notification bell badge ----
  function refreshBadge() {
    fetch("/Notifications/UnreadCount")
      .then(function (r) { return r.ok ? r.json() : null; })
      .then(function (d) {
        var badge = document.getElementById("notifBadge");
        if (badge && d) { badge.textContent = d.count; badge.style.display = d.count > 0 ? "" : "none"; }
      })
      .catch(function () { /* not signed in — ignore */ });
  }
  if (document.body.dataset.authenticated === "true") refreshBadge();

  // ---- Toasts ----
  window.showMcToast = function (title, message) {
    var container = document.getElementById("toastContainer");
    if (!container) return;
    var el = document.createElement("div");
    el.className = "toast mc-toast show";
    el.setAttribute("role", "alert");
    el.innerHTML = '<div class="toast-header"><strong class="me-auto"></strong>' +
      '<button type="button" class="btn-close" data-bs-dismiss="toast" aria-label="Close"></button></div>' +
      '<div class="toast-body"></div>';
    el.querySelector("strong").textContent = title;
    el.querySelector(".toast-body").textContent = message;
    container.appendChild(el);
    setTimeout(function () { el.remove(); }, 8000);
  };

  // ---- SignalR real-time notifications ----
  if (document.body.dataset.authenticated === "true" && window.signalR) {
    var connection = new signalR.HubConnectionBuilder().withUrl("/notificationsHub").withAutomaticReconnect().build();
    connection.on("ReceiveNotification", function (title, message) {
      window.showMcToast(title, message);
      refreshBadge();
    });
    connection.start().catch(function () { /* hub unavailable — in-app list still works */ });
  }

  // ---- Workspace sidebar (mobile) ----
  var sidebar = document.getElementById("wsSidebar");
  document.querySelectorAll(".js-sidebar-toggle").forEach(function (btn) {
    btn.addEventListener("click", function () { if (sidebar) sidebar.classList.toggle("open"); });
  });
})();
