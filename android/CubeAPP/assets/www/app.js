(function () {
  "use strict";

  /* ================= 基础工具 ================= */
  const $ = (sel, root) => (root || document).querySelector(sel);
  const $$ = (sel, root) => Array.prototype.slice.call((root || document).querySelectorAll(sel));
  const Bridge = window.CubeBridge || null;
  const escapeHtml = (value) => String(value == null ? "" : value)
    .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;").replace(/'/g, "&#39;");

  const STORAGE_KEY = "cubeapp_state_v1";
  const VERSION_CACHE_KEY = "cubeapp_versions_cache_v1";

  const ACCENTS = ["#2196f3", "#7c5cff", "#10b981", "#f97316", "#ec4899", "#ef4444"];
  const DEFAULT_STATE = {
    themeMode: "auto",
    accent: "#2196f3",
    accounts: [],
    selectedAccount: "",
    servers: [],
    selectedVersion: null
  };

  function loadState() {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (raw) {
        const parsed = JSON.parse(raw);
        return Object.assign({}, DEFAULT_STATE, parsed, {
          accounts: Array.isArray(parsed.accounts) ? parsed.accounts : [],
          servers: Array.isArray(parsed.servers) ? parsed.servers : []
        });
      }
    } catch (e) { /* ignore */ }
    return JSON.parse(JSON.stringify(DEFAULT_STATE));
  }
  let state = loadState();
  if (!state.accounts.length) {
    const name = "Player";
    state.accounts.push({ id: "acc_" + Date.now(), name: name, uuid: offlineUuid(name), type: "离线账户", createdAt: Date.now() });
    state.selectedAccount = name;
  }
  if (!state.accounts.some((a) => a.name === state.selectedAccount)) {
    state.selectedAccount = state.accounts[0].name;
  }
  function saveState() {
    try { localStorage.setItem(STORAGE_KEY, JSON.stringify(state)); } catch (e) { /* ignore */ }
  }

  function offlineUuid(name) {
    let h1 = 0x811c9dc5, h2 = 0x9e3779b9, h3 = 0x85ebca6b, h4 = 0xc2b2ae35;
    const input = "OfflinePlayer:" + name;
    for (let i = 0; i < input.length; i++) {
      const c = input.charCodeAt(i);
      h1 = Math.imul(h1 ^ c, 16777619);
      h2 = Math.imul(h2 ^ (c + i), 2246822519);
      h3 = Math.imul(h3 ^ (c * 31), 3266489917);
      h4 = Math.imul(h4 ^ (c * 17 + i), 668265263);
    }
    const hex = (n) => (n >>> 0).toString(16).padStart(8, "0");
    const s = hex(h1) + hex(h2) + hex(h3) + hex(h4);
    return (s.slice(0, 8) + "-" + s.slice(8, 12) + "-3" + s.slice(13, 16) + "-8" + s.slice(17, 20) + "-" + s.slice(20, 32)).toLowerCase();
  }

  function colorForName(name) {
    const palette = ["#2196f3", "#7c5cff", "#10b981", "#f97316", "#ec4899", "#06b6d4", "#eab308", "#ef4444"];
    let hash = 0;
    for (let i = 0; i < String(name).length; i++) hash = (hash * 31 + String(name).charCodeAt(i)) | 0;
    return palette[Math.abs(hash) % palette.length];
  }

  function formatNumber(value) {
    const n = Number(value) || 0;
    if (n >= 100000000) return (n / 100000000).toFixed(1).replace(/\.0$/, "") + " 亿";
    if (n >= 10000) return (n / 10000).toFixed(1).replace(/\.0$/, "") + " 万";
    if (n >= 1000) return (n / 1000).toFixed(1).replace(/\.0$/, "") + "k";
    return String(n);
  }
  function formatBytes(bytes) {
    const n = Number(bytes) || 0;
    if (n >= 1073741824) return (n / 1073741824).toFixed(2) + " GB";
    if (n >= 1048576) return (n / 1048576).toFixed(1) + " MB";
    if (n >= 1024) return (n / 1024).toFixed(0) + " KB";
    return n + " B";
  }
  function hexToRgba(hex, alpha) {
    const m = /^#?([a-f\d]{2})([a-f\d]{2})([a-f\d]{2})$/i.exec(hex);
    if (!m) return "rgba(33,150,243," + alpha + ")";
    return "rgba(" + parseInt(m[1], 16) + "," + parseInt(m[2], 16) + "," + parseInt(m[3], 16) + "," + alpha + ")";
  }

  let toastTimer = null;
  function toast(message) {
    const el = $("#toast");
    if (!el) return;
    el.textContent = message;
    el.classList.add("show");
    if (toastTimer) clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove("show"), 2200);
  }

  /* ================= 原生桥接与网络 ================= */
  let deviceInfo = { bridge: false, model: "浏览器预览", android: "-", version: "1.0.0" };
  if (Bridge && Bridge.getDeviceInfo) {
    try { deviceInfo = JSON.parse(Bridge.getDeviceInfo()); } catch (e) { /* ignore */ }
  }

  function nativeHttpGet(url) {
    return new Promise((resolve, reject) => {
      if (!Bridge || !Bridge.httpGet) { reject(new Error("no bridge")); return; }
      try {
        const text = Bridge.httpGet(url);
        if (typeof text === "string" && text.indexOf("ERROR:") === 0) reject(new Error(text.slice(6)));
        else resolve(text);
      } catch (e) { reject(e); }
    });
  }

  async function apiText(url) {
    try {
      const res = await fetch(url, { headers: { Accept: "application/json, text/plain, */*" }, cache: "no-store" });
      if (!res.ok) throw new Error("HTTP " + res.status);
      return await res.text();
    } catch (e) {
      if (Bridge && Bridge.httpGet) return await nativeHttpGet(url);
      throw e;
    }
  }
  async function apiJson(url) {
    const text = await apiText(url);
    return JSON.parse(text);
  }

  function openExternal(url) {
    if (!url) return;
    if (Bridge && Bridge.openUrl) Bridge.openUrl(url);
    else window.open(url, "_blank");
  }
  function downloadFile(url, filename, title) {
    if (!url) { toast("没有可下载的地址"); return; }
    if (Bridge && Bridge.downloadUrl) {
      Bridge.downloadUrl(url, filename || "download.bin", title || filename || "Cube APP 下载");
      toast("已交给系统下载：" + (filename || "文件"));
    } else {
      const a = document.createElement("a");
      a.href = url; a.download = filename || ""; a.target = "_blank"; a.rel = "noopener";
      document.body.appendChild(a); a.click(); a.remove();
      toast("已打开下载链接");
    }
  }
  function copyText(text) {
    if (Bridge && Bridge.copyText) { Bridge.copyText(text); return; }
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).then(() => toast("已复制"), () => toast("复制失败"));
    } else toast("复制失败");
  }

  /* ================= 主题和强调色 ================= */
  const themeMedia = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;
  function resolvedTheme() {
    if (state.themeMode === "light" || state.themeMode === "dark") return state.themeMode;
    return themeMedia && themeMedia.matches ? "dark" : "light";
  }
  function applyTheme() {
    const theme = resolvedTheme();
    document.documentElement.setAttribute("data-theme", theme);
    const bg = theme === "dark" ? "#090d13" : "#f4f6fa";
    const meta = $("#themeMeta");
    if (meta) meta.setAttribute("content", bg);
    if (Bridge && Bridge.setStatusBar) {
      try { Bridge.setStatusBar(bg, theme === "dark"); } catch (e) { /* ignore */ }
    }
    const btn = $("#themeBtn");
    if (btn) {
      btn.innerHTML = theme === "dark"
        ? '<svg viewBox="0 0 24 24" width="18" height="18"><circle cx="12" cy="12" r="4" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="M12 2.8v2.1M12 19.1v2.1M2.8 12h2.1M19.1 12h2.1M5.5 5.5 7 7M17 17l1.5 1.5M18.5 5.5 17 7M7 17l-1.5 1.5" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg>'
        : '<svg viewBox="0 0 24 24" width="18" height="18"><path d="M20 14.2A8.3 8.3 0 0 1 9.8 4a8.3 8.3 0 1 0 10.2 10.2Z" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/></svg>';
    }
    renderThemeSeg();
  }
  function applyAccent() {
    const accent = state.accent || ACCENTS[0];
    document.documentElement.style.setProperty("--accent", accent);
    document.documentElement.style.setProperty("--accent-soft", hexToRgba(accent, 0.13));
    renderSwatches();
  }
  function renderThemeSeg() {
    $$("#themeSeg .seg").forEach((btn) => {
      btn.classList.toggle("active", btn.getAttribute("data-theme-mode") === state.themeMode);
    });
  }
  function renderSwatches() {
    const box = $("#accentSwatches");
    if (!box) return;
    box.innerHTML = ACCENTS.map((color) =>
      '<button class="swatch pressable' + (color === state.accent ? " active" : "") + '" style="background:' + color + '" data-accent="' + color + '" aria-label="强调色 ' + color + '"></button>'
    ).join("");
  }
  if (themeMedia) {
    const handler = () => { if (state.themeMode === "auto") applyTheme(); };
    if (themeMedia.addEventListener) themeMedia.addEventListener("change", handler);
    else if (themeMedia.addListener) themeMedia.addListener(handler);
  }

  /* ================= 导航与浮层 ================= */
  const PAGE_META = {
    home: ["首页", "Cube APP · 随身方块助手"],
    versions: ["版本", "Minecraft 官方版本下载"],
    resources: ["资源", "Modrinth 模组与资源"],
    cubi: ["Cubi", "离线知识对话"],
    me: ["我的", "设置与关于"]
  };
  let activeTab = "home";
  const loadedTabs = {};

  function switchTab(tab) {
    if (!PAGE_META[tab]) return;
    activeTab = tab;
    $$(".view").forEach((view) => view.classList.toggle("active", view.id === "view-" + tab));
    $$(".tab").forEach((btn) => btn.classList.toggle("active", btn.getAttribute("data-tab") === tab));
    const meta = PAGE_META[tab];
    $("#topTitle").textContent = meta[0];
    $("#topSub").textContent = meta[1];
    if (tab === "versions" && !loadedTabs.versions) { loadedTabs.versions = true; loadVersions(false); }
    if (tab === "resources" && !loadedTabs.resources) { loadedTabs.resources = true; loadResources(); }
    if (tab === "cubi") scrollChatToEnd();
    if (tab === "me") renderMe();
  }

  const overlayStack = [];
  function pushOverlay(closeFn) {
    overlayStack.push(closeFn);
    try { history.pushState({ overlay: true }, ""); } catch (e) { /* ignore */ }
  }
  function closeTopOverlay() {
    if (overlayStack.length) history.back();
  }
  window.addEventListener("popstate", () => {
    if (overlayStack.length) {
      const closeFn = overlayStack.pop();
      try { closeFn(); } catch (e) { /* ignore */ }
    }
  });

  function openSheet(id) {
    const sheet = $("#" + id);
    if (!sheet) return;
    if (id === "sheet-accounts") renderAccounts();
    if (id === "sheet-servers") { renderServers(); checkAllServers(); }
    sheet.classList.add("open");
    document.body.style.overflow = "hidden";
    pushOverlay(() => {
      sheet.classList.remove("open");
    });
  }

  function openModal(title, html) {
    const backdrop = $("#modalBackdrop");
    $("#modalTitle").textContent = title;
    $("#modalBody").innerHTML = html;
    backdrop.classList.add("open");
    pushOverlay(() => backdrop.classList.remove("open"));
    return $("#modalBody");
  }
  $("#modalBackdrop").addEventListener("click", (e) => {
    if (e.target === $("#modalBackdrop")) closeTopOverlay();
  });
  $("#modalClose").addEventListener("click", () => closeTopOverlay());

  /* 水波纹 */
  document.addEventListener("pointerdown", (e) => {
    const target = e.target.closest && e.target.closest(".pressable");
    if (!target) return;
    const rect = target.getBoundingClientRect();
    const size = Math.max(rect.width, rect.height) * 1.6;
    const ripple = document.createElement("span");
    ripple.className = "ripple";
    ripple.style.width = size + "px";
    ripple.style.height = size + "px";
    ripple.style.left = (e.clientX - rect.left - size / 2) + "px";
    ripple.style.top = (e.clientY - rect.top - size / 2) + "px";
    target.appendChild(ripple);
    setTimeout(() => ripple.remove(), 580);
  }, { passive: true });

  /* ================= 首页时钟 ================= */
  let lastClockSecond = "";
  function updateClock() {
    const now = new Date();
    const pad = (n) => String(n).padStart(2, "0");
    const time = pad(now.getHours()) + ":" + pad(now.getMinutes()) + ":" + pad(now.getSeconds());
    if (time !== lastClockSecond) {
      lastClockSecond = time;
      const clockEl = $("#homeClock");
      if (clockEl) clockEl.textContent = time;
      const dateEl = $("#homeDate");
      if (dateEl) {
        const weekdays = ["星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六"];
        dateEl.textContent = (now.getMonth() + 1) + "月" + now.getDate() + "日 · " + weekdays[now.getDay()];
      }
    }
  }
  function greeting() {
    const hour = new Date().getHours();
    if (hour < 5) return "夜深了";
    if (hour < 11) return "早上好";
    if (hour < 14) return "中午好";
    if (hour < 18) return "下午好";
    return "晚上好";
  }

  /* ================= 首页渲染 ================= */
  function selectedAccount() {
    return state.accounts.find((a) => a.name === state.selectedAccount) || state.accounts[0] || null;
  }
  function renderHome() {
    const account = selectedAccount();
    const name = account ? account.name : "玩家";
    $("#homeGreeting").textContent = greeting() + "，" + name;
    $("#avatarText").textContent = name.slice(0, 1).toUpperCase();
    $("#avatarBtn").style.background = hexToRgba(colorForName(name), 0.15);
    $("#avatarBtn").style.color = colorForName(name);
    $("#quickAccounts").textContent = state.accounts.length + " 个账户";
    $("#quickServers").textContent = state.servers.length + " 个服务器";
    $("#quickVersion").textContent = state.selectedVersion ? state.selectedVersion.id : "未选择";
    $("#statAccounts").textContent = String(state.accounts.length);
    $("#statServers").textContent = String(state.servers.length);
    $("#statVersion").textContent = state.selectedVersion ? state.selectedVersion.id : "-";
    $("#meAccounts").textContent = state.accounts.length + " 个账户 ›";
    $("#meServers").textContent = state.servers.length + " 个服务器 ›";

    const card = $("#homeVersionCard");
    const version = state.selectedVersion;
    if (version) {
      const initial = version.id.slice(0, 1).toUpperCase();
      card.innerHTML =
        '<div class="v-ico">' + escapeHtml(initial) + '</div>' +
        '<div class="v-info"><b>' + escapeHtml(version.id) + '</b><small>' +
        escapeHtml(typeLabel(version.type) + " · " + (version.releaseTime ? String(version.releaseTime).slice(0, 10) : "")) +
        '</small></div><button class="chip-btn pressable" id="homeVersionDetail">详情</button>';
    } else {
      card.innerHTML =
        '<div class="v-ico">?</div><div class="v-info"><b>还没有选择版本</b><small>去版本页挑一个喜欢的版本</small></div>' +
        '<button class="chip-btn pressable" id="homeVersionDetail">去选择</button>';
    }
    const detailBtn = $("#homeVersionDetail");
    if (detailBtn) detailBtn.addEventListener("click", () => {
      if (state.selectedVersion) openVersionDetail(state.selectedVersion);
      else switchTab("versions");
    });
    updateClock();
  }

  /* ================= 账户页 ================= */
  function renderAccounts() {
    const list = $("#accountList");
    if (!list) return;
    if (!state.accounts.length) {
      list.innerHTML = '<div class="empty-state"><b>还没有账户</b>在上方输入玩家名添加一个离线账户。</div>';
      return;
    }
    list.innerHTML = state.accounts.map((account) => {
      const color = colorForName(account.name);
      const selected = account.name === state.selectedAccount;
      return '<div class="account-item' + (selected ? " selected" : "") + '">' +
        '<div class="acc-avatar" style="background:' + color + '">' + escapeHtml(account.name.slice(0, 1).toUpperCase()) + '</div>' +
        '<div class="acc-main"><b>' + escapeHtml(account.name) + (selected ? '<span class="tag green">当前</span>' : '') + '</b>' +
        '<small>' + escapeHtml(account.uuid || offlineUuid(account.name)) + '</small></div>' +
        (selected ? '' : '<button class="mini-btn primary pressable" data-acc-select="' + escapeHtml(account.id) + '">切换</button>') +
        (state.accounts.length > 1 ? '<button class="mini-btn danger pressable" data-acc-delete="' + escapeHtml(account.id) + '">删除</button>' : '') +
        '</div>';
    }).join("");
  }
  function addAccount() {
    const input = $("#accountNameInput");
    let name = (input.value || "").trim();
    if (!name) { toast("请输入玩家名"); return; }
    if (name.length > 16) name = name.slice(0, 16);
    if (state.accounts.some((a) => a.name.toLowerCase() === name.toLowerCase())) { toast("这个账户已经存在"); return; }
    state.accounts.push({ id: "acc_" + Date.now(), name: name, uuid: offlineUuid(name), type: "离线账户", createdAt: Date.now() });
    state.selectedAccount = name;
    saveState();
    input.value = "";
    renderAccounts();
    renderHome();
    toast("已添加账户并切换");
  }

  /* ================= 版本 ================= */
  let versionsAll = [];
  let versionFilter = "release";
  let versionQuery = "";
  let versionLoading = false;

  function typeLabel(type) {
    return type === "release" ? "正式版" : type === "snapshot" ? "快照" : type === "old_beta" ? "旧测试版" : type === "old_alpha" ? "旧 Alpha" : (type || "版本");
  }
  function typeClass(type) {
    if (type === "snapshot") return "snapshot";
    if (type && type.indexOf("old") === 0) return "old";
    return "";
  }

  function loadVersions(force) {
    if (versionLoading) return;
    versionLoading = true;
    const hint = $("#versionHint");
    const list = $("#versionList");
    hint.textContent = "正在读取 Mojang 版本清单…";
    list.innerHTML = '<div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div>';
    if (!force) {
      try {
        const cached = JSON.parse(localStorage.getItem(VERSION_CACHE_KEY) || "null");
        if (cached && cached.ts && Date.now() - cached.ts < 6 * 3600 * 1000 && Array.isArray(cached.versions) && cached.versions.length) {
          versionsAll = cached.versions;
          versionLoading = false;
          renderVersions();
          return;
        }
      } catch (e) { /* ignore */ }
    }
    apiJson("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json")
      .then((data) => {
        versionsAll = (data.versions || []).map((v) => ({
          id: v.id, type: v.type, url: v.url, releaseTime: v.releaseTime, time: v.time
        }));
        try { localStorage.setItem(VERSION_CACHE_KEY, JSON.stringify({ ts: Date.now(), versions: versionsAll })); } catch (e) { /* ignore */ }
        versionLoading = false;
        renderVersions();
      })
      .catch((err) => {
        versionLoading = false;
        try {
          const cached = JSON.parse(localStorage.getItem(VERSION_CACHE_KEY) || "null");
          if (cached && Array.isArray(cached.versions) && cached.versions.length) {
            versionsAll = cached.versions;
            renderVersions();
            hint.textContent = "网络不可用，正在显示上次缓存的版本清单。";
            return;
          }
        } catch (e) { /* ignore */ }
        hint.textContent = "读取版本清单失败：" + (err && err.message ? err.message : "网络错误");
        list.innerHTML = '<div class="empty-state"><b>加载失败</b>检查网络后点右上角刷新再试一次。</div>';
      });
  }

  function renderVersions() {
    const list = $("#versionList");
    const hint = $("#versionHint");
    const query = versionQuery.trim().toLowerCase();
    let items = versionsAll.filter((v) => {
      if (versionFilter === "release" && v.type !== "release") return false;
      if (versionFilter === "snapshot" && v.type !== "snapshot") return false;
      if (query && v.id.toLowerCase().indexOf(query) === -1) return false;
      return true;
    });
    hint.textContent = "共 " + versionsAll.length + " 个版本，当前显示 " + items.length + " 个。点开版本可查看详情并下载。";
    if (!items.length) {
      list.innerHTML = '<div class="empty-state"><b>没有匹配的版本</b>换个关键词或筛选条件试试。</div>';
      return;
    }
    const selectedId = state.selectedVersion ? state.selectedVersion.id : "";
    list.innerHTML = items.slice(0, 120).map((v) => {
      const cls = typeClass(v.type);
      const isSelected = v.id === selectedId;
      return '<button class="v-item pressable ' + cls + (isSelected ? " selected" : "") + '" data-version-id="' + escapeHtml(v.id) + '">' +
        '<div class="v-ico">' + escapeHtml(v.id.slice(0, 1).toUpperCase()) + '</div>' +
        '<div class="v-main"><b>' + escapeHtml(v.id) + '</b><small>' +
        escapeHtml(typeLabel(v.type) + " · " + (v.releaseTime ? v.releaseTime.slice(0, 10) : "未知日期")) + '</small></div>' +
        '<div class="v-side"><span class="v-badge ' + cls + '">' + escapeHtml(typeLabel(v.type)) + '</span>' +
        (isSelected ? '<span class="v-check">已选择</span>' : '') + '</div></button>';
    }).join("");
  }

  function findVersionById(id) {
    return versionsAll.find((v) => v.id === id) || null;
  }
  function setSelectedVersion(version) {
    state.selectedVersion = { id: version.id, type: version.type, releaseTime: version.releaseTime, url: version.url };
    saveState();
    renderHome();
    if (activeTab === "versions") renderVersions();
  }

  function openVersionDetail(version, afterSet) {
    const body = openModal("版本详情", '<div class="detail-desc">正在读取版本信息…</div>');
    const known = findVersionById(version.id);
    const url = (known && known.url) || version.url;
    if (!url) {
      body.innerHTML = '<div class="empty-state"><b>缺少版本信息</b>请刷新版本列表后再试。</div>';
      return;
    }
    apiJson(url).then((detail) => {
      const downloads = detail.downloads || {};
      const client = downloads.client || null;
      const server = downloads.server || null;
      const javaMajor = detail.javaVersion && detail.javaVersion.majorVersion ? detail.javaVersion.majorVersion : (parseInt(String(detail.id).split(".")[1], 10) >= 18 ? 17 : 8);
      const libraries = Array.isArray(detail.libraries) ? detail.libraries.length : 0;
      const assetIndex = detail.assetIndex && detail.assetIndex.id ? detail.assetIndex.id : (detail.assets || "-");
      const chosen = state.selectedVersion && state.selectedVersion.id === version.id;
      body.innerHTML =
        '<div class="detail-hero"><div class="v-ico">' + escapeHtml(detail.id.slice(0, 1).toUpperCase()) + '</div>' +
        '<div><h4>' + escapeHtml(detail.id) + '</h4><p>' + escapeHtml(typeLabel(detail.type)) + ' · ' + escapeHtml(detail.releaseTime ? detail.releaseTime.slice(0, 10) : "") + '</p></div></div>' +
        '<div class="detail-chips"><span class="detail-chip">Java ' + escapeHtml(javaMajor) + '</span><span class="detail-chip">' + libraries + ' 个依赖库</span><span class="detail-chip">资源索引 ' + escapeHtml(assetIndex) + '</span></div>' +
        '<div class="info-grid">' +
        '<div class="info-cell"><small>客户端 Jar</small><b>' + (client ? escapeHtml(formatBytes(client.size)) : "无") + '</b></div>' +
        '<div class="info-cell"><small>服务端 Jar</small><b>' + (server ? escapeHtml(formatBytes(server.size)) : "无") + '</b></div>' +
        '<div class="info-cell"><small>主类</small><b>' + escapeHtml(detail.mainClass || "-") + '</b></div>' +
        '<div class="info-cell"><small>最低启动参数</small><b>' + (detail.arguments ? "支持参数模板" : "旧版参数") + '</b></div>' +
        '</div>' +
        '<div class="detail-actions">' +
        '<button class="btn primary pressable" id="vdSelect">' + (chosen ? "已是当前版本" : "设为当前版本") + '</button>' +
        '<button class="btn ghost pressable" id="vdClient"' + (client ? "" : " disabled") + '>下载客户端 Jar' + (client ? "（" + escapeHtml(formatBytes(client.size)) + "）" : "") + '</button>' +
        '<button class="btn ghost pressable" id="vdJson">下载版本 JSON</button>' +
        (server ? '<button class="btn ghost pressable" id="vdServer">下载服务端 Jar</button>' : '') +
        '<button class="btn ghost pressable" id="vdCopy">复制版本信息</button>' +
        '</div>';
      $("#vdSelect").addEventListener("click", () => {
        setSelectedVersion({ id: detail.id, type: detail.type, releaseTime: detail.releaseTime, url: url });
        toast("已设为当前版本：" + detail.id);
        closeTopOverlay();
        if (typeof afterSet === "function") afterSet();
      });
      if (client) $("#vdClient").addEventListener("click", () => downloadFile(client.url, detail.id + ".jar", "Minecraft " + detail.id + " 客户端"));
      $("#vdJson").addEventListener("click", () => downloadFile(url, detail.id + ".json", "Minecraft " + detail.id + " 版本信息"));
      if (server) $("#vdServer").addEventListener("click", () => downloadFile(server.url, "server-" + detail.id + ".jar", "Minecraft " + detail.id + " 服务端"));
      $("#vdCopy").addEventListener("click", () => copyText(JSON.stringify({ id: detail.id, type: detail.type, java: javaMajor, client: client ? client.url : null, server: server ? server.url : null }, null, 2)));
    }).catch((err) => {
      body.innerHTML = '<div class="empty-state"><b>读取失败</b>' + escapeHtml(err && err.message ? err.message : "网络错误") + '</div>';
    });
  }

  /* ================= 资源（Modrinth） ================= */
  let resourceType = "mod";
  let resourceQuery = "";
  let resourceLoading = false;
  let resourceItems = [];
  let resourceSearchTimer = null;

  function loadResources() {
    if (resourceLoading) return;
    resourceLoading = true;
    const list = $("#resourceList");
    const hint = $("#resourceHint");
    hint.textContent = "正在从 Modrinth 搜索…";
    list.innerHTML = '<div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div>';
    const params = new URLSearchParams();
    params.set("limit", "20");
    params.set("index", resourceQuery.trim() ? "relevance" : "downloads");
    params.set("query", resourceQuery.trim());
    params.set("facets", JSON.stringify([["project_type:" + resourceType]]));
    apiJson("https://api.modrinth.com/v2/search?" + params.toString())
      .then((data) => {
        resourceLoading = false;
        resourceItems = data.hits || [];
        hint.textContent = resourceItems.length ? "共找到 " + resourceItems.length + " 个结果，点开查看详情与下载文件。" : "没有找到相关资源，换个关键词试试。";
        renderResources();
      })
      .catch((err) => {
        resourceLoading = false;
        hint.textContent = "搜索失败：" + (err && err.message ? err.message : "网络错误");
        list.innerHTML = '<div class="empty-state"><b>加载失败</b>检查网络后重试，或换一个关键词。</div>';
      });
  }
  function renderResources() {
    const list = $("#resourceList");
    if (!resourceItems.length) {
      list.innerHTML = '<div class="empty-state"><b>还没有结果</b>试试搜索「Sodium」「Iris」「Fabric API」。</div>';
      return;
    }
    list.innerHTML = resourceItems.map((item) => {
      const icon = item.icon_url
        ? '<img src="' + escapeHtml(item.icon_url) + '" alt="" loading="lazy" onerror="this.style.display=\'none\'" />'
        : escapeHtml((item.title || "?").slice(0, 1).toUpperCase());
      const author = item.author || (item.organization ? item.organization : "Modrinth");
      return '<button class="r-item pressable" data-project-id="' + escapeHtml(item.project_id) + '">' +
        '<div class="r-icon" style="background:' + (item.icon_url ? "var(--card-2)" : colorForName(item.title || "")) + '">' + icon + '</div>' +
        '<div class="r-body"><div class="r-title">' + escapeHtml(item.title) + '</div>' +
        '<div class="r-author">' + escapeHtml(author) + ' · ' + escapeHtml(item.project_type || resourceType) + '</div>' +
        '<div class="r-desc">' + escapeHtml(item.description || "") + '</div>' +
        '<div class="r-stats"><span>↓ ' + formatNumber(item.downloads) + '</span><span>♥ ' + formatNumber(item.follows) +
        '</span><span>' + escapeHtml(item.versions ? item.versions.slice(-1)[0] : "") + '</span></div></div></button>';
    }).join("");
  }
  function openResourceDetail(projectId) {
    const body = openModal("资源详情", '<div class="detail-desc">正在读取项目详情…</div>');
    Promise.all([
      apiJson("https://api.modrinth.com/v2/project/" + encodeURIComponent(projectId)),
      apiJson("https://api.modrinth.com/v2/project/" + encodeURIComponent(projectId) + "/version").catch(() => [])
    ]).then(([project, versions]) => {
      const icon = project.icon_url
        ? '<img src="' + escapeHtml(project.icon_url) + '" alt="" style="width:100%;height:100%;object-fit:cover" />'
        : escapeHtml((project.title || "?").slice(0, 1).toUpperCase());
      const categories = (project.categories || []).slice(0, 8).map((c) => '<span class="detail-chip">' + escapeHtml(c) + '</span>').join("");
      const loaders = (project.loaders || []).slice(0, 6).map((l) => '<span class="detail-chip">' + escapeHtml(l) + '</span>').join("");
      const gameVersions = (project.game_versions || []).slice(-8).reverse().map((v) => '<span class="detail-chip">' + escapeHtml(v) + '</span>').join("");
      const desc = String(project.body || project.description || "").replace(/!\[[^\]]*\]\([^)]*\)/g, "").replace(/\[([^\]]+)\]\([^)]*\)/g, "$1").replace(/[#*`>]/g, "").trim();
      const versionRows = (versions || []).slice(0, 4).map((v) => {
        const files = v.files || [];
        const primary = files.find((f) => f.primary) || files[0];
        if (!primary) return "";
        return '<div class="file-row"><div class="fmain"><b>' + escapeHtml(v.name || v.version_number || "文件") + '</b>' +
          '<small>' + escapeHtml(primary.filename || "") + ' · ' + escapeHtml(formatBytes(primary.size)) +
          ' · ' + escapeHtml((v.game_versions || []).slice(0, 2).join(", ")) + '</small></div>' +
          '<button class="mini-btn primary pressable" data-file-url="' + escapeHtml(primary.url) + '" data-file-name="' + escapeHtml(primary.filename || "download.jar") + '">下载</button></div>';
      }).join("");
      body.innerHTML =
        '<div class="detail-hero"><div class="r-icon" style="background:' + (project.icon_url ? "var(--card-2)" : colorForName(project.title || "")) + '">' + icon + '</div>' +
        '<div><h4>' + escapeHtml(project.title) + '</h4><p>' + escapeHtml(project.project_type || "") + ' · ' + formatNumber(project.downloads) + ' 次下载</p></div></div>' +
        '<div class="detail-chips">' + categories + loaders + '</div>' +
        (project.description ? '<p style="font-size:12.5px;color:var(--text-2);line-height:1.7;margin:4px 0 10px">' + escapeHtml(project.description) + '</p>' : '') +
        '<div class="detail-section-title">最新文件</div>' + (versionRows || '<p class="field-hint">暂无可下载文件。</p>') +
        '<div class="detail-section-title">支持的游戏版本</div><div class="detail-chips">' + (gameVersions || '<span class="detail-chip">未知</span>') + '</div>' +
        '<div class="detail-section-title">项目简介</div><div class="detail-desc">' + escapeHtml(desc.slice(0, 1600) || "暂无简介") + '</div>' +
        '<div class="detail-actions"><button class="btn primary pressable" id="rdOpen">在浏览器打开 Modrinth 页面</button>' +
        '<button class="btn ghost pressable" id="rdCopy">复制项目链接</button></div>';
      $$("[data-file-url]", body).forEach((btn) => btn.addEventListener("click", () => {
        downloadFile(btn.getAttribute("data-file-url"), btn.getAttribute("data-file-name"), project.title + " 文件");
      }));
      const link = "https://modrinth.com/project/" + project.id;
      $("#rdOpen").addEventListener("click", () => openExternal(link));
      $("#rdCopy").addEventListener("click", () => copyText(link));
    }).catch((err) => {
      body.innerHTML = '<div class="empty-state"><b>读取失败</b>' + escapeHtml(err && err.message ? err.message : "网络错误") + '</div>';
    });
  }

  /* ================= 联机服务器 ================= */
  const serverStatus = {};
  const SERVER_SUGGESTIONS = [
    ["Hypixel", "play.hypixel.net"],
    ["CubeCraft", "play.cubecraft.net"],
    ["2b2t", "2b2t.org"],
    ["Minecraft Central", "play.mccentral.org"]
  ];
  function renderServers() {
    const list = $("#serverList");
    if (!list) return;
    if (!state.servers.length) {
      list.innerHTML = '<div class="empty-state"><b>还没有保存服务器</b>在上方填写名称和地址，或者点下面的推荐快速添加。</div>';
      return;
    }
    list.innerHTML = state.servers.map((server) => {
      const status = serverStatus[server.id];
      let statusHtml = '<span class="status-pill"><i></i>未检测</span>';
      if (status && status.loading) statusHtml = '<span class="status-pill checking"><i></i>检测中…</span>';
      if (status && status.error) statusHtml = '<span class="status-pill offline"><i></i>' + escapeHtml(status.error) + '</span>';
      if (status && status.data) {
        const d = status.data;
        if (d.online) {
          const players = d.players ? (d.players.online != null ? d.players.online : "?") + "/" + (d.players.max != null ? d.players.max : "?") : "-";
          statusHtml = '<span class="status-pill online"><i></i>在线</span>' +
            '<span>玩家 ' + escapeHtml(players) + '</span>' +
            (d.version ? '<span>版本 ' + escapeHtml(d.version) + '</span>' : '') +
            (d.motd && d.motd.clean ? '<span style="width:100%;color:var(--muted);overflow:hidden;text-overflow:ellipsis;white-space:nowrap">' + escapeHtml(d.motd.clean[0] || "") + '</span>' : '');
        } else {
          statusHtml = '<span class="status-pill offline"><i></i>离线或无法访问</span>';
        }
      }
      return '<div class="server-item"><div class="server-main"><b>' + escapeHtml(server.name) + '</b>' +
        '<div class="addr">' + escapeHtml(server.address) + '</div><div class="server-status">' + statusHtml + '</div></div>' +
        '<div class="server-actions"><button class="mini-btn primary pressable" data-server-refresh="' + escapeHtml(server.id) + '">检测</button>' +
        '<button class="mini-btn danger pressable" data-server-delete="' + escapeHtml(server.id) + '">删除</button></div></div>';
    }).join("");
  }
  function renderServerSuggestions() {
    const box = $("#serverSuggestions");
    if (!box) return;
    box.innerHTML = SERVER_SUGGESTIONS.map(([name, addr]) =>
      '<button class="seg-chip pressable" data-suggest-addr="' + escapeHtml(addr) + '" data-suggest-name="' + escapeHtml(name) + '">' + escapeHtml(name) + '</button>'
    ).join("");
  }
  function checkServer(id) {
    const server = state.servers.find((s) => s.id === id);
    if (!server) return;
    serverStatus[id] = { loading: true };
    renderServers();
    apiJson("https://api.mcsrvstat.us/3/" + encodeURIComponent(server.address))
      .then((data) => { serverStatus[id] = { data: data }; renderServers(); })
      .catch((err) => { serverStatus[id] = { error: "查询失败" }; renderServers(); });
  }
  function checkAllServers() {
    state.servers.forEach((server, index) => {
      setTimeout(() => checkServer(server.id), index * 160);
    });
  }
  function addServer(name, address) {
    name = (name || "").trim();
    address = (address || "").trim().replace(/^https?:\/\//, "");
    if (!address) { toast("请输入服务器地址"); return false; }
    if (state.servers.some((s) => s.address.toLowerCase() === address.toLowerCase())) { toast("这个服务器已经保存过了"); return false; }
    if (!name) name = address.split(":")[0];
    const server = { id: "srv_" + Date.now(), name: name, address: address, createdAt: Date.now() };
    state.servers.push(server);
    saveState();
    renderServers();
    renderHome();
    checkServer(server.id);
    return true;
  }

  /* ================= Cubi 离线对话 ================= */
  const CHAT_SUGGESTIONS = ["1.20.1 用哪个 Java？", "装了很多 Mod 很卡怎么办？", "Forge 和 Fabric 区别", "讲个笑话"];
  const CHAT_FALLBACKS = [
    "这个问题离线时我了解得还不够。可以问我 Java 版本、内存分配、Mod 排查、版本下载这类问题，也可以让我报时、算算术或讲个笑话。",
    "这句我暂时没匹配到答案。换个说法试试，或者问「怎么装版本」「Java 怎么选」「Mod 冲突怎么办」。",
    "离线知识范围有限，不过启动器和 Minecraft 的常见问题我都能接。也可以到设置里试试桌面端 Cube Launcher。"
  ];
  const CHAT_ENTRIES = [
    { k: ["java", "jdk", "jre", "运行时", "版本不匹配"], a: "Java 版本这样对应：\n• 1.21 及以上 → Java 21\n• 1.18 ~ 1.20.4 → Java 17\n• 1.16.5 及更早 → Java 8\n桌面版「设置 → Java」可以自动扫描并下载 Java。" },
    { k: ["内存", "分配", "卡顿", "掉帧", "outofmemory", "内存不足"], a: "内存建议：8 GB 物理内存分 3~4 GB，16 GB 分 6~8 GB，不要超过物理内存的 60%。装了很多 Mod 还是卡，优先装 Sodium / Lithium 这类优化 Mod。" },
    { k: ["mod", "模组", "冲突", "崩溃", "闪退", "报错", "日志"], a: "排查 Mod 冲突用二分法：先只留一半 Mod 启动，能进游戏说明问题在另一半，反复对半缩小。\n另外确认没有把 Forge 和 Fabric 的 Mod 混装，并查看 logs/latest.log 末尾的报错。" },
    { k: ["forge", "fabric", "neoforge", "quilt", "加载器"], a: "Fabric 轻量、启动快，适合新版本和高帧率优化；Forge 生态老，1.20.1 及以前的大型整合包常用；NeoForge 是 1.20.1 之后从 Forge 分出的分支。同一个实例只能装一种加载器。" },
    { k: ["整合包", "modpack", "curseforge"], a: "整合包自带对应版本的加载器和 Mod。桌面版可以在「下载 → 整合包」里搜索安装，或者把本地整合包拖进启动器窗口；Linux 版和 Cube APP 可以浏览资源，安装建议用桌面版完成后复制实例目录。" },
    { k: ["下载", "速度", "慢", "源", "镜像"], a: "下载慢可以在桌面版「设置 → 下载」把下载源切到 BMCLAPI，并发调到 64 左右；在 Cube APP 里资源文件通过系统下载管理器下载到 Downloads/CubeAPP 目录。" },
    { k: ["账户", "账号", "离线", "正版", "登录"], a: "Cube APP 支持多个离线账户，在「账户管理」里输入名字添加，点选即可切换。微软正版登录目前在 Windows 桌面版可用。" },
    { k: ["皮肤", "披风", "skin", "cape"], a: "换皮肤在桌面版「账户」页：选中账户 → 更换皮肤 → 上传 64×64 PNG，左侧预览可以拖动查看。离线账户皮肤只在本机生效。" },
    { k: ["联机", "服务器", "多人", "好友", "局域网"], a: "在「联机大厅」里保存服务器地址，可以直接查询在线人数和版本。要创建临时房间，桌面版「多人游戏 → 创建房间」支持房间联机。" },
    { k: ["红石", "附魔", "末影龙", "末地", "下界", "末影人"], a: "附魔台周围放 15 个书架可以解锁 30 级附魔；去末地需要末影之眼找到要塞；去下界用 10 个黑曜石搭框架。遇到具体的红石电路问题，可以说说你想实现什么。" },
    { k: ["资源", "modrinth", "光影", "材质", "shader", "材质包"], a: "在「资源」页可以搜索 Modrinth 上的模组、整合包、材质包、光影与数据包，点开项目能查看简介并下载最新文件。" },
    { k: ["更新", "升级", "版本", "启动器"], a: "桌面端 Cube Launcher 最新版本是 1.3.7，发布在 GitHub Releases；本应用 Cube APP 当前版本 1.0.0。" },
    { k: ["你是谁", "cubi", "小库", "名字", "介绍", "能做什么", "帮助", "help"], a: "我是 Cubi，Cube Launcher 的助手。现在是离线对话，不需要配置模型。\n可以问我 Minecraft 的安装、Java、内存、Mod 排错、红石与开服，也可以让我报时、做算术或讲个笑话。" },
    { k: ["你好", "hi", "hello", "嗨", "在吗", "你好吗"], a: "在的，你好呀。今天想聊点什么？可以直接问 Minecraft 和启动器的问题，也可以随便聊聊。" },
    { k: ["谢谢", "thanks", "感谢"], a: "不客气，能帮上忙就好。还有问题随时说。" },
    { k: ["再见", "拜拜", "bye", "晚安"], a: "好的，玩得开心，下次见。" },
    { k: ["笑话", "段子", "逗我", "joke"], a: "苦力怕为什么不去参加聚会？它一激动，大家就都散了。" },
    { k: ["你是谁", "早安", "早上好", "晚上好", "中午好"], a: "你好呀，我是 Cubi。想聊什么直接说。" }
  ];
  let chatMessages = [];
  function pushChat(role, content, animate) {
    chatMessages.push({ role: role, content: content });
    const list = $("#chatList");
    const node = document.createElement("div");
    node.className = "msg " + (role === "user" ? "user" : "bot");
    node.textContent = content;
    list.appendChild(node);
    scrollChatToEnd();
    return node;
  }
  function scrollChatToEnd() {
    requestAnimationFrame(() => {
      const scroll = $("#chatScroll");
      if (scroll) scroll.scrollTop = scroll.scrollHeight;
    });
  }
  function initChat() {
    chatMessages = [];
    $("#chatList").innerHTML = "";
    pushChat("bot", "嗨，我是 Cubi，Cube APP 的助手。\n不配置模型也能直接聊：版本下载、Java、内存、Mod 排错、红石都可以问，也可以让我报时、算算术或讲个笑话。");
    const box = $("#chatSuggest");
    box.innerHTML = CHAT_SUGGESTIONS.map((s) => '<button class="sug-chip pressable">' + escapeHtml(s) + '</button>').join("");
    box.onclick = (e) => {
      const chip = e.target.closest(".sug-chip");
      if (!chip) return;
      $("#chatInput").value = chip.textContent;
      sendChat();
    };
  }
  function offlineReply(input) {
    const text = String(input || "").trim();
    const lower = text.toLowerCase();
    if (!text) return "想说点什么？直接打字就行。";
    if (/^(现在)?(几点|什么时间)|几号|星期几|周几|日期|what time/.test(lower)) {
      const now = new Date();
      const weekdays = ["星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六"];
      const pad = (n) => String(n).padStart(2, "0");
      return "现在是 " + now.getFullYear() + "年" + (now.getMonth() + 1) + "月" + now.getDate() + "日 " + weekdays[now.getDay()] +
        "，" + pad(now.getHours()) + ":" + pad(now.getMinutes()) + ":" + pad(now.getSeconds()) + "。";
    }
    if (/^[\d\s+\-*/().]+$/.test(text) && /\d/.test(text) && /[+\-*/]/.test(text)) {
      try {
        const value = Function('"use strict"; return (' + text + ")")();
        if (typeof value === "number" && isFinite(value)) return text + " = " + String(Math.round(value * 1e6) / 1e6);
      } catch (e) { /* fallthrough */ }
    }
    if (/抛硬币|投硬币/.test(text)) return Math.random() < 0.5 ? "硬币落下——正面。" : "硬币落下——反面。";
    if (/骰子|掷骰/.test(text)) return "骰子滚了一下，点数是 " + (Math.floor(Math.random() * 6) + 1) + "。";
    let best = null, bestScore = 0;
    CHAT_ENTRIES.forEach((entry) => {
      let score = 0;
      entry.k.forEach((keyword) => {
        if (keyword.length < 4 && /^[a-z]+$/.test(keyword)) {
          if (new RegExp("(^|[^a-z0-9])" + keyword + "([^a-z0-9]|$)").test(lower)) score += 1;
        } else if (lower.indexOf(keyword) !== -1) {
          score += keyword.length >= 3 ? 2 : 1;
        }
      });
      if (score > bestScore) { bestScore = score; best = entry.a; }
    });
    if (best && bestScore >= 2) return best;
    if (/[?？]$|吗$|怎么|如何|为什么/.test(text)) return CHAT_FALLBACKS[0];
    return CHAT_FALLBACKS[Math.abs(text.length + text.charCodeAt(0)) % CHAT_FALLBACKS.length];
  }
  function sendChat() {
    const input = $("#chatInput");
    const text = (input.value || "").trim();
    if (!text) return;
    input.value = "";
    input.style.height = "auto";
    pushChat("user", text);
    const typing = document.createElement("div");
    typing.className = "msg bot typing";
    typing.innerHTML = "<i></i><i></i><i></i>";
    $("#chatList").appendChild(typing);
    scrollChatToEnd();
    setTimeout(() => {
      typing.remove();
      pushChat("bot", offlineReply(text));
    }, 360);
  }

  /* ================= 我的 ================= */
  function renderMe() {
    const device = $("#deviceName");
    if (device) device.textContent = deviceInfo.model ? (deviceInfo.android && deviceInfo.android !== "-" ? deviceInfo.model + " · Android " + deviceInfo.android : deviceInfo.model) : "浏览器预览";
    renderThemeSeg();
    renderSwatches();
    renderHome();
  }

  /* ================= 事件绑定 ================= */
  function bindEvents() {
    $$(".tab").forEach((tab) => tab.addEventListener("click", () => switchTab(tab.getAttribute("data-tab"))));

    $("#themeBtn").addEventListener("click", () => {
      state.themeMode = resolvedTheme() === "dark" ? "light" : "dark";
      saveState(); applyTheme(); toast(state.themeMode === "dark" ? "已切换为深色主题" : "已切换为浅色主题");
    });
    $("#avatarBtn").addEventListener("click", () => openSheet("sheet-accounts"));

    $("#homeChooseVersion").addEventListener("click", () => switchTab("versions"));
    $("#homeOpenAccount").addEventListener("click", () => openSheet("sheet-accounts"));
    $("#homeGoVersions").addEventListener("click", () => switchTab("versions"));
    $$("[data-quick]").forEach((btn) => btn.addEventListener("click", () => {
      const action = btn.getAttribute("data-quick");
      if (action === "accounts") openSheet("sheet-accounts");
      else if (action === "servers") openSheet("sheet-servers");
      else if (action === "versions") switchTab("versions");
      else if (action === "resources") switchTab("resources");
    }));

    $$(".sheet-back").forEach((btn) => btn.addEventListener("click", () => closeTopOverlay()));

    /* 账户 */
    $("#accountAddBtn").addEventListener("click", addAccount);
    $("#accountNameInput").addEventListener("keydown", (e) => { if (e.key === "Enter") addAccount(); });
    $("#accountList").addEventListener("click", (e) => {
      const selectBtn = e.target.closest("[data-acc-select]");
      if (selectBtn) {
        const id = selectBtn.getAttribute("data-acc-select");
        const account = state.accounts.find((a) => a.id === id);
        if (account) {
          state.selectedAccount = account.name; saveState();
          renderAccounts(); renderHome(); toast("已切换到 " + account.name);
        }
        return;
      }
      const deleteBtn = e.target.closest("[data-acc-delete]");
      if (deleteBtn) {
        const id = deleteBtn.getAttribute("data-acc-delete");
        if (state.accounts.length <= 1) { toast("至少保留一个账户"); return; }
        const index = state.accounts.findIndex((a) => a.id === id);
        if (index === -1) return;
        const removed = state.accounts.splice(index, 1)[0];
        if (state.selectedAccount === removed.name) state.selectedAccount = state.accounts[0].name;
        saveState(); renderAccounts(); renderHome(); toast("已删除账户：" + removed.name);
      }
    });

    /* 版本筛选 */
    $("#versionSearch").addEventListener("input", (e) => {
      versionQuery = e.target.value || "";
      renderVersions();
    });
    $("#versionFilters").addEventListener("click", (e) => {
      const chip = e.target.closest(".seg-chip");
      if (!chip) return;
      versionFilter = chip.getAttribute("data-filter");
      $$("#versionFilters .seg-chip").forEach((c) => c.classList.toggle("active", c === chip));
      renderVersions();
    });
    $("#versionRefresh").addEventListener("click", () => { loadVersions(true); toast("正在刷新版本清单"); });
    $("#versionList").addEventListener("click", (e) => {
      const item = e.target.closest("[data-version-id]");
      if (!item) return;
      const version = findVersionById(item.getAttribute("data-version-id"));
      if (version) openVersionDetail(version, renderVersions);
    });

    /* 资源 */
    $("#resourceSearch").addEventListener("input", (e) => {
      resourceQuery = e.target.value || "";
      if (resourceSearchTimer) clearTimeout(resourceSearchTimer);
      resourceSearchTimer = setTimeout(loadResources, 380);
    });
    $("#resourceTypes").addEventListener("click", (e) => {
      const chip = e.target.closest(".seg-chip");
      if (!chip) return;
      resourceType = chip.getAttribute("data-type");
      $$("#resourceTypes .seg-chip").forEach((c) => c.classList.toggle("active", c === chip));
      loadResources();
    });
    $("#resourceList").addEventListener("click", (e) => {
      const item = e.target.closest("[data-project-id]");
      if (!item) return;
      openResourceDetail(item.getAttribute("data-project-id"));
    });

    /* 服务器 */
    $("#serverAddBtn").addEventListener("click", () => {
      if (addServer($("#serverNameInput").value, $("#serverAddrInput").value)) {
        $("#serverNameInput").value = ""; $("#serverAddrInput").value = "";
        toast("服务器已保存");
      }
    });
    $("#serverRefreshAll").addEventListener("click", () => { checkAllServers(); toast("正在刷新服务器状态"); });
    $("#serverList").addEventListener("click", (e) => {
      const refreshBtn = e.target.closest("[data-server-refresh]");
      if (refreshBtn) { checkServer(refreshBtn.getAttribute("data-server-refresh")); return; }
      const deleteBtn = e.target.closest("[data-server-delete]");
      if (deleteBtn) {
        const id = deleteBtn.getAttribute("data-server-delete");
        state.servers = state.servers.filter((s) => s.id !== id);
        delete serverStatus[id];
        saveState(); renderServers(); renderHome(); toast("已删除服务器");
      }
    });
    $("#serverSuggestions").addEventListener("click", (e) => {
      const chip = e.target.closest("[data-suggest-addr]");
      if (!chip) return;
      if (addServer(chip.getAttribute("data-suggest-name"), chip.getAttribute("data-suggest-addr"))) toast("已添加推荐服务器");
    });

    /* Cubi */
    $("#chatSend").addEventListener("click", sendChat);
    const chatInput = $("#chatInput");
    chatInput.addEventListener("keydown", (e) => {
      if (e.key === "Enter" && !e.shiftKey) { e.preventDefault(); sendChat(); }
    });
    chatInput.addEventListener("input", () => {
      chatInput.style.height = "auto";
      chatInput.style.height = Math.min(110, chatInput.scrollHeight) + "px";
    });
    $("#chatClear").addEventListener("click", () => { initChat(); toast("对话已清空"); });

    /* 我的 */
    $("#themeSeg").addEventListener("click", (e) => {
      const btn = e.target.closest(".seg");
      if (!btn) return;
      state.themeMode = btn.getAttribute("data-theme-mode");
      saveState(); applyTheme(); toast(state.themeMode === "auto" ? "主题跟随系统" : state.themeMode === "dark" ? "已切换为深色主题" : "已切换为浅色主题");
    });
    $("#accentSwatches").addEventListener("click", (e) => {
      const swatch = e.target.closest(".swatch");
      if (!swatch) return;
      state.accent = swatch.getAttribute("data-accent");
      saveState(); applyAccent(); toast("强调色已更新");
    });
    $("#meClearData").addEventListener("click", () => {
      const body = openModal("清空本地数据", '<p style="color:var(--text-2);line-height:1.75">会清空本机保存的账户、服务器、已选版本、主题设置与缓存的版本清单，操作无法撤销。</p>' +
        '<div class="detail-actions"><button class="btn ghost pressable" id="clearCancel">取消</button><button class="btn primary pressable" id="clearConfirm" style="background:var(--danger);box-shadow:none">确认清空</button></div>');
      $("#clearCancel").addEventListener("click", () => closeTopOverlay());
      $("#clearConfirm").addEventListener("click", () => {
        try { localStorage.removeItem(STORAGE_KEY); localStorage.removeItem(VERSION_CACHE_KEY); } catch (e) { /* ignore */ }
        closeTopOverlay();
        setTimeout(() => location.reload(), 180);
      });
    });
    $("#meWebsite").addEventListener("click", () => openExternal("https://cn0323.github.io/Cube-launcher/"));
    $("#meGithub").addEventListener("click", () => openExternal("https://github.com/cn0323/Cube-launcher"));
    $("#meReleases").addEventListener("click", () => openExternal("https://github.com/cn0323/Cube-launcher/releases"));
    $("#meShare").addEventListener("click", () => {
      const text = "Cube APP 1.0.0 — Cube Launcher 的安卓端应用，管理账户、版本、资源、联机与 Cubi。官网：https://cn0323.github.io/Cube-launcher/";
      if (Bridge && Bridge.shareText) Bridge.shareText(text);
      else if (navigator.share) navigator.share({ text: text }).catch(() => {});
      else copyText(text);
    });
  }

  /* ================= 启动 ================= */
  function init() {
    applyTheme();
    applyAccent();
    bindEvents();
    renderHome();
    renderMe();
    initChat();
    renderServerSuggestions();
    updateClock();
    setInterval(updateClock, 250);
    switchTab("home");
    try { history.replaceState({ tab: "home" }, ""); } catch (e) { /* ignore */ }
  }

  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init);
  else init();
})();
