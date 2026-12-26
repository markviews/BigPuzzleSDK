/* Big Puzzle SDK docs: theme, foldable cards, search, category filter, deep links */
(function () {
  var root = document.documentElement;
  function store(k, v) { try { if (v === undefined) return localStorage.getItem(k); localStorage.setItem(k, v); } catch (e) {} return null; }

  // Theme: auto -> light -> dark
  var saved = store("bps-theme");
  if (saved === "light" || saved === "dark") root.setAttribute("data-theme", saved);
  var themeBtn = document.querySelector(".theme");
  function themeLabel() { var t = root.getAttribute("data-theme"); return t === "dark" ? "Dark" : t === "light" ? "Light" : "Auto"; }
  if (themeBtn) {
    themeBtn.textContent = themeLabel();
    themeBtn.addEventListener("click", function () {
      var t = root.getAttribute("data-theme");
      var next = t === "light" ? "dark" : t === "dark" ? null : "light";
      if (next) root.setAttribute("data-theme", next); else root.removeAttribute("data-theme");
      store("bps-theme", next || "auto");
      themeBtn.textContent = themeLabel();
    });
  }

  var cards = [].slice.call(document.querySelectorAll("details.card"));
  var cats = [].slice.call(document.querySelectorAll("section.cat"));
  var input = document.getElementById("q");
  var status = document.getElementById("status");
  var none = document.getElementById("none");
  var catButtons = [].slice.call(document.querySelectorAll(".cat-link"));
  var activeCat = "all";

  cards.forEach(function (c) { c.dataset.search = (c.textContent + " " + (c.closest("section.cat").querySelector("h2").textContent)).replace(/\s+/g, " ").toLowerCase(); });

  function apply() {
    var q = input ? input.value.trim().toLowerCase() : "";
    var words = q ? q.split(/\s+/) : [];
    var shown = 0;
    cards.forEach(function (c) {
      var inCat = activeCat === "all" || c.closest("section.cat").dataset.cat === activeCat;
      var hay = c.dataset.search;
      var ok = inCat && words.every(function (w) { return hay.indexOf(w) !== -1; });
      c.hidden = !ok;
      if (ok) shown++;
    });
    cats.forEach(function (s) {
      var any = s.querySelector("details.card:not([hidden])");
      s.hidden = !any && !(activeCat === s.dataset.cat && !words.length);
      var n = s.querySelector(".count");
      if (n) n.textContent = s.querySelectorAll("details.card:not([hidden])").length + " of " + s.querySelectorAll("details.card").length;
    });
    if (status) status.textContent = q ? shown + " match" + (shown === 1 ? "" : "es") + " for “" + input.value.trim() + "”" : "";
    if (none) none.hidden = shown !== 0;
  }

  function setCat(name) {
    activeCat = name;
    catButtons.forEach(function (b) { b.setAttribute("aria-pressed", String(b.dataset.cat === name)); });
    apply();
  }
  catButtons.forEach(function (b) { b.addEventListener("click", function () { setCat(b.dataset.cat); window.scrollTo({ top: 0 }); }); });
  if (input) {
    input.addEventListener("input", apply);
    document.addEventListener("keydown", function (e) {
      if (e.key === "/" && document.activeElement !== input && !/input|textarea/i.test(document.activeElement.tagName)) { e.preventDefault(); input.focus(); input.select(); }
      if (e.key === "Escape" && document.activeElement === input) { input.value = ""; apply(); input.blur(); }
    });
  }

  var expand = document.getElementById("expand"), collapse = document.getElementById("collapse");
  function setAll(open) { document.querySelectorAll("details.card:not([hidden]), details.sec, details.adv").forEach(function (d) { d.open = open; }); }
  if (expand) expand.addEventListener("click", function () { setAll(true); });
  if (collapse) collapse.addEventListener("click", function () { setAll(false); });

  // Opening a card puts its link in the address bar, so it can be shared
  document.querySelectorAll("details.card").forEach(function (d) {
    d.addEventListener("toggle", function () {
      if (d.open && history.replaceState && location.hash !== "#" + d.id) history.replaceState(null, "", "#" + d.id);
    });
  });

  // Deep links: open the card (or section) holding the target, whatever filter is on
  function goTo(id, smooth) {
    if (!id) return;
    var el = document.getElementById(id);
    if (!el) return;
    if (el.matches && el.matches("section.cat") && el.hidden) { if (input) input.value = ""; setCat("all"); }
    var card = el.closest("details");
    if (card && card.classList.contains("card") && card.hidden) {
      if (input) input.value = "";
      setCat("all");
    }
    for (var d = el.closest("details"); d; d = d.parentElement && d.parentElement.closest("details")) d.open = true;
    var target = card || el;
    target.scrollIntoView({ behavior: smooth ? "smooth" : "auto", block: "start" });
    if (card) { card.classList.remove("flash"); void card.offsetWidth; card.classList.add("flash"); }
  }
  window.addEventListener("hashchange", function () { goTo(decodeURIComponent(location.hash.slice(1)), true); });
  document.addEventListener("click", function (e) {
    var a = e.target.closest && e.target.closest("a[href^='#']");
    if (!a || a.getAttribute("href") === "#") return;
    var id = decodeURIComponent(a.getAttribute("href").slice(1));
    if (location.hash === "#" + id) { e.preventDefault(); goTo(id, true); }
  });

  apply();
  if (location.hash) setTimeout(function () { goTo(decodeURIComponent(location.hash.slice(1)), false); }, 30);
})();
