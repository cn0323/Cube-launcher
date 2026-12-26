/* Cube Launcher site interactions */
(function () {
  "use strict";

  var root = document.documentElement;
  var header = document.getElementById("siteHeader");
  var progress = document.getElementById("scrollProgress");
  var themeToggle = document.getElementById("themeToggle");
  var themeMeta = document.getElementById("themeColorMeta");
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
    }, 500);
  }
  if (preloader) {
    window.setTimeout(hidePreloader, Math.max(0, 520 - (Date.now() - startedAt)));
    window.addEventListener("load", function () { window.setTimeout(hidePreloader, 180); });
    window.setTimeout(hidePreloader, 2200);
  }

  /* ---------- Theme ---------- */
  function applyTheme(theme, persist) {
    root.setAttribute("data-theme", theme);
    if (themeMeta) themeMeta.setAttribute("content", theme === "dark" ? "#08090b" : "#fafafa");
    if (persist) {
      try { localStorage.setItem("cube-theme", theme); } catch (e) {}
    }
  }
  applyTheme(root.getAttribute("data-theme") || "light", false);
  if (themeToggle) {
    themeToggle.addEventListener("click", function () {
      applyTheme(root.getAttribute("data-theme") === "dark" ? "light" : "dark", true);
    });
  }

  /* ---------- Mobile navigation ---------- */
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
  document.addEventListener("keydown", function (e) {
    if (e.key === "Escape") closeMenu();
  });
  document.addEventListener("click", function (e) {
    if (!header || !header.classList.contains("nav-open")) return;
    if (header.contains(e.target)) return;
    closeMenu();
  });
  window.addEventListener("resize", function () {
    if (window.innerWidth > 760) closeMenu();
  });

  /* ---------- Scroll progress + header state ---------- */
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
      if (header) header.classList.toggle("is-scrolled", y > 6);
      checkReveal();
    });
  }
  window.addEventListener("scroll", onScroll, { passive: true });

  /* ---------- Reveal on scroll（渐进增强 + 滚动兜底） ---------- */
  var revealNodes = Array.prototype.slice.call(document.querySelectorAll(".reveal"));
  var revealDone = [];
  var countingNodes = Array.prototype.slice.call(document.querySelectorAll("[data-count]"));
  var counted = [];

  function runCounter(node) {
    if (!node || counted.indexOf(node) !== -1) return;
    counted.push(node);
    var target = parseInt(node.getAttribute("data-count"), 10);
    if (!isFinite(target) || target <= 0 || reduceMotion) { node.textContent = String(target || 0); return; }
    var start = null;
    var duration = 780;
    function step(ts) {
      if (start === null) start = ts;
      var p = Math.min(1, (ts - start) / duration);
      var eased = 1 - Math.pow(1 - p, 3);
      node.textContent = String(Math.round(target * eased));
      if (p < 1) window.requestAnimationFrame(step);
      else node.textContent = String(target);
    }
    window.requestAnimationFrame(step);
  }

  function markIn(node) {
    if (!node || node.classList.contains("in")) return;
    node.classList.add("in");
    if (node.querySelector && node.querySelector("[data-count]")) {
      runCounter(node.querySelector("[data-count]"));
    }
  }

  function checkReveal() {
    var vh = window.innerHeight || document.documentElement.clientHeight || 800;
    for (var i = 0; i < revealNodes.length; i++) {
      var node = revealNodes[i];
      if (revealDone[i]) continue;
      var rect = node.getBoundingClientRect();
      if (rect.top < vh * 0.94 && rect.bottom > -40) {
        revealDone[i] = true;
        markIn(node);
      }
    }
  }

  if (reduceMotion || !("IntersectionObserver" in window)) {
    revealNodes.forEach(function (node, i) { revealDone[i] = true; markIn(node); });
    countingNodes.forEach(runCounter);
  } else {
    try {
      root.classList.add("anim-ready");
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
      // 双重 rAF 让首屏元素也能播放过渡，而不是直接出现在最终状态
      window.requestAnimationFrame(function () {
        window.requestAnimationFrame(checkReveal);
      });
      // 滚动兜底：即使 IO 在个别浏览器里不触发，也会在滚入视口时补上 .in
      window.setTimeout(checkReveal, 320);
      window.setTimeout(checkReveal, 1100);
      window.addEventListener("resize", checkReveal, { passive: true });
      window.addEventListener("orientationchange", checkReveal, { passive: true });
    } catch (err) {
      root.classList.remove("anim-ready");
      revealDone = revealNodes.map(function () { return true; });
      revealNodes.forEach(markIn);
      countingNodes.forEach(runCounter);
    }
  }

  /* ---------- 鼠标跟随光效 + Hero 多层视差 ---------- */
  var canHover = window.matchMedia && window.matchMedia("(hover: hover) and (pointer: fine)").matches;
  var heroVisual = document.getElementById("heroVisual");
  var tiltFrame = document.getElementById("tiltFrame");
  var heroStage = heroVisual ? heroVisual.querySelector(".hero-stage") : null;
  var parallaxNodes = heroStage ? Array.prototype.slice.call(heroStage.querySelectorAll("[data-depth]")) : [];
  var cursorGlow = document.getElementById("cursorGlow");

  if (canHover && !reduceMotion) {
    // 光晕位置用缓动插值平滑跟随，避免生硬跳动
    var targetX = -999, targetY = -999, glowX = -999, glowY = -999;
    var glowVisible = false;
    var rafId = null;

    function tickGlow() {
      glowX += (targetX - glowX) * 0.14;
      glowY += (targetY - glowY) * 0.14;
      if (cursorGlow) {
        cursorGlow.style.setProperty("--gx", glowX.toFixed(1) + "px");
        cursorGlow.style.setProperty("--gy", glowY.toFixed(1) + "px");
      }
      // 尚未接近目标则继续插值
      if (Math.abs(targetX - glowX) > 0.5 || Math.abs(targetY - glowY) > 0.5) {
        rafId = window.requestAnimationFrame(tickGlow);
      } else {
        rafId = null;
      }
    }
    function startGlowLoop() {
      if (!rafId) rafId = window.requestAnimationFrame(tickGlow);
    }

    window.addEventListener("pointermove", function (e) {
      if (e.pointerType && e.pointerType !== "mouse") return;
      targetX = e.clientX;
      targetY = e.clientY;
      if (!glowVisible) {
        glowVisible = true;
        glowX = targetX;
        glowY = targetY;
        if (cursorGlow) cursorGlow.classList.add("visible");
      }
      startGlowLoop();

      // 悬停可点击元素/卡片时光晕放大变亮
      if (cursorGlow) {
        var hot = e.target && e.target.closest &&
          e.target.closest("a, button, .card, .dl-card, .platform, .float-card, .shot-tab");
        cursorGlow.classList.toggle("hot", !!hot);
      }

      // Hero 区域：多层视差 + 倾斜跟随鼠标
      if (heroVisual && heroStage) {
        var rect = heroVisual.getBoundingClientRect();
        var inHero = e.clientX >= rect.left - 120 && e.clientX <= rect.right + 120 &&
                     e.clientY >= rect.top - 120 && e.clientY <= rect.bottom + 120;
        var mx = inHero ? Math.max(-1, Math.min(1, (e.clientX - (rect.left + rect.width / 2)) / (rect.width / 2))) : 0;
        var my = inHero ? Math.max(-1, Math.min(1, (e.clientY - (rect.top + rect.height / 2)) / (rect.height / 2))) : 0;
        parallaxNodes.forEach(function (node) {
          var depth = Number(node.getAttribute("data-depth")) || 0;
          node.style.translate = (mx * depth).toFixed(1) + "px " + (my * depth).toFixed(1) + "px";
        });
        if (tiltFrame) {
          tiltFrame.style.setProperty("--rx", (mx * 8).toFixed(2));
          tiltFrame.style.setProperty("--ry", (-my * 7).toFixed(2));
        }
      }
    }, { passive: true });

    function resetParallax() {
      parallaxNodes.forEach(function (node) { node.style.translate = "0px 0px"; });
      if (tiltFrame) { tiltFrame.style.setProperty("--rx", "0"); tiltFrame.style.setProperty("--ry", "0"); }
    }
    document.addEventListener("pointerleave", function () {
      glowVisible = false;
      if (cursorGlow) { cursorGlow.classList.remove("visible", "hot"); }
      resetParallax();
    });
    if (heroVisual) heroVisual.addEventListener("pointerleave", resetParallax);
    window.addEventListener("blur", function () {
      glowVisible = false;
      if (cursorGlow) cursorGlow.classList.remove("visible", "hot");
    });
  }

  /* ---------- Screenshot showcase ---------- */
  var shots = Array.prototype.slice.call(document.querySelectorAll(".shot"));
  var tabs = Array.prototype.slice.call(document.querySelectorAll(".shot-tab"));
  var shotProgress = document.getElementById("shotProgress");
  var currentShot = 0;
  var shotTimer = null;
  var shotPaused = false;

  function showShot(index) {
    if (!shots.length || index < 0 || index >= shots.length) return;
    currentShot = index;
    shots.forEach(function (shot, i) { shot.classList.toggle("is-active", i === index); });
    tabs.forEach(function (tab, i) {
      tab.classList.toggle("is-active", i === index);
      tab.setAttribute("aria-selected", i === index ? "true" : "false");
    });
  }
  function restartShotProgress() {
    if (!shotProgress) return;
    shotProgress.classList.remove("run");
    void shotProgress.offsetWidth;
    if (!reduceMotion) shotProgress.classList.add("run");
  }
  function restartAuto() {
    if (shotTimer) window.clearInterval(shotTimer);
    if (reduceMotion) return;
    restartShotProgress();
    if (shotPaused) return;
    shotTimer = window.setInterval(function () { showShot((currentShot + 1) % shots.length); }, 5600);
  }
  tabs.forEach(function (tab) {
    tab.addEventListener("click", function () {
      showShot(Number(tab.getAttribute("data-target")) || 0);
      restartAuto();
    });
  });
  var showcase = document.querySelector(".showcase");
  if (showcase) {
    showcase.addEventListener("pointerenter", function (e) {
      if (e.pointerType === "touch") return;
      shotPaused = true;
      if (shotTimer) { window.clearInterval(shotTimer); shotTimer = null; }
    });
    showcase.addEventListener("pointerleave", function (e) {
      if (e.pointerType === "touch") return;
      shotPaused = false;
      restartAuto();
    });
    showcase.addEventListener("focusin", function () { shotPaused = true; if (shotTimer) { window.clearInterval(shotTimer); shotTimer = null; } });
    showcase.addEventListener("focusout", function () { shotPaused = false; restartAuto(); });
  }
  showShot(0);
  restartAuto();

  /* ---------- Changelog ---------- */
  var FALLBACK_RELEASE = {
    tag: "v1.4.0",
    name: "Cube Launcher 1.4.0",
    date: "2026-12-20",
    body: "## 这一版做了三件大事\n\n### 1. 移除手机 APP，专注桌面端\nCube APP 安卓端已彻底移除。启动器回归桌面本身，继续把 Windows 与 Linux 两个版本打磨好。\n\n### 2. 基岩版 / Rust 版，一键直达\n游戏下载页新增「基岩版 / Rust 版」分类，收录三个来源，点一下就打开官网或下载页：\n\n- **Horizon** — 用 Rust 从零重写的 Java 版 26.3，读取原版存档、连接 Java 服务器，帧率更高。\n- **Cinnabar** — 用 Rust 重写的基岩版客户端，可连真实基岩服务器、Realms 与好友世界。\n- **官方基岩版 Bedrock** — Mojang 官方 C++ 客户端，Windows 通过微软商店安装。\n\n> 说明：Horizon 与 Cinnabar 是非官方开源项目，需自备正版 Minecraft；Cube Launcher 只做引导跳转，不内置或捆绑任何游戏文件。\n\n### 3. 节日菜单，逢节换装\n启动器现在会记住每一个节日。圣诞节、元旦、春节、情人节、愚人节、劳动节、儿童节、中秋、国庆、万圣节——到了日子，主题色自动换成节日色，左上角出现节日徽章，点开就是一句祝福。\n\n## 下载\n\n- `CubeLauncher_x64.exe` — Windows 单文件版，需要 .NET 8 Desktop Runtime（x64）\n- `CubeLauncher-win64-1.4.0.zip` — exe + 使用说明的打包版\n- `CubeLauncher-linux-x64-1.4.0.tar.gz` — Linux x64 自包含版，无需额外运行时\n- `CubeLauncher-1.4.0-source.zip` — 完整源码（GPL-3.0）\n\n感谢使用 Cube Launcher。打开，就是方块世界。",
  };

  function escapeHtml(text) {
    return String(text)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  function inlineMd(text) {
    var out = escapeHtml(text);
    out = out.replace(/`([^`]+)`/g, "<code>$1</code>");
    out = out.replace(/\[([^\]]+)\]\((https?:[^)]+)\)/g, '<a href="$2" target="_blank" rel="noopener">$1</a>');
    out = out.replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>");
    return out;
  }

  function renderMarkdown(md) {
    var lines = String(md || "").replace(/\r\n/g, "\n").split("\n");
    var html = [];
    var listOpen = false;
    var quoteOpen = false;
    var paragraph = [];

    function flushParagraph() {
      if (paragraph.length) {
        html.push("<p>" + inlineMd(paragraph.join(" ")) + "</p>");
        paragraph = [];
      }
    }
    function closeList() {
      if (listOpen) { html.push("</ul>"); listOpen = false; }
    }
    function closeQuote() {
      if (quoteOpen) { html.push("</blockquote>"); quoteOpen = false; }
    }

    lines.forEach(function (raw) {
      var line = raw.trim();
      if (!line) {
        flushParagraph(); closeList(); closeQuote();
        return;
      }
      var heading = line.match(/^(#{1,3})\s+(.+)$/);
      if (heading) {
        flushParagraph(); closeList(); closeQuote();
        var level = heading[1].length === 1 ? 2 : heading[1].length === 2 ? 3 : 4;
        html.push("<h" + level + ">" + inlineMd(heading[2]) + "</h" + level + ">");
        return;
      }
      if (/^>\s?/.test(line)) {
        flushParagraph(); closeList();
        if (!quoteOpen) { html.push("<blockquote>"); quoteOpen = true; }
        html.push("<p>" + inlineMd(line.replace(/^>\s?/, "")) + "</p>");
        return;
      }
      closeQuote();
      var bullet = line.match(/^[-*]\s+(.+)$/);
      if (bullet) {
        flushParagraph();
        if (!listOpen) { html.push("<ul>"); listOpen = true; }
        html.push("<li>" + inlineMd(bullet[1]) + "</li>");
        return;
      }
      closeList();
      paragraph.push(line);
    });
    flushParagraph(); closeList(); closeQuote();
    return html.join("\n");
  }

  function renderRelease(release) {
    var card = document.getElementById("changelogCard");
    if (!card) return;
    var date = release.date || "";
    if (!date && release.published_at) date = String(release.published_at).slice(0, 10);
    var meta = '<div class="changelog-meta"><span>' + escapeHtml(release.tag || "v1.4.0") + "</span>" +
      (date ? "<span>" + escapeHtml(date) + "</span>" : "") + "<span>GPL-3.0</span></div>";
    card.innerHTML = meta + renderMarkdown(release.body || "");
    var dateEl = document.getElementById("releaseDate");
    if (dateEl && date) dateEl.textContent = date;
  }

  function versionAtLeast(tag, major, minor, patch) {
    var parts = String(tag || "").replace(/^v/i, "").split(".").map(function (n) { return parseInt(n, 10) || 0; });
    var target = [major, minor, patch];
    for (var i = 0; i < 3; i++) {
      if ((parts[i] || 0) > target[i]) return true;
      if ((parts[i] || 0) < target[i]) return false;
    }
    return true;
  }

  renderRelease(FALLBACK_RELEASE);
  if (window.fetch) {
    var controller = window.AbortController ? new AbortController() : null;
    var timeout = controller ? window.setTimeout(function () { controller.abort(); }, 4500) : null;
    fetch("https://api.github.com/repos/cn0323/Cube-launcher/releases/latest", {
      headers: { "Accept": "application/vnd.github+json" },
      signal: controller ? controller.signal : undefined
    })
      .then(function (res) { return res.ok ? res.json() : Promise.reject(new Error("http " + res.status)); })
      .then(function (data) {
        if (timeout) window.clearTimeout(timeout);
        if (!data || !data.tag_name || String(data.tag_name).indexOf("v1.") !== 0) return;
        if (!versionAtLeast(data.tag_name, 1, 3, 8)) return;
        renderRelease({
          tag: data.tag_name,
          name: data.name,
          date: data.published_at ? String(data.published_at).slice(0, 10) : "2026-12-20",
          body: data.body || FALLBACK_RELEASE.body
        });
      })
      .catch(function () { if (timeout) window.clearTimeout(timeout); });
  }

  /* ---------- Footer year ---------- */
  var yearEl = document.getElementById("year");
  if (yearEl) yearEl.textContent = String(new Date().getFullYear());
})();
