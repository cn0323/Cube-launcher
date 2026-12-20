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
    menuToggle.addEventListener("click", function () {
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
      if (progress) progress.style.width = Math.min(100, (y / max) * 100) + "%";
      if (header) header.classList.toggle("is-scrolled", y > 6);
    });
  }
  window.addEventListener("scroll", onScroll, { passive: true });
  onScroll();

  /* ---------- Reveal on scroll ---------- */
  var revealNodes = Array.prototype.slice.call(document.querySelectorAll(".reveal"));
  if ("IntersectionObserver" in window && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
    var observer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (entry.isIntersecting) {
          entry.target.classList.add("in");
          observer.unobserve(entry.target);
        }
      });
    }, { threshold: 0.12, rootMargin: "0px 0px -40px 0px" });
    revealNodes.forEach(function (node) { observer.observe(node); });
  } else {
    revealNodes.forEach(function (node) { node.classList.add("in"); });
  }

  /* ---------- Hero pointer tilt ---------- */
  var heroVisual = document.getElementById("heroVisual");
  var tiltFrame = document.getElementById("tiltFrame");
  if (heroVisual && tiltFrame && window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
    heroVisual.addEventListener("pointermove", function (e) {
      var rect = heroVisual.getBoundingClientRect();
      var px = (e.clientX - rect.left) / rect.width - 0.5;
      var py = (e.clientY - rect.top) / rect.height - 0.5;
      tiltFrame.style.setProperty("--rx", (px * 7).toFixed(2));
      tiltFrame.style.setProperty("--ry", (-py * 6).toFixed(2));
    });
    heroVisual.addEventListener("pointerleave", function () {
      tiltFrame.style.setProperty("--rx", "0");
      tiltFrame.style.setProperty("--ry", "0");
    });
  }

  /* ---------- Screenshot showcase ---------- */
  var shots = Array.prototype.slice.call(document.querySelectorAll(".shot"));
  var tabs = Array.prototype.slice.call(document.querySelectorAll(".shot-tab"));
  var currentShot = 0;
  var shotTimer = null;

  function showShot(index) {
    if (!shots.length || index < 0 || index >= shots.length) return;
    currentShot = index;
    shots.forEach(function (shot, i) { shot.classList.toggle("is-active", i === index); });
    tabs.forEach(function (tab, i) {
      tab.classList.toggle("is-active", i === index);
      tab.setAttribute("aria-selected", i === index ? "true" : "false");
    });
  }
  function restartAuto() {
    if (shotTimer) window.clearInterval(shotTimer);
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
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
    showcase.addEventListener("pointerenter", function () { if (shotTimer) window.clearInterval(shotTimer); });
    showcase.addEventListener("pointerleave", restartAuto);
    showcase.addEventListener("focusin", function () { if (shotTimer) window.clearInterval(shotTimer); });
    showcase.addEventListener("focusout", restartAuto);
  }
  showShot(0);
  restartAuto();

  /* ---------- Changelog ---------- */
  var FALLBACK_RELEASE = {
    tag: "v1.3.7",
    name: "Cube Launcher 1.3.7 · Linux 版与 Cube APP",
    date: "2026-12-20",
    body: "## 桌面端：更细的动效，离线也能聊\n\n- **设置页滚动动态模糊**：设置页内容向上滚出时顶部出现渐进模糊带，停在顶部时自动收起；列表页动态模糊保持不变\n- **Cubi 切换动画补上了**：接入整页过渡，和其它页面一样有淡入、滑入和逐项回弹\n- **Cubi 不配置模型也能正常对话**：离线知识库扩充到 Java、内存、Mod、Forge / Fabric / NeoForge、整合包、联机、光影、附魔、红石、开服等；支持时间日期、四则运算、抛硬币、骰子、讲笑话、安慰与夸奖\n- **右上角时间显示到秒**：主页时钟改为 `HH:mm:ss`，每秒刷新\n- **窗口按钮悬停动态晕染**：最小化、最大化、主题切换、关闭按钮悬停时出现模糊光晕、扩散涟漪与呼吸脉动\n\n## 官网焕新\n\n- 整体改成更简洁明了的现代卡片风，保留功能、截图、五个下载入口、更新日志与致谢\n- 全面适配手机端：汉堡抽屉导航、单列堆叠、安全区适配；支持深浅主题、滚动进度条、滚动浮现、截图轮播与鼠标视差\n\n## 新平台\n\n- **Linux 原生版**：Avalonia 11.3 自包含单文件，不依赖 Wine 与 .NET 运行时；支持离线账户、官方版本清单、版本下载安装启动、Java 检测、日志与离线 Cubi\n- **Cube APP 安卓版 1.0.0**：原生 WebView + 离线界面，支持账户管理、版本清单与文件下载、Modrinth 资源浏览下载、服务器状态查询、离线 Cubi、主题与强调色\n\n## 安装\n\n- Windows：`CubeLauncher_x64.exe`（单文件，需要 .NET 8 Desktop Runtime）或 `CubeLauncher-win64.zip`\n- Linux：`CubeLauncher-linux-x64.tar.gz`，解压后 `chmod +x CubeLauncher && ./CubeLauncher`\n- Android：`CubeAPP-android-1.0.0.apk`\n\n> 说明：Linux 版暂不含正版登录、联机与 Mod 下载；Cube APP 暂不能在应用内直接启动游戏。界面切换动画的缓动与逐项进出场编排移植自 PCL2（Meloong-Git/PCL）公开源码，遵循其原许可说明。"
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
    var meta = '<div class="changelog-meta"><span>' + escapeHtml(release.tag || "v1.3.7") + "</span>" +
      (date ? "<span>" + escapeHtml(date) + "</span>" : "") + "<span>GPL-3.0</span></div>";
    card.innerHTML = meta + renderMarkdown(release.body || "");
    var dateEl = document.getElementById("releaseDate");
    if (dateEl && date) dateEl.textContent = date;
  }

  renderRelease(FALLBACK_RELEASE);
  if (window.fetch) {
    fetch("https://api.github.com/repos/cn0323/Cube-launcher/releases/latest", { headers: { "Accept": "application/vnd.github+json" } })
      .then(function (res) { return res.ok ? res.json() : Promise.reject(new Error("http " + res.status)); })
      .then(function (data) {
        if (!data || !data.tag_name || String(data.tag_name).indexOf("v1.") !== 0) return;
        renderRelease({
          tag: data.tag_name,
          name: data.name,
          date: data.published_at ? String(data.published_at).slice(0, 10) : "",
          body: data.body || ""
        });
      })
      .catch(function () { /* keep fallback */ });
  }

  /* ---------- Footer year ---------- */
  var yearEl = document.getElementById("year");
  if (yearEl) yearEl.textContent = String(new Date().getFullYear());
})();
