/* Cube Launcher site interactions — Verse-inspired motion */
(function () {
  "use strict";

  var root = document.documentElement;
  var header = document.getElementById("siteHeader");
  var progress = document.getElementById("scrollProgress");
  var menuToggle = document.getElementById("menuToggle");
  var navLinks = document.getElementById("navLinks");
  var reduceMotion = !!(window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches);

  /* ---------- Preloader ---------- */
  var preloader = document.getElementById("preloader");
  var preloaderHidden = false;
  var startedAt = Date.now();
  function hidePreloader() {
    if (preloaderHidden || !preloader) return;
    preloaderHidden = true;
    preloader.classList.add("done");
    window.setTimeout(function () {
      if (preloader && preloader.parentNode) preloader.parentNode.removeChild(preloader);
    }, 560);
  }
  if (preloader) {
    window.setTimeout(hidePreloader, Math.max(0, 480 - (Date.now() - startedAt)));
    window.addEventListener("load", function () { window.setTimeout(hidePreloader, 160); });
    window.setTimeout(hidePreloader, 2000);
  }

  /* ---------- 鼠标跟随光 ---------- */
  var glow = document.getElementById("cursorGlow");
  if (glow && !reduceMotion && window.matchMedia && window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
    var gx = window.innerWidth / 2, gy = window.innerHeight * 0.3;
    var cx = gx, cy = gy, glowRaf = null;
    function glowLoop() {
      cx += (gx - cx) * 0.14;
      cy += (gy - cy) * 0.14;
      glow.style.transform = "translate3d(" + cx + "px," + cy + "px,0)";
      if (Math.abs(gx - cx) > 0.5 || Math.abs(gy - cy) > 0.5) {
        glowRaf = window.requestAnimationFrame(glowLoop);
      } else {
        glowRaf = null;
      }
    }
    window.addEventListener("pointermove", function (e) {
      gx = e.clientX; gy = e.clientY;
      document.body.classList.add("glow-ready");
      if (!glowRaf) glowRaf = window.requestAnimationFrame(glowLoop);
    }, { passive: true });
    window.addEventListener("pointerdown", function () { glow.style.opacity = "1"; }, { passive: true });
  }

  /* ---------- 移动端导航 ---------- */
  function closeMenu() {
    if (!header || !menuToggle) return;
    header.classList.remove("nav-open");
    menuToggle.setAttribute("aria-expanded", "false");
  }
  if (menuToggle) {
    menuToggle.addEventListener("click", function (e) {
      e.stopPropagation();
      var open = header.classList.toggle("nav-open");
      menuToggle.setAttribute("aria-expanded", String(open));
    });
  }
  if (navLinks) {
    navLinks.addEventListener("click", function (e) {
      if (e.target && e.target.closest && e.target.closest("a")) closeMenu();
    });
  }
  document.addEventListener("keydown", function (e) { if (e.key === "Escape") closeMenu(); });
  document.addEventListener("click", function (e) {
    if (!header || !header.classList.contains("nav-open")) return;
    if (header.contains(e.target)) return;
    closeMenu();
  });
  window.addEventListener("resize", function () { if (window.innerWidth > 720) closeMenu(); });

  /* ---------- 进度条 + 导航高亮 + 头部状态 ---------- */
  var sections = Array.prototype.slice.call(document.querySelectorAll("main section[id], header ~ main > section[id]"));
  var navAnchors = navLinks ? Array.prototype.slice.call(navLinks.querySelectorAll("a")) : [];
  var ticking = false;
  function onScroll() {
    if (ticking) return;
    ticking = true;
    window.requestAnimationFrame(function () {
      ticking = false;
      var y = window.scrollY || window.pageYOffset || 0;
      var doc = document.documentElement;
      var max = Math.max(1, doc.scrollHeight - window.innerHeight);
      if (progress) progress.style.width = Math.min(100, Math.max(0, (y / max) * 100)) + "%";
      if (header) header.classList.toggle("scrolled", y > 8);
      // 导航当前项高亮
      var activeId = "";
      sections.forEach(function (s) {
        if (s.getBoundingClientRect().top <= 110) activeId = s.id;
      });
      navAnchors.forEach(function (a) {
        var href = a.getAttribute("href") || "";
        a.classList.toggle("active", href === "#" + activeId);
      });
      checkReveal();
    });
  }
  window.addEventListener("scroll", onScroll, { passive: true });

  /* ---------- 滚动淡入 ---------- */
  var revealNodes = Array.prototype.slice.call(document.querySelectorAll(".reveal"));
  var revealDone = new Array(revealNodes.length).fill(false);
  function markIn(node) { if (node) node.classList.add("in"); }
  function checkReveal() {
    var vh = window.innerHeight || document.documentElement.clientHeight || 800;
    for (var i = 0; i < revealNodes.length; i++) {
      if (revealDone[i]) continue;
      var rect = revealNodes[i].getBoundingClientRect();
      if (rect.top < vh * 0.95 && rect.bottom > -40) {
        revealDone[i] = true;
        markIn(revealNodes[i]);
      }
    }
  }
  if (reduceMotion || !("IntersectionObserver" in window)) {
    revealNodes.forEach(markIn);
  } else {
    root.classList.add("anim-ready");
    try {
      var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
          if (!entry.isIntersecting) return;
          var idx = revealNodes.indexOf(entry.target);
          if (idx !== -1) revealDone[idx] = true;
          markIn(entry.target);
          observer.unobserve(entry.target);
        });
      }, { threshold: 0.05, rootMargin: "0px 0px -6% 0px" });
      revealNodes.forEach(function (node) { observer.observe(node); });
      window.requestAnimationFrame(function () { window.requestAnimationFrame(checkReveal); });
      window.setTimeout(checkReveal, 320);
      window.setTimeout(checkReveal, 1100);
    } catch (err) {
      root.classList.remove("anim-ready");
      revealNodes.forEach(markIn);
    }
  }

  /* ---------- 平滑锚点 ---------- */
  document.querySelectorAll('a[href^="#"]').forEach(function (a) {
    a.addEventListener("click", function (e) {
      var id = a.getAttribute("href");
      if (!id || id === "#") return;
      var target = document.querySelector(id);
      if (!target) return;
      e.preventDefault();
      var top = target.getBoundingClientRect().top + (window.scrollY || window.pageYOffset) - 68;
      window.scrollTo({ top: top, behavior: reduceMotion ? "auto" : "smooth" });
    });
  });

  onScroll();
})();
