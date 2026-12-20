(function () {
  "use strict";

  /* ============================================================
   * 基础工具
   * ============================================================ */
  const $ = (sel, root) => (root || document).querySelector(sel);
  const $$ = (sel, root) => Array.prototype.slice.call((root || document).querySelectorAll(sel));
  const Bridge = window.CubeBridge || null;
  const escapeHtml = (value) => String(value == null ? "" : value)
    .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;").replace(/'/g, "&#39;");
  const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

  const APP_VERSION = "1.1.3";
  const HOME_URL = "https://cn0323.github.io/Cube-launcher/";
  const GITHUB_URL = "https://github.com/cn0323/Cube-launcher";
  const RELEASES_URL = "https://github.com/cn0323/Cube-launcher/releases";
  const POJAV_URL = "https://github.com/PojavLauncherTeam/PojavLauncher/releases";
  const FCL_URL = "https://github.com/FCL-Team/FoldCraftLauncher/releases";
  const TERRA_URL = "https://modrinth.com/mod/terracotta";
  const VERSION_MANIFEST = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json";

  const STORAGE_KEY = "cubeapp_state_v2";
  const LEGACY_KEY = "cubeapp_state_v1";
  const VERSION_CACHE_KEY = "cubeapp_versions_cache_v2";
  const YGG_CLIENT_TOKEN_KEY = "cubeapp_ygg_client_token";

  const ACCENTS = ["#2196F3", "#00BCD4", "#22C55E", "#10B981", "#8B5CF6", "#EC4899", "#F97316", "#F59E0B"];
  const LOADERS = [
    { id: "vanilla", name: "原版" },
    { id: "fabric", name: "Fabric" },
    { id: "forge", name: "Forge" },
    { id: "neoforge", name: "NeoForge" },
    { id: "quilt", name: "Quilt" }
  ];

  /* ---------- MD5（用于生成与官方一致的离线 UUID） ---------- */
  function md5(string) {
    function safeAdd(x, y) { const lsw = (x & 0xffff) + (y & 0xffff); const msw = (x >> 16) + (y >> 16) + (lsw >> 16); return (msw << 16) | (lsw & 0xffff); }
    function bitRotateLeft(num, cnt) { return (num << cnt) | (num >>> (32 - cnt)); }
    function md5cmn(q, a, b, x, s, t) { return safeAdd(bitRotateLeft(safeAdd(safeAdd(a, q), safeAdd(x, t)), s), b); }
    function md5ff(a, b, c, d, x, s, t) { return md5cmn((b & c) | (~b & d), a, b, x, s, t); }
    function md5gg(a, b, c, d, x, s, t) { return md5cmn((b & d) | (c & ~d), a, b, x, s, t); }
    function md5hh(a, b, c, d, x, s, t) { return md5cmn(b ^ c ^ d, a, b, x, s, t); }
    function md5ii(a, b, c, d, x, s, t) { return md5cmn(c ^ (b | ~d), a, b, x, s, t); }
    function binlMD5(x, len) {
      x[len >> 5] |= 0x80 << (len % 32);
      x[(((len + 64) >>> 9) << 4) + 14] = len;
      let a = 1732584193, b = -271733879, c = -1732584194, d = 271733878;
      for (let i = 0; i < x.length; i += 16) {
        const olda = a, oldb = b, oldc = c, oldd = d;
        a = md5ff(a, b, c, d, x[i], 7, -680876936); d = md5ff(d, a, b, c, x[i + 1], 12, -389564586); c = md5ff(c, d, a, b, x[i + 2], 17, 606105819); b = md5ff(b, c, d, a, x[i + 3], 22, -1044525330);
        a = md5ff(a, b, c, d, x[i + 4], 7, -176418897); d = md5ff(d, a, b, c, x[i + 5], 12, 1200080426); c = md5ff(c, d, a, b, x[i + 6], 17, -1473231341); b = md5ff(b, c, d, a, x[i + 7], 22, -45705983);
        a = md5ff(a, b, c, d, x[i + 8], 7, 1770035416); d = md5ff(d, a, b, c, x[i + 9], 12, -1958414417); c = md5ff(c, d, a, b, x[i + 10], 17, -42063); b = md5ff(b, c, d, a, x[i + 11], 22, -1990404162);
        a = md5ff(a, b, c, d, x[i + 12], 7, 1804603682); d = md5ff(d, a, b, c, x[i + 13], 12, -40341101); c = md5ff(c, d, a, b, x[i + 14], 17, -1502002290); b = md5ff(b, c, d, a, x[i + 15], 22, 1236535329);
        a = md5gg(a, b, c, d, x[i + 1], 5, -165796510); d = md5gg(d, a, b, c, x[i + 6], 9, -1069501632); c = md5gg(c, d, a, b, x[i + 11], 14, 643717713); b = md5gg(b, c, d, a, x[i], 20, -373897302);
        a = md5gg(a, b, c, d, x[i + 5], 5, -701558691); d = md5gg(d, a, b, c, x[i + 10], 9, 38016083); c = md5gg(c, d, a, b, x[i + 15], 14, -660478335); b = md5gg(b, c, d, a, x[i + 4], 20, -405537848);
        a = md5gg(a, b, c, d, x[i + 9], 5, 568446438); d = md5gg(d, a, b, c, x[i + 14], 9, -1019803690); c = md5gg(c, d, a, b, x[i + 3], 14, -187363961); b = md5gg(b, c, d, a, x[i + 8], 20, 1163531501);
        a = md5gg(a, b, c, d, x[i + 13], 5, -1444681467); d = md5gg(d, a, b, c, x[i + 2], 9, -51403784); c = md5gg(c, d, a, b, x[i + 7], 14, 1735328473); b = md5gg(b, c, d, a, x[i + 12], 20, -1926607734);
        a = md5hh(a, b, c, d, x[i + 5], 4, -378558); d = md5hh(d, a, b, c, x[i + 8], 11, -2022574463); c = md5hh(c, d, a, b, x[i + 11], 16, 1839030562); b = md5hh(b, c, d, a, x[i + 14], 23, -35309556);
        a = md5hh(a, b, c, d, x[i + 1], 4, -1530992060); d = md5hh(d, a, b, c, x[i + 4], 11, 1272893353); c = md5hh(c, d, a, b, x[i + 7], 16, -155497632); b = md5hh(b, c, d, a, x[i + 10], 23, -1094730640);
        a = md5hh(a, b, c, d, x[i + 13], 4, 681279174); d = md5hh(d, a, b, c, x[i], 11, -358537222); c = md5hh(c, d, a, b, x[i + 3], 16, -722521979); b = md5hh(b, c, d, a, x[i + 6], 23, 76029189);
        a = md5hh(a, b, c, d, x[i + 9], 4, -640364487); d = md5hh(d, a, b, c, x[i + 12], 11, -421815835); c = md5hh(c, d, a, b, x[i + 15], 16, 530742520); b = md5hh(b, c, d, a, x[i + 2], 23, -995338651);
        a = md5ii(a, b, c, d, x[i], 6, -198630844); d = md5ii(d, a, b, c, x[i + 7], 10, 1126891415); c = md5ii(c, d, a, b, x[i + 14], 15, -1416354905); b = md5ii(b, c, d, a, x[i + 5], 21, -57434055);
        a = md5ii(a, b, c, d, x[i + 12], 6, 1700485571); d = md5ii(d, a, b, c, x[i + 3], 10, -1894986606); c = md5ii(c, d, a, b, x[i + 10], 15, -1051523); b = md5ii(b, c, d, a, x[i + 1], 21, -2054922799);
        a = md5ii(a, b, c, d, x[i + 8], 6, 1873313359); d = md5ii(d, a, b, c, x[i + 15], 10, -30611744); c = md5ii(c, d, a, b, x[i + 6], 15, -1560198380); b = md5ii(b, c, d, a, x[i + 13], 21, 1309151649);
        a = md5ii(a, b, c, d, x[i + 4], 6, -145523070); d = md5ii(d, a, b, c, x[i + 11], 10, -1120210379); c = md5ii(c, d, a, b, x[i + 2], 15, 718787259); b = md5ii(b, c, d, a, x[i + 9], 21, -343485551);
        a = safeAdd(a, olda); b = safeAdd(b, oldb); c = safeAdd(c, oldc); d = safeAdd(d, oldd);
      }
      return [a, b, c, d];
    }
    function binl2rstr(input) { let output = ""; for (let i = 0; i < input.length * 32; i += 8) output += String.fromCharCode((input[i >> 5] >>> (i % 32)) & 255); return output; }
    function rstr2binl(input) { const output = []; output[(input.length >> 2) - 1] = undefined; for (let i = 0; i < output.length; i += 1) output[i] = 0; for (let i = 0; i < input.length * 8; i += 8) output[i >> 5] |= (input.charCodeAt(i / 8) & 255) << (i % 32); return output; }
    function rstrMD5(s) { return binl2rstr(binlMD5(rstr2binl(s), s.length * 8)); }
    function rstr2hex(input) { const hexTab = "0123456789abcdef"; let output = ""; for (let i = 0; i < input.length; i += 1) { const x = input.charCodeAt(i); output += hexTab.charAt((x >>> 4) & 0x0f) + hexTab.charAt(x & 0x0f); } return output; }
    function str2rstrUTF8(input) { return unescape(encodeURIComponent(input)); }
    return rstr2hex(rstrMD5(str2rstrUTF8(string)));
  }

  function offlineUuid(name) {
    const h = md5("OfflinePlayer:" + name).split("");
    h[12] = "3";
    h[16] = ((parseInt(h[16], 16) & 0x3) | 0x8).toString(16);
    const s = h.join("");
    return s.slice(0, 8) + "-" + s.slice(8, 12) + "-" + s.slice(12, 16) + "-" + s.slice(16, 20) + "-" + s.slice(20, 32);
  }
  function shortUuid(uuid) {
    const s = String(uuid || "");
    return s.length > 13 ? s.slice(0, 8) + "…" + s.slice(-4) : s;
  }
  function colorForName(name) {
    const palette = ["#2b7de0", "#7c5cff", "#10b981", "#f97316", "#ec4899", "#06b6d4", "#eab308", "#ef4444"];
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
  function hexToRgb(hex) {
    const m = /^#?([a-f\d]{2})([a-f\d]{2})([a-f\d]{2})$/i.exec(String(hex || ""));
    if (!m) return { r: 43, g: 125, b: 224 };
    return { r: parseInt(m[1], 16), g: parseInt(m[2], 16), b: parseInt(m[3], 16) };
  }
  function hexToRgba(hex, alpha) {
    const c = hexToRgb(hex);
    return "rgba(" + c.r + "," + c.g + "," + c.b + "," + alpha + ")";
  }
  function mixColor(a, b, weightB) {
    const ca = hexToRgb(a), cb = hexToRgb(b);
    const w = Math.max(0, Math.min(1, weightB));
    const mix = (x, y) => Math.round(x * (1 - w) + y * w);
    return { r: mix(ca.r, cb.r), g: mix(ca.g, cb.g), b: mix(ca.b, cb.b) };
  }
  function rgbToHex(c) {
    const h = (n) => Math.max(0, Math.min(255, Math.round(n))).toString(16).padStart(2, "0");
    return "#" + h(c.r) + h(c.g) + h(c.b);
  }
  function hostOf(url) {
    try { return new URL(url).host; } catch (e) { return String(url || "").replace(/^https?:\/\//, "").split("/")[0]; }
  }
  function jsonHeaders(extra) {
    return Object.assign({ "Content-Type": "application/json", "Accept": "application/json" }, extra || {});
  }

  let toastTimer = null;
  function toast(message) {
    const el = $("#toast");
    if (!el) return;
    el.textContent = message;
    el.classList.add("show");
    if (toastTimer) clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove("show"), 2300);
  }

  /* ============================================================
   * 状态与迁移
   * ============================================================ */
  function faceForOffline(name) {
    const s = String(name || "Player");
    let h = 2166136261;
    for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619); }
    h = h >>> 0;
    const skins = ["#f4cfa8", "#e8b78c", "#d79c6c", "#c28557", "#a56a41", "#8a5636", "#f6dcc0", "#eec39d"];
    const hairs = ["#2a2c34", "#4a3426", "#6b4a2e", "#1f2937", "#7c3aed", "#0ea5e9", "#e11d48", "#d97706", "#b45309", "#3b2f2f"];
    const eyes = ["#2f6fed", "#1f2937", "#0f766e", "#7c3aed", "#b91c1c", "#0e7490"];
    const skin = skins[h % skins.length];
    const hair = hairs[(h >>> 4) % hairs.length];
    const eye = eyes[(h >>> 9) % eyes.length];
    const style = (h >>> 13) % 4;
    const mouth = (h >>> 17) % 3;
    const canvas = document.createElement("canvas");
    canvas.width = 128; canvas.height = 128;
    const ctx = canvas.getContext("2d");
    const px = 16;
    const rect = (x, y, w, h2, color) => { ctx.fillStyle = color; ctx.fillRect(x * px, y * px, (w || 1) * px, (h2 || 1) * px); };
    rect(0, 0, 8, 8, skin);
    rect(0, 0, 8, 2, hair);
    if (style === 0) { rect(0, 2, 8, 1, hair); rect(0, 3, 1, 3, hair); rect(7, 3, 1, 3, hair); }
    else if (style === 1) { rect(0, 2, 2, 1, hair); rect(6, 2, 2, 1, hair); rect(0, 3, 1, 4, hair); rect(7, 3, 1, 4, hair); }
    else if (style === 2) { rect(0, 2, 3, 1, hair); rect(5, 2, 3, 1, hair); rect(0, 3, 1, 3, hair); rect(7, 3, 1, 3, hair); }
    else { rect(0, 2, 8, 1, hair); rect(0, 3, 1, 4, hair); rect(7, 3, 1, 4, hair); }
    rect(1, 4, 2, 1, "#ffffff"); rect(5, 4, 2, 1, "#ffffff");
    rect(1, 4, 1, 1, eye); rect(6, 4, 1, 1, eye);
    if (mouth === 0) { rect(3, 6, 2, 1, "rgba(122,62,52,.78)"); }
    else if (mouth === 1) { rect(3, 6, 2, 1, "rgba(122,62,52,.78)"); rect(2, 5, 1, 1, "rgba(122,62,52,.45)"); rect(5, 5, 1, 1, "rgba(122,62,52,.45)"); }
    else { rect(3, 6, 2, 1, "rgba(122,62,52,.6)"); }
    ctx.fillStyle = "rgba(0,0,0,.06)";
    ctx.fillRect(0, 7 * px, 8 * px, px);
    return canvas.toDataURL("image/png");
  }

  function makeOfflineAccount(name) {
    return {
      id: "off_" + Date.now() + "_" + Math.floor(Math.random() * 1000),
      type: "offline", name: name, uuid: offlineUuid(name),
      face: faceForOffline(name), color: colorForName(name), createdAt: Date.now()
    };
  }

  function defaultState() {
    const acc = makeOfflineAccount("Steve");
    return {
      themeMode: "auto",
      accent: ACCENTS[0],
      accounts: [acc],
      selectedAccountId: acc.id,
      servers: [],
      selectedVersion: null,
      mercyCount: 0,
      tasks: [],
      gameMeta: {},
      settings: {
        defaultLoader: "vanilla", memory: 4096, precheck: true, fullscreen: false,
        autoRepair: false, minimize: false, autoJoin: false, memoryMode: "auto",
        downloadSource: "official", maxThreads: 16, speedLimit: 0, language: "zh-CN",
        autoGameLanguage: false, followSystem: true, updateChannel: "release",
        bgEffect: "none", bgOpacity: 100, bgVolume: 0, liquidGlass: false,
        diagnosticLog: false, javaSelect: "auto", autoGameLang: false,
        ai: { preset: "DeepSeek", endpoint: "", apiKey: "", model: "" }
      }
    };
  }

  function loadState() {
    let parsed = null;
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (raw) parsed = JSON.parse(raw);
    } catch (e) { /* ignore */ }
    if (!parsed) {
      try {
        const legacy = JSON.parse(localStorage.getItem(LEGACY_KEY) || "null");
        if (legacy && Array.isArray(legacy.accounts) && legacy.accounts.length) {
          const accounts = legacy.accounts.map((a) => {
            const name = String(a.name || "Player").slice(0, 16);
            return makeOfflineAccount(name);
          });
          const idx = Math.max(0, legacy.accounts.findIndex((a) => a.name === legacy.selectedAccount));
          parsed = {
            themeMode: legacy.themeMode || "auto",
            accent: legacy.accent || ACCENTS[0],
            accounts: accounts,
            selectedAccountId: accounts[idx] ? accounts[idx].id : accounts[0].id,
            servers: Array.isArray(legacy.servers) ? legacy.servers : [],
            selectedVersion: legacy.selectedVersion ? Object.assign({ loader: "vanilla", loaderVersion: "" }, legacy.selectedVersion) : null,
            mercyCount: 0,
            settings: { defaultLoader: "vanilla", memory: 4096, precheck: true }
          };
        }
      } catch (e) { /* ignore */ }
    }
    if (!parsed) return defaultState();
    const base = defaultState();
    const state = Object.assign({}, base, parsed, {
      accounts: Array.isArray(parsed.accounts) ? parsed.accounts : base.accounts,
      servers: Array.isArray(parsed.servers) ? parsed.servers : [],
      settings: Object.assign({}, base.settings, parsed.settings || {}),
      tasks: Array.isArray(parsed.tasks) ? parsed.tasks.slice(0, 60) : [],
      gameMeta: parsed.gameMeta && typeof parsed.gameMeta === "object" ? parsed.gameMeta : {}
    });
    state.accounts = state.accounts.filter((a) => a && a.id && a.name).map((a) => {
      const copy = Object.assign({ type: "offline" }, a);
      if (!copy.uuid) copy.uuid = copy.type === "offline" ? offlineUuid(copy.name) : copy.id;
      return copy;
    });
    if (!state.accounts.length) { const acc = makeOfflineAccount("Steve"); state.accounts.push(acc); state.selectedAccountId = acc.id; }
    if (!state.accounts.some((a) => a.id === state.selectedAccountId)) state.selectedAccountId = state.accounts[0].id;
    if (!state.accent) state.accent = ACCENTS[0];
    if (!state.selectedVersion && base.selectedVersion) state.selectedVersion = null;
    if (typeof state.mercyCount !== "number" || !isFinite(state.mercyCount) || state.mercyCount < 0) state.mercyCount = 0;
    state.mercyCount = Math.floor(state.mercyCount);
    return state;
  }

  let state = loadState();
  function saveState() {
    try { localStorage.setItem(STORAGE_KEY, JSON.stringify(state)); } catch (e) { /* ignore */ }
  }
  function selectedAccount() {
    return state.accounts.find((a) => a.id === state.selectedAccountId) || state.accounts[0] || null;
  }
  function accountTypeLabel(account) {
    if (!account) return "未登录";
    if (account.type === "microsoft") return "微软正版";
    if (account.type === "yggdrasil") return "外置登录";
    return "离线账户";
  }
  function accountTypeShort(account) {
    if (!account) return "";
    if (account.type === "microsoft") return "正版";
    if (account.type === "yggdrasil") return "外置";
    return "离线";
  }

  /* ============================================================
   * 设备、原生桥与网络
   * ============================================================ */
  let deviceInfo = { bridge: false, model: "浏览器预览", android: "-", version: APP_VERSION, javaLauncher: "" };
  function refreshDeviceInfo() {
    if (Bridge && Bridge.getDeviceInfo) {
      try { deviceInfo = Object.assign({}, deviceInfo, JSON.parse(Bridge.getDeviceInfo())); } catch (e) { /* ignore */ }
    }
    return deviceInfo;
  }
  refreshDeviceInfo();

  function normalizeHttp(res) {
    const text = res && res.body != null ? String(res.body) : "";
    let data = null;
    if (text) { try { data = JSON.parse(text); } catch (e) { data = null; } }
    return { ok: !!(res && res.ok), status: Number(res && res.status) || 0, data: data, text: text, error: (res && res.error) ? String(res.error) : "" };
  }

  /** 统一 HTTP：安卓内走原生桥（绕过 CORS，支持任意第三方认证服务器），浏览器预览走 fetch。 */
  async function httpJson(method, url, body, headers, timeoutMs) {
    method = String(method || "GET").toUpperCase();
    const hdrs = Object.assign({ "Accept": "application/json, text/plain, */*" }, headers || {});
    if (Bridge && Bridge.httpRequest) {
      try {
        const raw = Bridge.httpRequest(method, url, JSON.stringify(hdrs), body == null ? "" : String(body));
        return normalizeHttp(JSON.parse(raw));
      } catch (e) {
        return { ok: false, status: 0, data: null, text: "", error: (e && e.message) || "bridge error" };
      }
    }
    let timer = null;
    try {
      let controller = null;
      if (typeof AbortController !== "undefined") {
        controller = new AbortController();
        timer = setTimeout(() => { try { controller.abort(); } catch (e) { /* ignore */ } }, timeoutMs || 15000);
      }
      const init = { method: method, headers: hdrs, cache: "no-store" };
      if (controller) init.signal = controller.signal;
      if (body != null && method !== "GET" && method !== "HEAD") init.body = String(body);
      const res = await fetch(url, init);
      const text = await res.text();
      if (timer) clearTimeout(timer);
      return normalizeHttp({ ok: res.ok, status: res.status, body: text });
    } catch (e) {
      if (timer) clearTimeout(timer);
      return { ok: false, status: 0, data: null, text: "", error: (e && e.message) || "network error" };
    }
  }
  function postJson(url, obj, headers) {
    return httpJson("POST", url, JSON.stringify(obj), jsonHeaders(headers));
  }
  async function httpGetImage(url) {
    if (!url) return "";
    if (Bridge && Bridge.httpGetBase64) {
      try {
        const r = String(Bridge.httpGetBase64(url) || "");
        if (r.indexOf("data:") === 0) return r;
      } catch (e) { /* ignore */ }
    }
    try {
      const res = await fetch(url, { cache: "force-cache" });
      if (!res.ok) return "";
      const blob = await res.blob();
      return await new Promise((resolve) => {
        const fr = new FileReader();
        fr.onload = () => resolve(String(fr.result || ""));
        fr.onerror = () => resolve("");
        fr.readAsDataURL(blob);
      });
    } catch (e) { return ""; }
  }

  function openExternal(url) {
    if (!url) return;
    if (Bridge && Bridge.openUrl) Bridge.openUrl(url);
    else window.open(url, "_blank");
  }
  function recordTask(url, filename, title, stateText) {
    const task = {
      id: "task_" + Date.now() + "_" + Math.floor(Math.random() * 1000),
      url: url, filename: filename || "", title: title || filename || "下载",
      time: Date.now(), state: stateText || "已交给系统下载"
    };
    state.tasks = Array.isArray(state.tasks) ? state.tasks : [];
    state.tasks.unshift(task);
    state.tasks = state.tasks.slice(0, 40);
    saveState();
    renderTasks();
  }
  function renderTasks() {
    const list = $("#taskList");
    if (!list) return;
    const tasks = Array.isArray(state.tasks) ? state.tasks : [];
    if (!tasks.length) {
      list.innerHTML = '<div class="empty-state"><b>当前没有下载内容</b></div>';
      return;
    }
    list.innerHTML = tasks.map((t) => {
      const d = new Date(Number(t.time) || Date.now());
      const pad = (n) => String(n).padStart(2, "0");
      const when = (d.getMonth() + 1) + "-" + pad(d.getDate()) + " " + pad(d.getHours()) + ":" + pad(d.getMinutes());
      return '<div class="task-item">' +
        '<div class="task-ico"><svg viewBox="0 0 24 24" width="17" height="17"><path d="M12 4v10.2M8.2 10.6 12 14.4l3.8-3.8" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"/><path d="M5 16.6v1.6a1.8 1.8 0 0 0 1.8 1.8h10.4a1.8 1.8 0 0 0 1.8-1.8v-1.6" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round"/></svg></div>' +
        '<div class="task-main"><b data-task-url="' + escapeHtml(t.url || "") + '">' + escapeHtml(t.title || "下载") + '</b>' +
        '<small>' + escapeHtml((t.filename || "") + " · " + when) + '</small>' +
        '<div class="task-progress"><i style="width:100%"></i></div>' +
        '<div class="task-meta"><span>' + escapeHtml(t.state || "已完成") + '</span><span>100%</span></div></div>' +
        '<button class="mini-btn pressable" data-task-remove="' + escapeHtml(t.id || "") + '" aria-label="移除记录">' +
        '<svg viewBox="0 0 24 24" width="14" height="14"><path d="m6 6 12 12M18 6 6 18" stroke="currentColor" stroke-width="1.9" stroke-linecap="round"/></svg></button></div>';
    }).join("");
  }
  function downloadFile(url, filename, title) {
    if (!url) { toast("没有可下载的地址"); return; }
    recordTask(url, filename, title, (Bridge && Bridge.downloadUrl) ? "已交给系统下载" : "已打开下载链接");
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
  function copyText(text, tip) {
    if (Bridge && Bridge.copyText) { Bridge.copyText(text); return; }
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).then(() => toast(tip || "已复制"), () => toast("复制失败"));
    } else toast("复制失败");
  }

  /* ============================================================
   * 头像 / 皮肤处理
   * ============================================================ */
  function loadImage(src) {
    return new Promise((resolve, reject) => {
      const img = new Image();
      img.onload = () => resolve(img);
      img.onerror = () => reject(new Error("图片加载失败"));
      img.src = src;
    });
  }
  async function faceFromSkin(dataUrl) {
    const img = await loadImage(dataUrl);
    const out = document.createElement("canvas");
    out.width = 128; out.height = 128;
    const ctx = out.getContext("2d");
    ctx.imageSmoothingEnabled = false;
    const unit = img.width >= 64 ? img.width / 64 : 1;
    ctx.drawImage(img, 8 * unit, 8 * unit, 8 * unit, 8 * unit, 0, 0, 128, 128);
    if (img.width >= 64) ctx.drawImage(img, 40 * unit, 8 * unit, 8 * unit, 8 * unit, 0, 0, 128, 128);
    return out.toDataURL("image/png");
  }
  async function colorFromSkin(dataUrl) {
    const img = await loadImage(dataUrl);
    const out = document.createElement("canvas");
    out.width = 64; out.height = 64;
    const ctx = out.getContext("2d");
    ctx.drawImage(img, 0, 0, 64, 64);
    const data = ctx.getImageData(8, 8, 8, 8).data;
    let r = 0, g = 0, b = 0, n = 0;
    for (let i = 0; i < data.length; i += 4) {
      if (data[i + 3] < 128) continue;
      r += data[i]; g += data[i + 1]; b += data[i + 2]; n += 1;
    }
    if (!n) return colorForName(String(dataUrl).slice(0, 12));
    const c = { r: Math.round(r / n), g: Math.round(g / n), b: Math.round(b / n) };
    const luminance = (c.r * 0.299 + c.g * 0.587 + c.b * 0.114) / 255;
    if (luminance < 0.28) return rgbToHex(mixColor(rgbToHex(c), "#f0c9a8", 0.35));
    return rgbToHex(c);
  }
  async function ensureAccountVisual(account) {
    if (!account) return;
    if (account.type === "offline" || !account.skin) {
      if (!account.face) account.face = faceForOffline(account.name);
      if (!account.color) account.color = colorForName(account.name);
      return;
    }
    if (!account.face) {
      try { account.face = await faceFromSkin(account.skin); } catch (e) { account.face = faceForOffline(account.name); }
    }
    if (!account.color) {
      try { account.color = await colorFromSkin(account.skin); } catch (e) { account.color = colorForName(account.name); }
    }
  }

  /* ============================================================
   * 主题 / 强调色 / 背景
   * ============================================================ */
  const themeMedia = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;
  function resolvedTheme() {
    if (state.themeMode === "light" || state.themeMode === "dark") return state.themeMode;
    return themeMedia && themeMedia.matches ? "dark" : "light";
  }
  function applyTheme() {
    const theme = resolvedTheme();
    document.documentElement.setAttribute("data-theme", theme);
    let meta = $("#themeMeta");
    if (meta) meta.setAttribute("content", theme === "dark" ? "#181818" : "#EEEEF0");
    if (Bridge && Bridge.setStatusBar) {
      try { Bridge.setStatusBar(theme === "dark" ? "#181818" : "#EEEEF0", theme === "dark"); } catch (e) { /* ignore */ }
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
    const mode = state.themeMode || "auto";
    const shown = mode === "auto" ? resolvedTheme() : mode;
    $$("#themeSeg .seg").forEach((btn) => btn.classList.toggle("active", btn.getAttribute("data-theme-mode") === shown));
    const fs = $("#followSystemSwitch");
    if (fs) fs.setAttribute("aria-checked", mode === "auto" ? "true" : "false");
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
  function applyBackdropFor(account) {
    const base = (account && account.color) || "#7d8798";
    const root = document.documentElement.style;
    const g1 = mixColor(base, "#9aa3b5", 0.45);
    const g2 = mixColor(base, "#d7b39b", 0.55);
    const g3 = mixColor(base, "#9db3d6", 0.55);
    root.setProperty("--glow1", "rgba(" + g1.r + "," + g1.g + "," + g1.b + ",0.72)");
    root.setProperty("--glow2", "rgba(" + g2.r + "," + g2.g + "," + g2.b + ",0.55)");
    root.setProperty("--glow3", "rgba(" + g3.r + "," + g3.g + "," + g3.b + ",0.5)");
    root.setProperty("--face-a", hexToRgba(base, 0.78));
    const fb = mixColor(base, "#e7c4aa", 0.6);
    root.setProperty("--face-b", "rgba(" + fb.r + "," + fb.g + "," + fb.b + ",0.45)");
  }

  /* ============================================================
   * 导航 / 弹层 / 水波纹
   * ============================================================ */
  const TABS = ["home", "versions", "resources", "servers", "accounts", "cubi", "settings", "gamesettings", "tasks"];
  let activeTab = "home";
  const loadedTabs = {};

  function switchTab(tab) {
    if (TABS.indexOf(tab) === -1) return;
    activeTab = tab;
    const app = $("#app");
    if (app) app.setAttribute("data-tab", tab);
    $$(".view").forEach((view) => view.classList.toggle("active", view.id === "view-" + tab));
    $$(".nav-btn").forEach((btn) => btn.classList.toggle("active", btn.getAttribute("data-tab") === tab));
    if (tab === "home") renderHome();
    if (tab === "versions") { renderVersions(); if (!versionsAll.length) loadVersions(false); }
    if (tab === "resources") { if (!loadedTabs.resources) { loadedTabs.resources = true; loadResources(); } else renderResources(); }
    if (tab === "servers") { setMpTab(currentMpTab); }
    if (tab === "accounts") renderAccounts();
    if (tab === "cubi") scrollChatToEnd();
    if (tab === "settings") { renderSettings(); activateSubTab("settings"); }
    if (tab === "gamesettings") { renderGameSettings(); activateSubTab("gs"); }
    if (tab === "tasks") renderTasks();
  }

  const overlayStack = [];
  function pushOverlay(closeFn) {
    overlayStack.push(closeFn);
    try { history.pushState({ ov: 1 }, ""); } catch (e) { /* ignore */ }
  }
  function closeTopOverlay() {
    if (!overlayStack.length) return;
    try { history.back(); } catch (e) {
      const fn = overlayStack.pop();
      if (fn) { try { fn(); } catch (err) { /* ignore */ } }
    }
  }
  window.addEventListener("popstate", () => {
    if (!overlayStack.length) return;
    const fn = overlayStack.pop();
    if (fn) { try { fn(); } catch (e) { /* ignore */ } }
  });

  function openModal(title, html, onClose) {
    const backdrop = $("#modalBackdrop");
    $("#modalTitle").textContent = title;
    $("#modalBody").innerHTML = html;
    $("#modalBody").scrollTop = 0;
    backdrop.classList.add("open");
    pushOverlay(() => {
      backdrop.classList.remove("open");
      if (typeof onClose === "function") { try { onClose(); } catch (e) { /* ignore */ } }
    });
    return $("#modalBody");
  }
  function closeModalDirect() {
    const backdrop = $("#modalBackdrop");
    if (backdrop) backdrop.classList.remove("open");
    overlayStack.length = 0;
  }
  $("#modalBackdrop").addEventListener("click", (e) => { if (e.target === $("#modalBackdrop")) closeTopOverlay(); });
  $("#modalClose").addEventListener("click", () => closeTopOverlay());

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
    setTimeout(() => { try { ripple.remove(); } catch (err) { /* ignore */ } }, 580);
  }, { passive: true });

  /* ============================================================
   * 首页
   * ============================================================ */
  function loaderName(id) {
    const item = LOADERS.find((l) => l.id === id);
    return item ? item.name : "原版";
  }
  function versionDisplay(v) {
    if (!v) return "未选择游戏版本";
    if (v.loader && v.loader !== "vanilla") return v.id + "-" + v.loader + (v.loaderVersion ? "-" + v.loaderVersion : "");
    return v.id;
  }
  function renderHome() {
    const acc = selectedAccount();
    const name = acc ? acc.name : "Steve";
    const face = (acc && acc.face) || faceForOffline(name);
    const faceImg = $("#homeFace");
    if (faceImg && faceImg.getAttribute("src") !== face) faceImg.src = face;
    const nameEl = $("#homeName"); if (nameEl) nameEl.textContent = name;
    const typeEl = $("#homeType"); if (typeEl) typeEl.textContent = acc ? accountTypeLabel(acc) : "未登录";
    const v = state.selectedVersion;
    const verEl = $("#verText"); if (verEl) verEl.textContent = versionDisplay(v);
    // 桌面端左下角的本地游戏卡片
    const localEl = $("#homeLocalText");
    if (localEl) {
      localEl.textContent = v
        ? versionDisplay(v) + " · 内存 " + ((state.settings && state.settings.memory) || 4096) + " MB"
        : "还没有本地游戏。";
    }
    const loaderLabel = $("#homeLoaderLabel");
    if (loaderLabel) loaderLabel.textContent = v ? (loaderName(v.loader || "vanilla") + (v.loaderVersion ? " " + v.loaderVersion : "")) : "原版";
    ["#topFace", "#fabFace"].forEach((sel) => {
      const el = $(sel);
      if (el) el.style.backgroundImage = "url(" + face + ")";
    });
    applyBackdropFor(acc);
    renderHomeClock();
    renderMercy();
  }

  /* 首页右上角问候 + 秒级时钟（桌面端主页同款） */
  const WEEKDAYS = ["周日", "周一", "周二", "周三", "周四", "周五", "周六"];
  let homeClockTimer = null;
  function renderHomeClock() {
    const now = new Date();
    const t = $("#clockTime");
    if (t) t.textContent = [now.getHours(), now.getMinutes(), now.getSeconds()].map((n) => String(n).padStart(2, "0")).join(":");
    const d = $("#clockDate");
    if (d) d.textContent = (now.getMonth() + 1) + "月" + now.getDate() + "日 " + WEEKDAYS[now.getDay()];
    const g = $("#greetingText");
    if (g) {
      const h = now.getHours();
      const greet = h < 5 ? "夜深了" : h < 9 ? "早上好" : h < 12 ? "上午好" : h < 14 ? "中午好" : h < 18 ? "下午好" : "晚上好";
      const acc = selectedAccount();
      g.textContent = acc ? greet + "，" + acc.name : greet;
    }
  }
  function startHomeClock() {
    if (homeClockTimer) clearInterval(homeClockTimer);
    renderHomeClock();
    homeClockTimer = setInterval(renderHomeClock, 1000);
  }

  /* 右下角小木鱼彩蛋（桌面端同款：计数、进度条、敲击动画、合成音效） */
  const MERCY_TARGETS = [10, 30, 50, 100, 200, 500, 1000, 2000, 5000, 10000];
  let mercyAudio = null;
  function mercyCount() { return Math.max(0, Math.floor(Number(state.mercyCount) || 0)); }
  function mercyTargetFor(count) {
    for (let i = 0; i < MERCY_TARGETS.length; i++) if (count < MERCY_TARGETS[i]) return MERCY_TARGETS[i];
    return Math.ceil((count + 1) / 10000) * 10000;
  }
  function renderMercy() {
    const count = mercyCount();
    const numEl = $("#mercyCount");
    if (numEl) numEl.textContent = count.toLocaleString("en-US");
    const next = mercyTargetFor(count);
    const nextEl = $("#mercyNext");
    if (nextEl) nextEl.textContent = next.toLocaleString("en-US");
    const bar = $("#mercyBar");
    if (bar) bar.style.width = Math.max(0, Math.min(100, count / next * 100)).toFixed(1) + "%";
  }
  function playMercySound() {
    try {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (!AC) return;
      if (!mercyAudio) mercyAudio = new AC();
      if (mercyAudio.state === "suspended") mercyAudio.resume();
      const t = mercyAudio.currentTime;
      const osc = mercyAudio.createOscillator();
      const gain = mercyAudio.createGain();
      osc.type = "triangle";
      const base = 165 + Math.random() * 34;
      osc.frequency.setValueAtTime(base, t);
      osc.frequency.exponentialRampToValueAtTime(base * 0.55, t + 0.09);
      gain.gain.setValueAtTime(0.0001, t);
      gain.gain.exponentialRampToValueAtTime(0.16, t + 0.008);
      gain.gain.exponentialRampToValueAtTime(0.0001, t + 0.16);
      osc.connect(gain); gain.connect(mercyAudio.destination);
      osc.start(t); osc.stop(t + 0.18);
    } catch (e) { /* 静音环境忽略 */ }
  }
  function tapMercy() {
    if (tapMercy.lock) return;
    tapMercy.lock = true;
    setTimeout(() => { tapMercy.lock = false; }, 70);
    state.mercyCount = mercyCount() + 1;
    saveState();
    renderMercy();
    const el = $("#mercyBell");
    if (el) {
      el.classList.remove("hit", "milestone");
      void el.offsetWidth;
      el.classList.add("hit");
      if (MERCY_TARGETS.indexOf(state.mercyCount) !== -1) {
        el.classList.add("milestone");
        toast("木鱼目标达成：" + state.mercyCount.toLocaleString("en-US") + " 次");
        setTimeout(() => el.classList.remove("milestone"), 1200);
      }
      setTimeout(() => el.classList.remove("hit"), 640);
    }
    playMercySound();
  }

  /* ============================================================
   * 微软正版登录（OAuth 2.0 授权码 + Xbox Live / XSTS / Minecraft）
   * ============================================================ */
  const MS_CFG = {
    clientId: "c36a9fb6-4f2a-41ff-90bd-ae7cc92031eb",
    redirect: "https://login.microsoftonline.com/common/oauth2/nativeclient",
    authorize: "https://login.microsoftonline.com/consumers/oauth2/v2.0/authorize",
    token: "https://login.microsoftonline.com/consumers/oauth2/v2.0/token",
    scope: "XboxLive.signin offline_access",
    legacyAuthorize: "https://login.live.com/oauth20_authorize.srf",
    legacyRedirect: "https://login.live.com/oauth20_desktop.srf",
    legacyScope: "service::user.auth.xboxlive.com::MBI_SSL"
  };
  let msPending = null;
  let msBusy = false;

  function setMsStatus(text, cls) {
    const el = $("#msStatusText");
    if (!el) return;
    el.textContent = text;
    el.className = "provider-note" + (cls ? " " + cls : "");
  }
  function setMsButtonBusy(busy) {
    $$("[data-ms-btn]").forEach((btn) => {
      btn.classList.toggle("loading", !!busy);
      btn.disabled = !!busy;
    });
    const legacy = $("#msLegacyBtn");
    if (legacy) legacy.disabled = !!busy;
  }
  function randomToken() {
    let s = "";
    try {
      const arr = new Uint8Array(16);
      if (window.crypto && crypto.getRandomValues) crypto.getRandomValues(arr); else for (let i = 0; i < arr.length; i++) arr[i] = Math.floor(Math.random() * 256);
      for (let i = 0; i < arr.length; i++) s += arr[i].toString(16).padStart(2, "0");
    } catch (e) { s = String(Date.now()) + Math.random().toString(16).slice(2); }
    return s;
  }
  function msErrorText(text) {
    const raw = String(text || "").trim();
    if (!raw) return "微软登录失败，请重试";
    if (/access_denied/i.test(raw)) return "已取消微软登录";
    if (/AADSTS50011|redirect/i.test(raw)) return "微软登录回调地址不匹配，请尝试「旧版登录入口」";
    if (/AADSTS50020|AADSTS50173|AADSTS70000/i.test(raw)) return "微软账户验证失败，请重新登录";
    if (/AADSTS53003|AADSTS65001/i.test(raw)) return "微软账户暂时无法授权，请稍后再试";
    if (/invalid_grant/i.test(raw)) return "微软授权已过期，请重新点击「登录正版」";
    return raw.length > 180 ? raw.slice(0, 180) + "…" : raw;
  }
  function startMicrosoftLogin(legacy) {
    if (!Bridge || !Bridge.startMicrosoftLogin) {
      openModal("需要在 Cube APP 中登录",
        '<p class="form-note" style="margin-bottom:10px">微软正版登录会打开系统内置的登录页面并在完成后返回 Cube APP，当前是浏览器预览环境，无法完成原生登录回调。</p>' +
        '<div class="detail-actions"><button class="btn primary pressable" onclick="closeTopOverlay && closeTopOverlay()">知道了</button></div>');
      return;
    }
    if (msBusy) { toast("正在登录中，请稍候"); return; }
    msBusy = true;
    setMsButtonBusy(true);
    setMsStatus("正在打开微软登录页…", "");
    const stateToken = randomToken();
    let url = "";
    let redirect = "";
    if (!legacy) {
      redirect = MS_CFG.redirect;
      url = MS_CFG.authorize + "?" + new URLSearchParams({
        client_id: MS_CFG.clientId, response_type: "code", redirect_uri: redirect,
        response_mode: "query", scope: MS_CFG.scope, prompt: "select_account", state: stateToken
      }).toString();
    } else {
      redirect = MS_CFG.legacyRedirect;
      url = MS_CFG.legacyAuthorize + "?" + new URLSearchParams({
        client_id: MS_CFG.clientId, response_type: "token", redirect_uri: redirect,
        scope: MS_CFG.legacyScope, prompt: "select_account", state: stateToken
      }).toString();
    }
    const pending = { legacy: !!legacy, state: stateToken, at: Date.now() };
    msPending = pending;
    try { Bridge.startMicrosoftLogin(url, redirect); } catch (e) {
      msPending = null; msBusy = false; setMsButtonBusy(false);
      setMsStatus("无法打开微软登录页：" + ((e && e.message) || "未知错误"), "err");
    }
    setTimeout(() => {
      if (msPending === pending) {
        msPending = null; msBusy = false; setMsButtonBusy(false);
        setMsStatus("微软登录窗口尚未返回结果，可以关闭登录页后重试", "err");
      }
    }, 8 * 60 * 1000);
  }

  async function msExchangeCode(code, redirect) {
    const body = "grant_type=authorization_code"
      + "&client_id=" + encodeURIComponent(MS_CFG.clientId)
      + "&code=" + encodeURIComponent(code)
      + "&redirect_uri=" + encodeURIComponent(redirect)
      + "&scope=" + encodeURIComponent(MS_CFG.scope);
    const r = await httpJson("POST", MS_CFG.token, body, { "Content-Type": "application/x-www-form-urlencoded", "Accept": "application/json" }, 20000);
    if (!r.ok || !r.data || !r.data.access_token) {
      const detail = r.data && (r.data.error_description || r.data.error) ? (r.data.error_description || r.data.error) : (r.error || ("HTTP " + r.status));
      throw new Error(msErrorText(detail));
    }
    return r.data;
  }

  async function saveMicrosoftProfile(profile, accessToken, refreshToken, msAccessToken, expiresAt, skin, skinUrl) {
    const account = {
      id: "ms_" + profile.id, type: "microsoft", name: profile.name, uuid: profile.id,
      accessToken: accessToken, refreshToken: refreshToken || "",
      msAccessToken: msAccessToken || "", expiresAt: expiresAt,
      skin: skin || "", skinSource: skinUrl || "", createdAt: Date.now()
    };
    return await upsertAccount(account);
  }

  async function completeMicrosoftLogin(msAccess, refreshToken) {
    const xbl = await postJson("https://user.auth.xboxlive.com/user/authenticate", {
      Properties: {
        AuthMethod: "RPS", SiteName: "user.auth.xboxlive.com",
        RpsTicket: (String(msAccess).indexOf("d=") === 0 ? "" : "d=") + msAccess
      },
      RelyingParty: "http://auth.xboxlive.com", TokenType: "JWT"
    }, { "x-xbl-contract-version": "1" });
    if (!xbl.ok || !xbl.data || !xbl.data.Token) throw new Error("Xbox Live 认证失败，请稍后重试");
    const xui = xbl.data.DisplayClaims && xbl.data.DisplayClaims.xui && xbl.data.DisplayClaims.xui[0];
    const uhs = xui && xui.uhs ? xui.uhs : "";
    if (!uhs) throw new Error("Xbox Live 未返回用户标识");

    const xstsRes = await httpJson("POST", "https://xsts.auth.xboxlive.com/xsts/authorize", JSON.stringify({
      Properties: { SandboxId: "RETAIL", UserTokens: [xbl.data.Token] },
      RelyingParty: "rp://api.minecraftservices.com/", TokenType: "JWT"
    }), jsonHeaders({ "x-xbl-contract-version": "1" }));
    const xsts = xstsRes.data || {};
    if (!xstsRes.ok || !xsts.Token) {
      const code = String(xsts.XErr || "");
      const map = {
        "2148916233": "该微软账户还没有 Xbox 档案，请先在 xbox.com 登录一次创建档案",
        "2148916235": "该微软账户所在地区不支持 Xbox Live",
        "2148916227": "该微软账户已被 Xbox Live 封禁",
        "2148916236": "该微软账户需要完成成人验证",
        "2148916237": "该微软账户需要完成成人验证",
        "2148916238": "未成年账户需要由家长加入 Microsoft 家庭组后再登录"
      };
      throw new Error(map[code] || ("Xbox XSTS 认证失败" + (code ? "（" + code + "）" : "")));
    }

    const mcRes = await httpJson("POST", "https://api.minecraftservices.com/authentication/login_with_xbox", JSON.stringify({
      identityToken: "XBL3.0 x=" + uhs + ";" + xsts.Token
    }), jsonHeaders());
    const mc = mcRes.data || {};
    if (!mcRes.ok || !mc.access_token) {
      const detail = mc.errorMessage || mc.error || mc.path || (mcRes.status ? "HTTP " + mcRes.status : "网络错误");
      throw new Error("Minecraft 服务认证失败：" + detail);
    }

    const profRes = await httpJson("GET", "https://api.minecraftservices.com/minecraft/profile", null, { "Authorization": "Bearer " + mc.access_token, "Accept": "application/json" }, 20000);
    if (profRes.status === 404) throw new Error("该微软账户没有购买 Minecraft Java 版，无法用于正版启动");
    if (profRes.status === 401 || profRes.status === 403) throw new Error("Minecraft 档案校验失败，请重新登录");
    if (!profRes.ok || !profRes.data || !profRes.data.id) {
      throw new Error("读取 Minecraft 档案失败：" + (profRes.error || (profRes.status ? "HTTP " + profRes.status : "网络错误")));
    }
    const profile = profRes.data;
    const skins = Array.isArray(profile.skins) ? profile.skins : [];
    const active = skins.find((s) => s.state === "ACTIVE") || skins[0];
    let skinUrl = active && active.url ? active.url : "";
    let skinData = "";
    if (skinUrl) {
      const img = await httpGetImage(skinUrl);
      if (img && img.indexOf("data:") === 0) skinData = img;
    }
    const expiresAt = Date.now() + (Number(mc.expires_in) || 86400) * 1000;
    const saved = await saveMicrosoftProfile(profile, mc.access_token, refreshToken, msAccess, expiresAt, skinData, skinUrl);
    return saved;
  }

  async function refreshMicrosoft(account) {
    if (account.accessToken && account.expiresAt && account.expiresAt > Date.now() + 60000) {
      const profRes = await httpJson("GET", "https://api.minecraftservices.com/minecraft/profile", null, { "Authorization": "Bearer " + account.accessToken, "Accept": "application/json" }, 20000);
      if (profRes.ok && profRes.data && profRes.data.id) {
        const profile = profRes.data;
        const skins = Array.isArray(profile.skins) ? profile.skins : [];
        const active = skins.find((s) => s.state === "ACTIVE") || skins[0];
        let skinData = account.skin || "";
        let skinUrl = active && active.url ? active.url : (account.skinSource || "");
        if (active && active.url && active.url !== account.skinSource) {
          const img = await httpGetImage(active.url);
          if (img && img.indexOf("data:") === 0) skinData = img;
        }
        return await saveMicrosoftProfile(profile, account.accessToken, account.refreshToken, account.msAccessToken, account.expiresAt, skinData, skinUrl);
      }
    }
    if (!account.refreshToken) throw new Error("微软登录已过期，请重新点击「登录正版」");
    const body = "grant_type=refresh_token"
      + "&client_id=" + encodeURIComponent(MS_CFG.clientId)
      + "&refresh_token=" + encodeURIComponent(account.refreshToken)
      + "&scope=" + encodeURIComponent(MS_CFG.scope);
    const r = await httpJson("POST", MS_CFG.token, body, { "Content-Type": "application/x-www-form-urlencoded", "Accept": "application/json" }, 20000);
    if (!r.ok || !r.data || !r.data.access_token) {
      const detail = r.data && (r.data.error_description || r.data.error) ? (r.data.error_description || r.data.error) : (r.error || ("HTTP " + r.status));
      throw new Error("刷新微软令牌失败：" + msErrorText(detail));
    }
    return await completeMicrosoftLogin(r.data.access_token, r.data.refresh_token || account.refreshToken);
  }

  window.__cubeLoginResult = function (result) {
    let res = result;
    if (typeof res === "string") { try { res = JSON.parse(res); } catch (e) { res = { ok: false, error: res }; } }
    const pending = msPending;
    if (!pending) return;
    msPending = null;
    handleMsResult(res || {}, pending).catch((e) => {
      const msg = (e && e.message) || "微软登录失败";
      setMsStatus(msg, "err");
      toast(msg);
    }).then(() => {
      msBusy = false;
      setMsButtonBusy(false);
    });
  };

  async function handleMsResult(res, pending) {
    if (!res.ok) throw new Error(res.error || "已取消微软登录");
    const urlStr = String(res.url || "");
    const hashIdx = urlStr.indexOf("#");
    const queryIdx = urlStr.indexOf("?");
    const query = queryIdx >= 0 ? urlStr.slice(queryIdx + 1, hashIdx > queryIdx ? hashIdx : undefined) : "";
    const hash = hashIdx >= 0 ? urlStr.slice(hashIdx + 1) : "";
    const q = new URLSearchParams(query);
    const h = new URLSearchParams(hash);
    const err = q.get("error") || h.get("error");
    if (err) {
      const desc = q.get("error_description") || h.get("error_description") || "";
      throw new Error(msErrorText(err + " " + desc));
    }
    if (q.get("code")) {
      setMsStatus("已获取授权码，正在换取令牌…", "");
      await wait(40);
      const tokenData = await msExchangeCode(q.get("code"), MS_CFG.redirect);
      setMsStatus("正在验证 Xbox 与 Minecraft 档案…", "");
      await wait(40);
      const acc = await completeMicrosoftLogin(tokenData.access_token, tokenData.refresh_token || "");
      setMsStatus("已登录微软正版：" + acc.name, "ok");
      toast("微软正版登录成功：" + acc.name);
      setTimeout(() => { if ($("#msStatusText")) closeTopOverlay(); }, 420);
      return;
    }
    if (h.get("access_token")) {
      setMsStatus("正在验证 Xbox 与 Minecraft 档案…", "");
      await wait(40);
      const acc = await completeMicrosoftLogin(h.get("access_token"), "");
      setMsStatus("已登录微软正版：" + acc.name, "ok");
      toast("微软正版登录成功：" + acc.name);
      setTimeout(() => { if ($("#msStatusText")) closeTopOverlay(); }, 420);
      return;
    }
    throw new Error("登录页没有返回授权信息，请重试");
  }

  /* ============================================================
   * 第三方认证服务器（authlib-injector / Yggdrasil）
   * ============================================================ */
  function getYggClientToken() {
    let token = "";
    try { token = localStorage.getItem(YGG_CLIENT_TOKEN_KEY) || ""; } catch (e) { /* ignore */ }
    if (!token) { token = offlineUuid("cubeapp-" + randomToken()); try { localStorage.setItem(YGG_CLIENT_TOKEN_KEY, token); } catch (e) { /* ignore */ } }
    return token;
  }
  function normalizeYggRoot(input) {
    let s = String(input || "").trim();
    if (!s) return "";
    if (!/^https?:\/\//i.test(s)) s = "https://" + s;
    s = s.replace(/\/+$/, "");
    s = s.replace(/\/(authserver|sessionserver|session)(\/.*)?$/i, "");
    let host = "";
    try { host = new URL(s).hostname.toLowerCase(); } catch (e) { return ""; }
    if ((host === "littleskin.cn" || host === "www.littleskin.cn") && !/\/api\/yggdrasil$/i.test(s)) {
      s = "https://" + host + "/api/yggdrasil";
    }
    return s;
  }
  function decodeBase64Utf8(b64) {
    const bin = atob(String(b64 || "").replace(/-/g, "+").replace(/_/g, "/"));
    const bytes = new Uint8Array(bin.length);
    for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
    if (typeof TextDecoder !== "undefined") return new TextDecoder("utf-8").decode(bytes);
    return decodeURIComponent(escape(bin));
  }
  async function fetchYggProfile(root, uuid, fallbackName) {
    let name = fallbackName || "";
    let skinUrl = "";
    let skin = "";
    const r = await httpJson("GET", root + "/sessionserver/session/minecraft/profile/" + encodeURIComponent(uuid));
    if (r.ok && r.data) {
      if (r.data.name) name = r.data.name;
      const props = Array.isArray(r.data.properties) ? r.data.properties : [];
      const texturesProp = props.find((p) => p && p.name === "textures");
      if (texturesProp && texturesProp.value) {
        try {
          const parsed = JSON.parse(decodeBase64Utf8(texturesProp.value));
          const skinInfo = parsed && parsed.textures && parsed.textures.SKIN;
          if (skinInfo && skinInfo.url) {
            skinUrl = skinInfo.url;
            const img = await httpGetImage(skinUrl);
            if (img && img.indexOf("data:") === 0) skin = img;
          }
        } catch (e) { /* ignore */ }
      }
    }
    return { name: name || fallbackName, skin: skin, skinUrl: skinUrl };
  }
  function yggAccountId(root, uuid) {
    return "ygg_" + String(root).replace(/^https?:\/\//i, "").replace(/[^a-z0-9]+/gi, "_").toLowerCase() + "_" + uuid;
  }
  function chooseYggProfile(profiles) {
    return new Promise((resolve, reject) => {
      let settled = false;
      const body = openModal("选择游戏角色",
        '<p class="form-note" style="margin-bottom:10px">该账号下有多个角色，选择一个作为当前角色：</p><div class="list" id="yggProfiles"></div>',
        () => { if (!settled) { settled = true; reject(new Error("已取消选择角色")); } });
      const box = $("#yggProfiles", body);
      box.innerHTML = profiles.map((p) =>
        '<button class="row-item pressable" data-ygg-profile="' + escapeHtml(p.id) + '"><div class="row-ico">' + escapeHtml(String(p.name || "?").slice(0, 1).toUpperCase()) + '</div><div class="row-main"><b>' + escapeHtml(p.name) + '</b><small>' + escapeHtml(p.id) + '</small></div></button>'
      ).join("");
      $$("[data-ygg-profile]", body).forEach((btn) => btn.addEventListener("click", () => {
        const p = profiles.find((x) => x.id === btn.getAttribute("data-ygg-profile"));
        if (!p || settled) return;
        settled = true;
        closeTopOverlay();
        resolve(p);
      }));
    });
  }
  async function yggLogin(root, username, password) {
    const clientToken = getYggClientToken();
    const authRes = await httpJson("POST", root + "/authserver/authenticate", JSON.stringify({
      agent: { name: "Minecraft", version: 1 }, username: username, password: password, requestUser: true, clientToken: clientToken
    }), jsonHeaders(), 20000);
    const d = authRes.data || {};
    if (!authRes.ok || !d.accessToken) {
      let msg = d.errorMessage || d.message || "";
      if (!msg && (authRes.status === 403 || d.error === "ForbiddenOperationException")) msg = "邮箱或密码错误，或该角色已被封禁";
      if (!msg) msg = authRes.error ? ("无法连接认证服务器：" + authRes.error) : (authRes.status ? ("认证失败（HTTP " + authRes.status + "）") : "无法连接认证服务器，请检查地址与网络");
      throw new Error(msg);
    }
    let token = d.accessToken;
    const ct = d.clientToken || clientToken;
    let profile = d.selectedProfile;
    if (!profile) {
      const list = Array.isArray(d.availableProfiles) ? d.availableProfiles : [];
      if (!list.length) throw new Error("该账号还没有创建游戏角色，请先在认证服务器创建角色后再登录");
      profile = await chooseYggProfile(list);
      const ref = await httpJson("POST", root + "/authserver/refresh", JSON.stringify({
        accessToken: token, clientToken: ct, selectedProfile: { id: profile.id, name: profile.name }, requestUser: true
      }), jsonHeaders());
      if (ref.ok && ref.data && ref.data.accessToken) token = ref.data.accessToken;
    }
    const info = await fetchYggProfile(root, profile.id, profile.name);
    try { localStorage.setItem(YGG_CLIENT_TOKEN_KEY, ct); } catch (e) { /* ignore */ }
    const account = {
      id: yggAccountId(root, profile.id), type: "yggdrasil", name: info.name || profile.name,
      uuid: profile.id, accessToken: token, clientToken: ct, server: root,
      skin: info.skin || "", skinSource: info.skinUrl || "", createdAt: Date.now()
    };
    const saved = await upsertAccount(account);
    return saved;
  }
  async function refreshYggdrasil(account) {
    const ref = await httpJson("POST", account.server + "/authserver/refresh", JSON.stringify({
      accessToken: account.accessToken, clientToken: account.clientToken, requestUser: true
    }), jsonHeaders(), 20000);
    if (!ref.ok || !ref.data || !ref.data.accessToken) {
      const msg = (ref.data && (ref.data.errorMessage || ref.data.message)) || "";
      throw new Error(msg || "外置登录已过期，请重新输入密码登录");
    }
    const info = await fetchYggProfile(account.server, account.uuid, account.name);
    const updated = Object.assign({}, account, {
      name: info.name || account.name,
      accessToken: ref.data.accessToken,
      selectedProfile: ref.data.selectedProfile || undefined,
      skin: info.skin || account.skin || "",
      skinSource: info.skinUrl || account.skinSource || ""
    });
    return await upsertAccount(updated);
  }
  function openYggModal() {
    const body = openModal("第三方外置登录",
      '<div class="form-stack">' +
        '<label>认证服务器（Yggdrasil API 根地址）<input id="yggRoot" placeholder="https://littleskin.cn/api/yggdrasil" autocomplete="off" /></label>' +
        '<div class="preset-row"><button class="seg-chip pressable" type="button" data-ygg-preset="https://littleskin.cn/api/yggdrasil">使用 LittleSkin 地址</button><button class="seg-chip pressable" type="button" data-ygg-preset="https://littleskin.cn/api/yggdrasil/">LittleSkin（带斜杠）</button></div>' +
        '<label>邮箱 / 用户名<input id="yggUser" placeholder="皮肤站注册邮箱" autocomplete="username" /></label>' +
        '<label>密码<input id="yggPass" type="password" placeholder="皮肤站密码" autocomplete="current-password" /></label>' +
        '<p class="form-note">采用 authlib-injector / Yggdrasil 协议，直接连接你填写的认证服务器；密码只用于本次登录，不会保存到本机。</p>' +
        '<p id="yggError" style="display:none;color:var(--danger);font-size:12px;line-height:1.6"></p>' +
        '<button class="btn primary pressable block" id="yggSubmit">登录外置账户</button>' +
        '<p class="form-note">提示：服务器需要安装 authlib-injector 才能识别外置账户；在手机上可配合支持外置登录的运行器使用同一账户。</p>' +
      '</div>');
    const errEl = $("#yggError", body);
    const showErr = (m) => { errEl.style.display = "block"; errEl.textContent = m; };
    $$("[data-ygg-preset]", body).forEach((b) => b.addEventListener("click", () => {
      $("#yggRoot", body).value = b.getAttribute("data-ygg-preset");
    }));
    let submitting = false;
    const submit = async () => {
      if (submitting) return;
      const rootInput = $("#yggRoot", body);
      const root = normalizeYggRoot(rootInput.value || rootInput.placeholder);
      const user = ($("#yggUser", body).value || "").trim();
      const pass = $("#yggPass", body).value || "";
      errEl.style.display = "none";
      if (!root) { showErr("请填写认证服务器地址，例如 https://littleskin.cn/api/yggdrasil"); return; }
      if (!user) { showErr("请填写邮箱或用户名"); return; }
      if (!pass) { showErr("请填写密码"); return; }
      submitting = true;
      const btn = $("#yggSubmit", body);
      btn.classList.add("loading"); btn.disabled = true;
      try {
        await wait(50);
        const acc = await yggLogin(root, user, pass);
        closeTopOverlay();
        toast("外置登录成功：" + acc.name);
      } catch (e) {
        showErr((e && e.message) || "外置登录失败");
      } finally {
        submitting = false;
        btn.classList.remove("loading"); btn.disabled = false;
      }
    };
    $("#yggSubmit", body).addEventListener("click", submit);
    $("#yggPass", body).addEventListener("keydown", (e) => { if (e.key === "Enter") submit(); });
    $("#yggRoot", body).addEventListener("keydown", (e) => { if (e.key === "Enter") $("#yggUser", body).focus(); });
  }

  /* ============================================================
   * 账户管理
   * ============================================================ */
  const accBusy = {};
  async function upsertAccount(account) {
    const idx = state.accounts.findIndex((a) => a.id === account.id);
    if (idx >= 0) {
      const prev = state.accounts[idx];
      const merged = Object.assign({}, prev, account, { createdAt: prev.createdAt || account.createdAt || Date.now() });
      if (!account.skin && prev.skin) merged.skin = prev.skin;
      if (account.skin && prev.skin && account.skin !== prev.skin) { delete merged.face; delete merged.color; }
      if (!merged.face) delete merged.face;
      if (!merged.color) delete merged.color;
      state.accounts[idx] = merged;
    } else {
      state.accounts.push(account);
    }
    const target = idx >= 0 ? state.accounts[idx] : state.accounts[state.accounts.length - 1];
    await ensureAccountVisual(target);
    state.selectedAccountId = target.id;
    saveState();
    renderHome();
    renderAccounts();
    renderSettings();
    renderGameSettings();
    return target;
  }
  function renderAccountDetails(acc) {
    const box = $("#accountDetails");
    if (!box) return;
    if (!acc) {
      box.innerHTML = '<div class="empty-state"><b>还没有账户</b>点上方「添加账户」登录微软正版、外置登录或创建离线账户。</div>';
      return;
    }
    const face = acc.face || faceForOffline(acc.name);
    const selected = acc.id === state.selectedAccountId;
    const busy = accBusy[acc.id];
    const uuid = acc.uuid || (acc.type === "offline" ? offlineUuid(acc.name) : "");
    let meta = "";
    if (acc.type === "microsoft") {
      const expired = acc.expiresAt && acc.expiresAt < Date.now();
      if (expired) meta = "令牌已过期，点「刷新账户」续期";
      else if (acc.expiresAt) { const d = new Date(acc.expiresAt); meta = "登录有效期至 " + String(d.getMonth() + 1) + "-" + String(d.getDate()).padStart(2, "0") + " " + String(d.getHours()).padStart(2, "0") + ":" + String(d.getMinutes()).padStart(2, "0"); }
      else meta = "微软正版会话已保存";
    } else if (acc.type === "yggdrasil") {
      meta = "认证服务器 " + hostOf(acc.server);
    } else {
      meta = "UUID 由玩家名按官方算法生成，可离线启动";
    }
    const skinStage = acc.skin
      ? '<div class="skin-stage"><img src="' + escapeHtml(acc.skin) + '" alt="皮肤预览" draggable="false" /></div>'
      : '<div class="skin-stage"><div class="skin-face"><span class="mini-face" style="background-image:url(' + face + ')"></span></div></div>';
    const skinNote = acc.skin
      ? "当前皮肤来自" + (acc.type === "microsoft" ? "正版账号档案" : "认证服务器会话") + "，已在首页与启动动画中同步显示。"
      : (acc.type === "offline"
        ? "离线账户没有网络皮肤，这里显示按玩家名生成的像素头像。"
        : "还没有拉取到皮肤，点「刷新账户」重新从账号档案读取。");
    let actions = "";
    if (busy) {
      actions += '<span class="acc-busy"><i></i>刷新中…</span>';
    } else {
      if (!selected) actions += '<button class="btn primary sm pressable" data-acc-select="' + escapeHtml(acc.id) + '">使用此账户</button>';
      actions += '<button class="btn ghost sm pressable" data-acc-refresh="' + escapeHtml(acc.id) + '">刷新账户</button>';
      actions += '<button class="btn ghost sm pressable" data-acc-delete="' + escapeHtml(acc.id) + '">删除</button>';
    }
    box.innerHTML =
      '<div class="acc-hero">' +
        '<div class="acc-big-face"><span class="mini-face" style="background-image:url(' + face + ')"></span></div>' +
        '<div class="acc-hero-main"><h3>' + escapeHtml(acc.name) + (selected ? ' <span class="tag green">当前</span>' : '') + '</h3>' +
        '<p>' + escapeHtml(accountTypeLabel(acc)) + (meta ? " · " + escapeHtml(meta) : "") + '</p>' +
        '<div class="acc-hero-actions">' + actions + '</div></div>' +
      '</div>' +
      '<div class="acc-grid">' +
        '<div class="skin-card"><b>皮肤预览</b>' + skinStage + '<p class="acc-note">' + escapeHtml(skinNote) + '</p></div>' +
        '<div class="skin-card"><b>账户信息</b>' +
          '<div class="ro-field"><span style="flex:1;min-width:0;word-break:break-all">' + escapeHtml(uuid || "未获取到 UUID") + '</span>' +
            '<button class="mini-link pressable" data-acc-copy="' + escapeHtml(uuid || "") + '">复制 UUID</button></div>' +
          '<div class="ro-field"><span>账户类型</span><code>' + escapeHtml(accountTypeLabel(acc)) + '</code></div>' +
          (acc.type === "yggdrasil" ? '<div class="ro-field"><span>认证服务器</span><code>' + escapeHtml(acc.server || "") + '</code></div>' : '') +
          '<div class="cape-box">披风：' + (acc.type === "microsoft" ? "正版账户的披风由 Minecraft 服务端下发，手机端运行器读取账户后显示。" : "外置 / 离线账户的披风由认证服务器或运行器单独配置。") + '</div>' +
        '</div>' +
      '</div>';
  }
  function renderAccounts() {
    const chips = $("#accountChips");
    if (chips) {
      chips.innerHTML = state.accounts.map((account) => {
        const selected = account.id === state.selectedAccountId;
        const face = account.face || faceForOffline(account.name);
        return '<button class="acc-chip pressable' + (selected ? " active" : "") + '" data-acc-select="' + escapeHtml(account.id) + '">' +
          '<span class="acc-chip-face"><span class="mini-face" style="background-image:url(' + face + ')"></span></span>' +
          '<b>' + escapeHtml(account.name) + '</b><small>' + escapeHtml(accountTypeShort(account)) + '</small></button>';
      }).join("");
      const active = chips.querySelector(".acc-chip.active");
      if (active && active.scrollIntoView) { try { active.scrollIntoView({ block: "nearest", inline: "nearest" }); } catch (e) { /* ignore */ } }
    }
    renderAccountDetails(selectedAccount());
    const topFace = $("#topFace");
    const acc = selectedAccount();
    if (topFace && acc) topFace.style.backgroundImage = "url(" + (acc.face || faceForOffline(acc.name)) + ")";
  }
  function openAddAccount() {
    const body = openModal("添加账户",
      '<div class="add-acc-list">' +
        '<div class="add-acc-card">' +
          '<div class="add-acc-head"><span class="add-acc-ico ms"><svg viewBox="0 0 24 24" width="21" height="21"><path d="M4.6 5.8 11 10v4l-6.4 4.2V5.8ZM19.4 5.8 13 10v4l6.4 4.2V5.8Z" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round"/></svg></span>' +
          '<div><b>微软正版</b><small>OAuth 2.0 登录，自动校验 Java 版并同步正版皮肤</small></div></div>' +
          '<div class="add-acc-actions">' +
            '<button class="btn primary sm pressable" data-ms-btn id="msLoginBtn">登录微软正版</button>' +
            '<button class="mini-link pressable" id="msLegacyBtn">旧版登录入口</button>' +
          '</div>' +
          '<p class="provider-note" id="msStatusText">点击后在系统内置页面完成微软登录，完成后自动返回 Cube APP。</p>' +
        '</div>' +
        '<div class="add-acc-card">' +
          '<div class="add-acc-head"><span class="add-acc-ico ygg"><svg viewBox="0 0 24 24" width="21" height="21"><path d="M12 3.6 4.6 7.4v5.2c0 4.2 3.1 6.9 7.4 7.8 4.3-.9 7.4-3.6 7.4-7.8V7.4L12 3.6Z" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round"/><path d="m9 12 2.1 2.1L15.2 10" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg></span>' +
          '<div><b>第三方外置登录</b><small>authlib-injector / Yggdrasil，如 LittleSkin 等皮肤站</small></div></div>' +
          '<div class="add-acc-actions"><button class="btn ghost sm pressable" id="addYggBtn">填写认证服务器</button></div>' +
          '<p class="provider-note">支持任意 Yggdrasil 认证服务器；密码只用于本次登录，不会保存到本机。</p>' +
        '</div>' +
        '<div class="add-acc-card">' +
          '<div class="add-acc-head"><span class="add-acc-ico off"><svg viewBox="0 0 24 24" width="21" height="21"><circle cx="12" cy="8.4" r="3.4" fill="none" stroke="currentColor" stroke-width="1.7"/><path d="M5.4 19.4c.8-3.2 3.4-5 6.6-5s5.8 1.8 6.6 5" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round"/></svg></span>' +
          '<div><b>离线账户</b><small>只填玩家名，适合离线游戏与本地测试</small></div></div>' +
          '<div class="add-acc-actions"><input id="offlineNameInput" maxlength="16" placeholder="玩家名，最多 16 个字符" autocomplete="off" />' +
          '<button class="btn primary sm pressable" id="offlineAddBtn">添加离线账户</button></div>' +
        '</div>' +
      '</div>');
    $("#msLoginBtn", body).addEventListener("click", () => startMicrosoftLogin(false));
    $("#msLegacyBtn", body).addEventListener("click", () => startMicrosoftLogin(true));
    $("#addYggBtn", body).addEventListener("click", openYggModal);
    const offInput = $("#offlineNameInput", body);
    const doOffline = () => {
      if (addOfflineAccount(offInput)) { closeTopOverlay(); }
    };
    $("#offlineAddBtn", body).addEventListener("click", doOffline);
    offInput.addEventListener("keydown", (e) => { if (e.key === "Enter") doOffline(); });
  }
  function addOfflineAccount(inputEl) {
    const input = (inputEl && inputEl.value != null ? inputEl : null) || $("#offlineNameInput") || $("#accountNameInput");
    if (!input) return false;
    let name = String(input.value || "").trim();
    if (!name) { toast("请输入玩家名"); return false; }
    if (name.length > 16) { toast("玩家名最多 16 个字符"); return false; }
    if (/[\s\u0000-\u001f]/.test(name)) { toast("玩家名不能包含空格或控制字符"); return false; }
    if (state.accounts.some((a) => a.type === "offline" && String(a.name).toLowerCase() === name.toLowerCase())) {
      toast("这个离线账户已经存在"); return false;
    }
    const acc = makeOfflineAccount(name);
    state.accounts.push(acc);
    state.selectedAccountId = acc.id;
    saveState();
    input.value = "";
    renderHome(); renderAccounts(); renderSettings(); renderGameSettings();
    toast("已添加离线账户：" + name);
    return true;
  }
  function selectAccount(id) {
    const acc = state.accounts.find((a) => a.id === id);
    if (!acc) return;
    state.selectedAccountId = id;
    saveState();
    renderHome(); renderAccounts(); renderSettings(); renderGameSettings();
    toast("已切换到 " + acc.name);
  }
  function confirmDeleteAccount(id) {
    const acc = state.accounts.find((a) => a.id === id);
    if (!acc) return;
    const body = openModal("删除账户",
      '<p style="color:var(--text-2);line-height:1.75;margin-bottom:4px">确定删除账户 <b>' + escapeHtml(acc.name) + '</b>（' + escapeHtml(accountTypeLabel(acc)) + '）吗？本机保存的登录令牌与皮肤会一并移除，无法撤销。</p>' +
      '<div class="detail-actions"><button class="btn ghost pressable" id="accDelCancel">取消</button><button class="btn danger pressable" id="accDelOk">删除账户</button></div>');
    $("#accDelCancel", body).addEventListener("click", closeTopOverlay);
    $("#accDelOk", body).addEventListener("click", () => {
      state.accounts = state.accounts.filter((a) => a.id !== id);
      if (state.selectedAccountId === id) state.selectedAccountId = state.accounts[0] ? state.accounts[0].id : "";
      if (!state.accounts.length) {
        const def = makeOfflineAccount("Steve");
        state.accounts.push(def);
        state.selectedAccountId = def.id;
      }
      saveState();
      closeTopOverlay();
      renderHome(); renderAccounts(); renderSettings(); renderGameSettings();
      toast("已删除账户：" + acc.name);
    });
  }
  async function refreshAccount(id) {
    const acc = state.accounts.find((a) => a.id === id);
    if (!acc || accBusy[id]) return;
    if (acc.type === "offline") {
      acc.uuid = offlineUuid(acc.name);
      acc.face = faceForOffline(acc.name);
      acc.color = colorForName(acc.name);
      saveState();
      renderHome(); renderAccounts(); renderSettings();
      toast("离线账户信息已刷新");
      return;
    }
    accBusy[id] = true;
    renderAccounts();
    try {
      await wait(40);
      const saved = acc.type === "microsoft" ? await refreshMicrosoft(acc) : await refreshYggdrasil(acc);
      toast("已刷新账户：" + saved.name);
      if (saved.type === "microsoft") setMsStatus("已登录微软正版：" + saved.name, "ok");
    } catch (e) {
      const msg = (e && e.message) || "刷新失败";
      toast(msg);
      if (acc.type === "microsoft") setMsStatus(msg, "err");
    } finally {
      delete accBusy[id];
      renderAccounts();
      renderHome();
      renderSettings();
    }
  }

  /* ============================================================
   * 版本
   * ============================================================ */
  let versionsAll = [];
  let versionFilter = "release";
  let versionQuery = "";
  let versionLoading = false;

  function typeLabel(type) {
    return type === "release" ? "正式版" : type === "snapshot" ? "快照" : type === "old_beta" ? "旧测试版" : type === "old_alpha" ? "旧 Alpha" : (type || "版本");
  }
  const APRIL_FOOLS_IDS = ["15w14a", "1.RV-Pre1", "3D Shareware v1.34", "20w14infinite", "22w13oneblockatatime", "23w13a_or_b", "24w14potato", "25w14craftmine"];
  function isAprilFools(id) {
    const s = String(id || "");
    if (APRIL_FOOLS_IDS.indexOf(s) !== -1) return true;
    return /infinite|oneblock|potato|craftmine|shareware|a_or_b|rv-pre/i.test(s);
  }
  function versionFilterLabel(filter) {
    return filter === "release" ? "正式版" : filter === "snapshot" ? "快照版" : filter === "april_fools" ? "愚人节版" : filter === "ancient" ? "远古版" : "全部版本";
  }
  function typeClass(type) {
    if (type === "snapshot") return "snapshot";
    if (type && type.indexOf("old") === 0) return "old";
    return "";
  }
  function guessJava(id) {
    const m = /^1\.(\d+)/.exec(String(id || ""));
    if (m) { const n = parseInt(m[1], 10); return n >= 18 ? 17 : 8; }
    const major = parseInt(String(id || "0"), 10);
    if (major >= 21) return 21;
    if (major >= 18) return 17;
    return 8;
  }
  async function loadVersions(force) {
    if (versionLoading) return;
    versionLoading = true;
    const hint = $("#versionHint");
    const list = $("#versionList");
    if (hint) hint.textContent = "正在读取 Mojang 版本清单…";
    if (list) list.innerHTML = '<div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div>';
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
    const r = await httpJson("GET", VERSION_MANIFEST, null, null, 15000);
    if (r.ok && r.data && Array.isArray(r.data.versions)) {
      versionsAll = r.data.versions.map((v) => ({ id: v.id, type: v.type, url: v.url, releaseTime: v.releaseTime, time: v.time }));
      try { localStorage.setItem(VERSION_CACHE_KEY, JSON.stringify({ ts: Date.now(), versions: versionsAll })); } catch (e) { /* ignore */ }
      versionLoading = false;
      renderVersions();
      return;
    }
    versionLoading = false;
    try {
      const cached = JSON.parse(localStorage.getItem(VERSION_CACHE_KEY) || "null");
      if (cached && Array.isArray(cached.versions) && cached.versions.length) {
        versionsAll = cached.versions;
        renderVersions();
        if (hint) hint.textContent = "网络不可用，正在显示上次缓存的版本清单。";
        return;
      }
    } catch (e) { /* ignore */ }
    if (hint) hint.textContent = "读取版本清单失败：" + (r.error || (r.status ? "HTTP " + r.status : "网络错误"));
    if (list) list.innerHTML = '<div class="empty-state"><b>加载失败</b>检查网络后点右上角刷新再试一次。</div>';
  }
  function findVersionById(id) { return versionsAll.find((v) => v.id === id) || null; }
  function renderVersions() {
    const list = $("#versionList");
    const hint = $("#versionHint");
    if (!list || !hint) return;
    const isLocal = versionFilter === "local_import";
    const localPanel = $("#localImportPanel");
    const searchWrap = $("#versionSearchWrap");
    const refreshBtn = $("#versionRefresh");
    if (localPanel) localPanel.classList.toggle("hidden", !isLocal);
    if (searchWrap) searchWrap.classList.toggle("hidden", isLocal);
    if (refreshBtn) refreshBtn.classList.toggle("hidden", isLocal);
    const titleEl = $("#versionFrameTitle");
    if (titleEl) titleEl.textContent = isLocal ? "本地导入" : versionFilterLabel(versionFilter);
    if (isLocal) {
      list.innerHTML = "";
      list.classList.add("hidden");
      hint.classList.add("hidden");
      return;
    }
    list.classList.remove("hidden");
    if (versionLoading && !versionsAll.length) {
      hint.textContent = "正在获取 Minecraft 版本列表...";
      hint.classList.remove("hidden");
      list.innerHTML = '<div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div>';
      return;
    }
    hint.classList.add("hidden");
    const query = versionQuery.trim().toLowerCase();
    const items = versionsAll.filter((v) => {
      if (versionFilter === "release" && v.type !== "release") return false;
      if (versionFilter === "snapshot" && (v.type !== "snapshot" || isAprilFools(v.id))) return false;
      if (versionFilter === "april_fools" && !isAprilFools(v.id)) return false;
      if (versionFilter === "ancient" && !(v.type === "old_beta" || v.type === "old_alpha")) return false;
      if (query && v.id.toLowerCase().indexOf(query) === -1) return false;
      return true;
    });
    if (!items.length) {
      list.innerHTML = '<div class="empty-state"><b>' + (versionsAll.length ? "没有找到匹配的版本" : "还没有可下载的版本") + '</b></div>';
      return;
    }
    const selectedId = state.selectedVersion ? state.selectedVersion.id : "";
    list.innerHTML = items.slice(0, 200).map((v) => {
      const isSelected = v.id === selectedId;
      return '<button class="row-item pressable' + (isSelected ? " selected" : "") + '" data-version-id="' + escapeHtml(v.id) + '">' +
        '<div class="row-ico ' + typeClass(v.type) + '">' + escapeHtml(v.id.slice(0, 1).toUpperCase()) + '</div>' +
        '<div class="row-main"><b>' + escapeHtml(v.id) + '</b><small>' + escapeHtml(typeLabel(v.type)) + '</small></div>' +
        '<div class="row-side">' + (isSelected ? '<span class="v-check">已选择</span>' : '') + '<span class="row-date">' + escapeHtml(v.releaseTime ? v.releaseTime.slice(0, 10) : "未知日期") + '</span></div>' +
        '</button>';
    }).join("");
  }

  async function fetchLoaderVersion(gameId, loader) {
    try {
      let url = "";
      if (loader === "fabric") url = "https://meta.fabricmc.net/v2/versions/loader/" + encodeURIComponent(gameId);
      else if (loader === "quilt") url = "https://meta.quiltmc.org/v3/versions/loader/" + encodeURIComponent(gameId);
      if (!url) return "";
      const r = await httpJson("GET", url, null, null, 12000);
      if (r.ok && Array.isArray(r.data) && r.data.length && r.data[0] && r.data[0].loader) {
        return String(r.data[0].loader.version || "");
      }
    } catch (e) { /* ignore */ }
    return "";
  }
  async function selectVersion(version, loader, loaderVersion) {
    loader = loader || (state.settings && state.settings.defaultLoader) || "vanilla";
    state.selectedVersion = {
      id: version.id, type: version.type, releaseTime: version.releaseTime || "",
      url: version.url || "", loader: loader, loaderVersion: loaderVersion || ""
    };
    state.gameMeta = state.gameMeta || {};
    if (!state.gameMeta[version.id]) {
      state.gameMeta[version.id] = { desc: "", created: Date.now() };
    }
    saveState();
    renderHome();
    renderVersions();
    renderGameSettings();
    if ((loader === "fabric" || loader === "quilt") && !loaderVersion) {
      const lv = await fetchLoaderVersion(version.id, loader);
      const cur = state.selectedVersion;
      if (lv && cur && cur.id === version.id && cur.loader === loader && !cur.loaderVersion) {
        cur.loaderVersion = lv;
        saveState();
        renderHome();
        renderVersions();
        renderGameSettings();
      }
    }
    return state.selectedVersion;
  }
  function openVersionDetail(version, afterSet) {
    const known = findVersionById(version.id);
    const url = (known && known.url) || version.url;
    const cur = state.selectedVersion;
    const same = !!(cur && cur.id === version.id);
    let chosenLoader = same && cur.loader ? cur.loader : ((state.settings && state.settings.defaultLoader) || "vanilla");
    let chosenLoaderVersion = same && cur.loader === chosenLoader ? (cur.loaderVersion || "") : "";
    const body = openModal("版本详情", '<div class="detail-desc">正在读取版本信息…</div>');
    if (!url) {
      body.innerHTML = '<div class="empty-state"><b>缺少版本信息</b>请刷新版本列表后再试。</div>';
      return;
    }
    httpJson("GET", url, null, null, 15000).then((r) => {
      if (!r.ok || !r.data) throw new Error(r.error || (r.status ? "HTTP " + r.status : "网络错误"));
      const detail = r.data;
      const downloads = detail.downloads || {};
      const client = downloads.client || null;
      const server = downloads.server || null;
      const javaMajor = detail.javaVersion && detail.javaVersion.majorVersion ? detail.javaVersion.majorVersion : guessJava(detail.id);
      const libraries = Array.isArray(detail.libraries) ? detail.libraries.length : 0;
      const assetIndex = detail.assetIndex && detail.assetIndex.id ? detail.assetIndex.id : (detail.assets || "-");
      const chosen = same && cur && cur.id === detail.id;
      body.innerHTML =
        '<div class="detail-hero"><div class="row-ico">' + escapeHtml(String(detail.id).slice(0, 1).toUpperCase()) + '</div>' +
        '<div><h4>' + escapeHtml(detail.id) + '</h4><p>' + escapeHtml(typeLabel(detail.type)) + ' · ' + escapeHtml(detail.releaseTime ? detail.releaseTime.slice(0, 10) : "") + '</p></div></div>' +
        '<div class="detail-chips"><span class="detail-chip">Java ' + escapeHtml(javaMajor) + '</span><span class="detail-chip">' + libraries + ' 个依赖库</span><span class="detail-chip">资源索引 ' + escapeHtml(assetIndex) + '</span></div>' +
        '<div class="info-grid">' +
          '<div class="info-cell"><small>客户端 Jar</small><b>' + (client ? escapeHtml(formatBytes(client.size)) : "无") + '</b></div>' +
          '<div class="info-cell"><small>服务端 Jar</small><b>' + (server ? escapeHtml(formatBytes(server.size)) : "无") + '</b></div>' +
          '<div class="info-cell"><small>主类</small><b>' + escapeHtml(detail.mainClass || "-") + '</b></div>' +
          '<div class="info-cell"><small>启动参数</small><b>' + (detail.arguments ? "支持参数模板" : "旧版参数") + '</b></div>' +
        '</div>' +
        '<div class="detail-section-title">加载器</div>' +
        '<div class="chip-wrap" id="vdLoaders" style="margin-bottom:8px">' +
          LOADERS.map((l) => '<button class="seg-chip pressable' + (l.id === chosenLoader ? " active" : "") + '" data-loader="' + l.id + '">' + escapeHtml(l.name) + '</button>').join("") +
        '</div>' +
        '<p class="field-hint" id="vdLoaderHint" style="margin-top:0"></p>' +
        '<div class="detail-actions">' +
          '<button class="btn primary pressable" id="vdSelect">' + (chosen ? "更新当前版本设置" : "设为当前版本") + '</button>' +
          '<button class="btn ghost pressable" id="vdClient"' + (client ? "" : " disabled") + '>下载客户端 Jar' + (client ? "（" + escapeHtml(formatBytes(client.size)) + "）" : "") + '</button>' +
          '<button class="btn ghost pressable" id="vdJson">下载版本 JSON</button>' +
          (server ? '<button class="btn ghost pressable" id="vdServer">下载服务端 Jar</button>' : '') +
          '<button class="btn ghost pressable" id="vdCopy">复制版本信息</button>' +
        '</div>';
      const hintEl = () => $("#vdLoaderHint", body);
      const paintLoaders = () => {
        $$("#vdLoaders .seg-chip", body).forEach((c) => c.classList.toggle("active", c.getAttribute("data-loader") === chosenLoader));
        const el = hintEl();
        if (!el) return;
        if (chosenLoader === "vanilla") el.textContent = "原版：不加载任何 Mod，直接使用官方版本。";
        else if (chosenLoader === "fabric" || chosenLoader === "quilt") el.textContent = chosenLoaderVersion ? (loaderName(chosenLoader) + " 最新加载器：" + chosenLoaderVersion) : ("正在查询 " + loaderName(chosenLoader) + " 加载器版本…");
        else el.textContent = loaderName(chosenLoader) + "：具体加载器版本由手机端运行器自动匹配。";
      };
      paintLoaders();
      $$("#vdLoaders .seg-chip", body).forEach((chip) => chip.addEventListener("click", async () => {
        const id = chip.getAttribute("data-loader");
        if (id === chosenLoader) return;
        chosenLoader = id; chosenLoaderVersion = "";
        paintLoaders();
        if (id === "fabric" || id === "quilt") {
          const lv = await fetchLoaderVersion(detail.id, id);
          if (chosenLoader !== id) return;
          chosenLoaderVersion = lv || "";
          paintLoaders();
        }
      }));
      $("#vdSelect", body).addEventListener("click", async () => {
        const btn = $("#vdSelect", body);
        if (btn.disabled) return;
        btn.classList.add("loading"); btn.disabled = true;
        try {
          await selectVersion({ id: detail.id, type: detail.type, releaseTime: detail.releaseTime, url: url }, chosenLoader, chosenLoaderVersion);
          closeTopOverlay();
          toast("已设为当前版本：" + versionDisplay(state.selectedVersion));
          if (typeof afterSet === "function") afterSet();
        } catch (e) {
          toast((e && e.message) || "设置失败");
          btn.classList.remove("loading"); btn.disabled = false;
        }
      });
      if (client) $("#vdClient", body).addEventListener("click", () => downloadFile(client.url, detail.id + ".jar", "Minecraft " + detail.id + " 客户端"));
      $("#vdJson", body).addEventListener("click", () => downloadFile(url, detail.id + ".json", "Minecraft " + detail.id + " 版本信息"));
      if (server) $("#vdServer", body).addEventListener("click", () => downloadFile(server.url, "server-" + detail.id + ".jar", "Minecraft " + detail.id + " 服务端"));
      $("#vdCopy", body).addEventListener("click", () => copyText(JSON.stringify({ id: detail.id, type: detail.type, java: javaMajor, loader: chosenLoader, loaderVersion: chosenLoaderVersion, client: client ? client.url : null, server: server ? server.url : null }, null, 2)));
    }).catch((err) => {
      body.innerHTML = '<div class="empty-state"><b>读取失败</b>' + escapeHtml((err && err.message) || "网络错误") + '</div>';
    });
  }
  function openVersionPicker() {
    const body = openModal("选择版本",
      '<div class="search-modal-input"><svg viewBox="0 0 24 24" width="17" height="17"><circle cx="11" cy="11" r="6.5" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="m16 16 4 4" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg><input id="vpSearch" placeholder="搜索版本号，例如 1.20.1" autocomplete="off" /></div>' +
      '<div class="palette-list" id="vpList"></div>' +
      '<div class="detail-actions"><button class="btn ghost pressable" id="vpMore">打开版本页 · 安装加载器</button></div>');
    const listEl = $("#vpList", body);
    const inp = $("#vpSearch", body);
    const paint = () => {
      if (!versionsAll.length) {
        listEl.innerHTML = '<div class="empty-state"><b>正在读取版本清单…</b>请稍候，或点下方前往版本页。</div>';
        return;
      }
      const q = String(inp.value || "").trim().toLowerCase();
      const items = versionsAll.filter((v) => (!q && v.type === "release") || (q && v.id.toLowerCase().indexOf(q) !== -1));
      if (!items.length) { listEl.innerHTML = '<div class="empty-state"><b>没有匹配的版本</b>换个版本号试试。</div>'; return; }
      listEl.innerHTML = items.slice(0, 30).map((v) =>
        '<button class="palette-item pressable" data-vp-id="' + escapeHtml(v.id) + '"><span class="pi-ico">' + escapeHtml(v.id.slice(0, 1).toUpperCase()) + '</span><span style="flex:1;min-width:0"><b>' + escapeHtml(v.id) + '</b><small>' + escapeHtml(typeLabel(v.type) + " · " + (v.releaseTime ? v.releaseTime.slice(0, 10) : "")) + '</small></span></button>'
      ).join("");
    };
    paint();
    inp.addEventListener("input", paint);
    listEl.addEventListener("click", async (e) => {
      const btn = e.target.closest("[data-vp-id]");
      if (!btn) return;
      const v = findVersionById(btn.getAttribute("data-vp-id"));
      if (!v) return;
      closeTopOverlay();
      await selectVersion(v);
      toast("已选择版本：" + versionDisplay(state.selectedVersion));
    });
    $("#vpMore", body).addEventListener("click", () => { closeTopOverlay(); switchTab("versions"); });
    if (!versionsAll.length) loadVersions(false).then(paint, paint);
    setTimeout(() => { try { inp.focus(); } catch (e) { /* ignore */ } }, 330);
  }
  function openLoaderPicker() {
    const v = state.selectedVersion;
    if (!v) { openVersionPicker(); return; }
    const body = openModal("选择加载器",
      '<p class="form-note" style="margin-bottom:10px">当前版本：<b>' + escapeHtml(v.id) + '</b>。切换加载器后首页胶囊与启动摘要会同步更新。</p>' +
      '<div class="chip-wrap" id="lpLoaders">' + LOADERS.map((l) => '<button class="seg-chip pressable' + ((v.loader || "vanilla") === l.id ? " active" : "") + '" data-lp="' + l.id + '">' + escapeHtml(l.name) + '</button>').join("") + '</div>' +
      '<p class="field-hint">Fabric / Quilt 会自动查询该游戏版本对应的最新加载器版本；Forge / NeoForge 由运行器匹配。</p>');
    $$("[data-lp]", body).forEach((btn) => btn.addEventListener("click", async () => {
      const id = btn.getAttribute("data-lp");
      closeTopOverlay();
      await selectVersion({ id: v.id, type: v.type, releaseTime: v.releaseTime, url: v.url }, id, "");
      toast("加载器已切换为 " + loaderName(id));
    }));
  }

  /* ============================================================
   * 资源（Modrinth）
   * ============================================================ */
  let resourceType = "mod";
  function resourceTypeLabel(type) {
    return type === "resourcepack" ? "资源包" : type === "datapack" ? "数据包" : type === "shader" ? "光影包" : type === "world" ? "世界" : type === "modpack" ? "整合包" : "模组";
  }
  let resourceQuery = "";
  let resourceLoading = false;
  let resourceItems = [];
  let resourceSearchTimer = null;

  async function loadResources() {
    if (resourceLoading) return;
    resourceLoading = true;
    const list = $("#resourceList");
    const hint = $("#resourceHint");
    const rt = $("#resourceFrameTitle");
    if (rt) rt.textContent = resourceTypeLabel(resourceType);
    if (hint) { hint.textContent = "正在加载" + resourceTypeLabel(resourceType) + "…"; hint.classList.remove("hidden"); }
    if (list) list.innerHTML = '<div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div>';
    const params = new URLSearchParams();
    params.set("limit", "20");
    params.set("index", resourceQuery.trim() ? "relevance" : "downloads");
    params.set("query", resourceQuery.trim());
    params.set("facets", JSON.stringify([["project_type:" + resourceType]]));
    const r = await httpJson("GET", "https://api.modrinth.com/v2/search?" + params.toString(), null, null, 15000);
    resourceLoading = false;
    if (r.ok && r.data) {
      resourceItems = r.data.hits || [];
      if (hint) hint.classList.add("hidden");
      renderResources();
    } else {
      if (hint) { hint.textContent = "加载失败：" + (r.error || (r.status ? "HTTP " + r.status : "网络错误")); hint.classList.remove("hidden"); }
      if (list) list.innerHTML = '<div class="empty-state"><b>加载失败</b>检查网络后重试，或换一个关键词。</div>';
    }
  }
  function renderResources() {
    const list = $("#resourceList");
    if (!list) return;
    if (resourceLoading && !resourceItems.length) return;
    if (!resourceItems.length) {
      list.innerHTML = '<div class="empty-state"><b>没有找到匹配的' + resourceTypeLabel(resourceType) + '</b></div>';
      return;
    }
    list.innerHTML = resourceItems.map((item) => {
      const icon = item.icon_url
        ? '<img src="' + escapeHtml(item.icon_url) + '" alt="" loading="lazy" onerror="this.style.display=\'none\'" />'
        : escapeHtml(String(item.title || "?").slice(0, 1).toUpperCase());
      const author = item.author || (item.organization ? item.organization : "Modrinth");
      return '<button class="r-item pressable" data-project-id="' + escapeHtml(item.project_id) + '">' +
        '<div class="r-icon" style="background:' + (item.icon_url ? "var(--surface-2)" : colorForName(item.title || "")) + '">' + icon + '</div>' +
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
      httpJson("GET", "https://api.modrinth.com/v2/project/" + encodeURIComponent(projectId), null, null, 15000),
      httpJson("GET", "https://api.modrinth.com/v2/project/" + encodeURIComponent(projectId) + "/version", null, null, 15000)
    ]).then(([pr, vr]) => {
      if (!pr.ok || !pr.data) throw new Error(pr.error || (pr.status ? "HTTP " + pr.status : "网络错误"));
      const project = pr.data;
      const versions = vr.ok && Array.isArray(vr.data) ? vr.data : [];
      const icon = project.icon_url
        ? '<img src="' + escapeHtml(project.icon_url) + '" alt="" style="width:100%;height:100%;object-fit:cover" />'
        : escapeHtml(String(project.title || "?").slice(0, 1).toUpperCase());
      const categories = (project.categories || []).slice(0, 8).map((c) => '<span class="detail-chip">' + escapeHtml(c) + '</span>').join("");
      const loaders = (project.loaders || []).slice(0, 6).map((l) => '<span class="detail-chip">' + escapeHtml(l) + '</span>').join("");
      const gameVersions = (project.game_versions || []).slice(-8).reverse().map((v) => '<span class="detail-chip">' + escapeHtml(v) + '</span>').join("");
      const desc = String(project.body || project.description || "").replace(/!\[[^\]]*\]\([^)]*\)/g, "").replace(/\[([^\]]+)\]\([^)]*\)/g, "$1").replace(/[#*`>]/g, "").trim();
      const versionRows = versions.slice(0, 4).map((v) => {
        const files = v.files || [];
        const primary = files.find((f) => f.primary) || files[0];
        if (!primary) return "";
        return '<div class="file-row"><div class="fmain"><b>' + escapeHtml(v.name || v.version_number || "文件") + '</b>' +
          '<small>' + escapeHtml(primary.filename || "") + ' · ' + escapeHtml(formatBytes(primary.size)) +
          ' · ' + escapeHtml((v.game_versions || []).slice(0, 2).join(", ")) + '</small></div>' +
          '<button class="mini-btn primary pressable" data-file-url="' + escapeHtml(primary.url) + '" data-file-name="' + escapeHtml(primary.filename || "download.jar") + '">下载</button></div>';
      }).join("");
      body.innerHTML =
        '<div class="detail-hero"><div class="r-icon" style="background:' + (project.icon_url ? "var(--surface-2)" : colorForName(project.title || "")) + '">' + icon + '</div>' +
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
      $("#rdOpen", body).addEventListener("click", () => openExternal(link));
      $("#rdCopy", body).addEventListener("click", () => copyText(link));
    }).catch((err) => {
      body.innerHTML = '<div class="empty-state"><b>读取失败</b>' + escapeHtml((err && err.message) || "网络错误") + '</div>';
    });
  }

  /* ============================================================
   * 联机服务器
   * ============================================================ */
  const serverStatus = {};
  const SERVER_SUGGESTIONS = [
    ["Hypixel", "play.hypixel.net"],
    ["CubeCraft", "play.cubecraft.net"],
    ["2b2t", "2b2t.org"],
    ["Minecraft Central", "play.mccentral.org"]
  ];
  function renderServers() {
    const list = $("#serverList");
    const countEl = $("#serverCount");
    if (countEl) countEl.textContent = state.servers.length + " 个";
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
          const players = d.players ? ((d.players.online != null ? d.players.online : "?") + "/" + (d.players.max != null ? d.players.max : "?")) : "-";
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
        '<button class="mini-btn pressable" data-server-delete="' + escapeHtml(server.id) + '">删除</button></div></div>';
    }).join("");
  }
  function renderServerSuggestions() {
    const box = $("#serverSuggestions");
    if (!box) return;
    box.innerHTML = SERVER_SUGGESTIONS.map(([name, addr]) =>
      '<button class="seg-chip pressable" data-suggest-addr="' + escapeHtml(addr) + '" data-suggest-name="' + escapeHtml(name) + '">' + escapeHtml(name) + '</button>'
    ).join("");
  }
  async function checkServer(id) {
    const server = state.servers.find((s) => s.id === id);
    if (!server) return;
    serverStatus[id] = { loading: true };
    renderServers();
    const r = await httpJson("GET", "https://api.mcsrvstat.us/3/" + encodeURIComponent(server.address), null, null, 12000);
    if (r.ok && r.data) serverStatus[id] = { data: r.data };
    else serverStatus[id] = { error: "查询失败" };
    renderServers();
  }
  function checkAllServers() {
    state.servers.forEach((server, index) => { setTimeout(() => checkServer(server.id), index * 160); });
  }
  function addServer(name, address) {
    name = String(name || "").trim();
    address = String(address || "").trim().replace(/^https?:\/\//i, "").replace(/\/+$/, "");
    if (!address) { toast("请输入服务器地址"); return false; }
    if (/\s/.test(address)) { toast("服务器地址不能包含空格"); return false; }
    if (state.servers.some((s) => s.address.toLowerCase() === address.toLowerCase())) { toast("这个服务器已经保存过了"); return false; }
    if (!name) name = address.split(":")[0];
    const server = { id: "srv_" + Date.now(), name: name.slice(0, 24), address: address, createdAt: Date.now() };
    state.servers.push(server);
    saveState();
    renderServers();
    checkServer(server.id);
    return true;
  }

  /* ============================================================
   * Cubi 离线对话
   * ============================================================ */
  const CHAT_SUGGESTIONS = ["怎么登录微软正版？", "LittleSkin 外置登录怎么用？", "启动提示缺少运行器怎么办？", "1.20.1 用哪个 Java？"];
  const CHAT_FALLBACKS = [
    "这个问题离线时我了解得还不够。可以问我 Java 版本、正版/外置登录、启动游戏、内存分配、Mod 排查这类问题，也可以让我报时、算算术或讲个笑话。",
    "这句我暂时没匹配到答案。换个说法试试，或者问「怎么登录正版」「启动游戏需要什么」「Mod 冲突怎么办」。",
    "离线知识范围有限，不过启动器和 Minecraft 的常见问题我都能接。需要更多能力可以试用桌面端 Cube Launcher 1.3.8。"
  ];
  const CHAT_ENTRIES = [
    { k: ["java", "jdk", "jre", "运行时", "版本不匹配", "java版本"], a: "Java 版本这样对应：\n• 1.21 及以上 → Java 21\n• 1.18 ~ 1.20.4 → Java 17\n• 1.16.5 及更早 → Java 8\n手机端由 PojavLauncher / FCL 等运行器自带 Java 运行时；桌面版「设置 → Java」可以自动扫描并下载。" },
    { k: ["内存", "分配", "卡顿", "掉帧", "outofmemory", "内存不足"], a: "内存建议：8 GB 物理内存分 3~4 GB，16 GB 分 6~8 GB，不要超过物理内存的 60%。在 Cube APP「设置 → 启动 → 内存分配」里调整后会写入启动摘要；装了很多 Mod 还是卡，优先装 Sodium / Lithium 这类优化 Mod。" },
    { k: ["mod", "模组", "冲突", "崩溃", "闪退", "报错", "日志"], a: "排查 Mod 冲突用二分法：先只留一半 Mod 启动，能进游戏说明问题在另一半，反复对半缩小。\n另外确认没有把 Forge 和 Fabric 的 Mod 混装，并查看 logs/latest.log 末尾的报错。" },
    { k: ["forge", "fabric", "neoforge", "quilt", "加载器"], a: "Fabric 轻量、启动快，适合新版本和高帧率优化；Forge 生态老，1.20.1 及以前的大型整合包常用；NeoForge 是 1.20.1 之后从 Forge 分出的分支；Quilt 与 Fabric 生态相近。同一个实例只能装一种加载器，在版本详情或首页胶囊可以切换默认加载器。" },
    { k: ["整合包", "modpack", "curseforge"], a: "整合包自带对应版本的加载器和 Mod。可以在「资源」页搜索整合包并下载，或把整合包导入运行器；桌面版 Cube Launcher 支持搜索安装和拖入本地整合包。" },
    { k: ["下载", "速度", "慢", "源", "镜像"], a: "下载慢可以在桌面版「设置 → 下载」把下载源切到 BMCLAPI，并发调到 64 左右；在 Cube APP 里资源文件通过系统下载管理器保存到 Downloads/CubeAPP 目录。" },
    { k: ["正版", "微软", "microsoft", "xbox", "oauth", "两步验证", "验证码", "拥有"], a: "微软正版登录：账户页 →「登录正版」，在打开的微软页面输入账号密码（支持两步验证）。Cube APP 会用 OAuth 2.0 换取令牌，再经 Xbox Live → XSTS → Minecraft 校验是否拥有 Java 版，成功后自动读取皮肤与档案。\n若提示没有 Xbox 档案，先在 xbox.com 登录一次；令牌过期时点账户旁的刷新按钮会自动续期。" },
    { k: ["外置", "第三方", "yggdrasil", "authlib", "littleskin", "皮肤站", "外置登录"], a: "第三方认证（外置登录）使用 Yggdrasil 协议，适用于 LittleSkin 等皮肤站或自建皮肤站：账户页 →「外置登录」→ 填写认证服务器地址（如 https://littleskin.cn/api/yggdrasil）、邮箱和密码。\n登录后会自动读取可用角色、UUID 与皮肤；进入服务器时该服务器需要配置 authlib-injector 才能识别外置账户。" },
    { k: ["启动", "运行", "pojav", "fcl", "java版", "玩", "进不去", "打不开", "运行器", "初始化"], a: "Cube APP 1.1.3 点「启动游戏」后会显示初始化加载动画，并依次校验账户会话、版本信息与 Java 运行器，最后生成启动摘要。\n安卓上运行 Minecraft Java 版需要安装 PojavLauncher 或 Fold Craft Launcher 等自带 Java 运行时的启动器，检测到后会自动唤起它；未安装时可在「设置 → 运行环境」里下载。" },
    { k: ["皮肤", "披风", "skin", "cape", "头像"], a: "正版账户登录后会自动拉取当前皮肤并裁出首页头像；外置账户会从认证服务器的会话接口读取皮肤；离线账户会根据玩家名生成像素头像。桌面版还支持上传 64×64 自定义皮肤。" },
    { k: ["账户", "账号", "离线", "登录", "切换"], a: "Cube APP 1.1.3 支持三类账户：微软正版、第三方外置登录（Yggdrasil）与离线账户。在「账户」页添加后点「使用」即可切换，首页头像、背景与启动摘要都会跟着变化。" },
    { k: ["联机", "服务器", "多人", "好友", "局域网", "hypixel"], a: "在「联机」页保存服务器地址，可以直接查询在线人数、版本与 MOTD；推荐列表里有 Hypixel、CubeCraft 等。要临时开房间，可以用桌面版「多人游戏 → 创建房间」。" },
    { k: ["红石", "附魔", "末影龙", "末地", "下界", "末影人"], a: "附魔台周围放 15 个书架可以解锁 30 级附魔；去末地需要末影之眼找到要塞；去下界用 10 个黑曜石搭框架。遇到具体的红石电路问题，可以说说你想实现什么。" },
    { k: ["资源", "modrinth", "光影", "材质", "shader", "材质包", "数据包"], a: "在「资源」页可以搜索 Modrinth 上的模组、整合包、材质包、光影与数据包，点开项目能查看简介并下载最新文件。" },
    { k: ["更新", "升级", "版本", "启动器", "1.3.8", "1.1.0"], a: "桌面端 Cube Launcher 最新版本是 1.3.8（Windows / Linux），发布在 GitHub Releases；本应用 Cube APP 当前版本 1.1.3，整个界面 1:1 还原桌面端（左侧 Dock 横移到顶部、去掉最小化/最大化/关闭），支持微软正版与第三方外置登录、版本与资源管理、联机与启动加载动画。" },
    { k: ["你是谁", "cubi", "小库", "名字", "介绍", "能做什么", "帮助", "help"], a: "我是 Cubi，Cube Launcher 的助手。现在是离线对话，不需要配置模型。\n可以问我 Minecraft 的 Java、内存、Mod 排错、正版/外置登录、启动游戏、红石与开服，也可以让我报时、做算术或讲个笑话。" },
    { k: ["你好", "hi", "hello", "嗨", "在吗", "你好吗"], a: "在的，你好呀。今天想聊点什么？可以直接问 Minecraft 和启动器的问题，也可以随便聊聊。" },
    { k: ["谢谢", "thanks", "感谢"], a: "不客气，能帮上忙就好。还有问题随时说。" },
    { k: ["再见", "拜拜", "bye", "晚安"], a: "好的，玩得开心，下次见。" },
    { k: ["笑话", "段子", "逗我", "joke"], a: "苦力怕为什么不去参加聚会？它一激动，大家就都散了。" },
    { k: ["早安", "早上好", "晚上好", "中午好"], a: "你好呀，我是 Cubi。想聊什么直接说。" }
  ];
  let chatMessages = [];
  function pushChat(role, content) {
    chatMessages.push({ role: role, content: content });
    const list = $("#chatList");
    if (!list) return null;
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
    const list = $("#chatList");
    if (!list) return;
    list.innerHTML = "";
    pushChat("bot", "嗨，我是 Cubi，Cube APP 的助手。\n现在不配置模型也能直接聊：正版 / 外置登录、启动游戏、版本与加载器、Java、内存、Mod 排错都可以问，也可以让我报时、算算术或讲个笑话。");
    const box = $("#chatSuggest");
    if (!box) return;
    box.innerHTML = CHAT_SUGGESTIONS.map((s) => '<button class="sug-chip pressable">' + escapeHtml(s) + '</button>').join("");
    box.onclick = (e) => {
      const chip = e.target.closest(".sug-chip");
      if (!chip) return;
      const input = $("#chatInput");
      input.value = chip.textContent;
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
      } catch (e) { /* ignore */ }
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
  let chatBusy = false;
  function sendChat() {
    const input = $("#chatInput");
    if (!input) return;
    const text = String(input.value || "").trim();
    if (!text) return;
    if (text.length > 2000) { toast("问题太长了，精简一下再发"); return; }
    if (chatBusy) { toast("上一则还在回答，先等一下"); return; }
    input.value = "";
    input.style.height = "auto";
    pushChat("user", text);
    const typing = document.createElement("div");
    typing.className = "msg bot typing";
    typing.innerHTML = "<i></i><i></i><i></i>";
    const list = $("#chatList");
    if (list) list.appendChild(typing);
    scrollChatToEnd();
    const ai = (state.settings && state.settings.ai) || {};
    if (!ai.endpoint || !ai.model) {
      setTimeout(() => {
        try { typing.remove(); } catch (e) { /* ignore */ }
        pushChat("bot", offlineReply(text));
      }, 360);
      return;
    }
    chatBusy = true;
    (async () => {
      try {
        const history = chatMessages.filter((m) => !m.typing).slice(-10).map((m) => ({ role: m.role === "user" ? "user" : "assistant", content: m.text }));
        const answer = await aiRequest(ai.endpoint, ai.apiKey, ai.model, [{ role: "system", content: "你是 Cube Launcher 的安卓端助手 Cubi，回答简洁准确，使用简体中文。" }].concat(history), 800);
        try { typing.remove(); } catch (e) { /* ignore */ }
        pushChat("bot", answer);
      } catch (e) {
        try { typing.remove(); } catch (e2) { /* ignore */ }
        pushChat("bot", offlineReply(text));
        toast("在线模型请求失败，已用离线知识库回答");
      } finally { chatBusy = false; }
    })();
  }

  /* ============================================================
   * 设置
   * ============================================================ */
  const PACKAGE_LABELS = {
    "net.kdt.pojavlaunch": "PojavLauncher",
    "com.tungsten.fcl": "Fold Craft Launcher",
    "com.zalithlauncher": "Zalith Launcher",
    "org.levimc": "Levimc Launcher"
  };
  function readLauncherEnv() {
    const info = refreshDeviceInfo();
    const pkg = String((info && info.javaLauncher) || "");
    return { pkg: pkg, label: PACKAGE_LABELS[pkg] || (pkg || "Java 运行器"), info: info };
  }
  function setSegActive(sel, attr, val) {
    $$(sel + " .seg").forEach((b) => b.classList.toggle("active", b.getAttribute(attr) === val));
  }
  function setSwitch(id, on) {
    const el = $(id);
    if (el) el.setAttribute("aria-checked", on ? "true" : "false");
  }
  function renderSettings() {
    const deviceEl = $("#deviceName");
    if (deviceEl) deviceEl.textContent = deviceInfo.model ? (deviceInfo.android && deviceInfo.android !== "-" ? deviceInfo.model + " · Android " + deviceInfo.android : deviceInfo.model) : "Android";
    const verEl = $("#appVersionText");
    if (verEl) verEl.textContent = APP_VERSION;
    const locEl = $("#installedLocation");
    if (locEl) locEl.textContent = "Cube APP " + APP_VERSION + " · Android";
    const s = state.settings || {};
    renderThemeSeg();
    renderSwatches();
    setSegActive("#defaultLoaderChips", "data-loader", s.defaultLoader || "vanilla");
    // 下载
    setSegActive("#downloadSourceSeg", "data-source", s.downloadSource || "official");
    const mt = $("#maxThreadsRange"), mtv = $("#maxThreadsValue");
    if (mt) mt.value = String(s.maxThreads || 16);
    if (mtv) mtv.textContent = String(s.maxThreads || 16);
    const sl = $("#speedLimitInput");
    if (sl && document.activeElement !== sl) sl.value = String(s.speedLimit == null ? 0 : s.speedLimit);
    // 语言
    setSegActive("#langSeg", "data-lang", s.language || "zh-CN");
    setSwitch("#autoGameLang", !!s.autoGameLanguage);
    // 启动与内存
    setSegActive("#memoryModeSeg", "data-mem-mode", s.memoryMode || "auto");
    const range = $("#memoryRange"), memVal = $("#memoryValue");
    if (range) range.value = String(s.memory || 4096);
    if (memVal) memVal.textContent = (s.memory || 4096) + " MB";
    setSwitch("#precheckSwitch", s.precheck !== false);
    setSwitch("#autoRepairSwitch", !!s.autoRepair);
    setSwitch("#fullscreenSwitch", !!s.fullscreen);
    setSwitch("#minimizeSwitch", !!s.minimize);
    const sysMem = $("#sysMemText");
    if (sysMem) {
      const total = navigator.deviceMemory ? Math.round(navigator.deviceMemory * 1024) : 0;
      sysMem.textContent = total ? ("--/" + total + " MB") : "--";
    }
    // Java
    setSegActive("#javaSelectSeg", "data-java-select", s.javaSelect || "auto");
    const envEl = $("#launcherEnvText");
    if (envEl) {
      const env = readLauncherEnv();
      if (env.pkg) envEl.textContent = env.label + "（" + env.pkg + "）";
      else if (deviceInfo.bridge) envEl.textContent = "没有找到本机 Java。";
      else envEl.textContent = "浏览器预览环境，未连接安卓运行器";
    }
    // 主题 / 背景
    setSwitch("#followSystemSwitch", (state.themeMode || "auto") === "auto");
    setSegActive("#bgEffectSeg", "data-bg", s.bgEffect || "none");
    const bo = $("#bgOpacityRange"), bov = $("#bgOpacityValue");
    if (bo) bo.value = String(s.bgOpacity == null ? 100 : s.bgOpacity);
    if (bov) bov.textContent = (s.bgOpacity == null ? 100 : s.bgOpacity) + "%";
    const bv = $("#bgVolumeRange"), bvv = $("#bgVolumeValue");
    if (bv) bv.value = String(s.bgVolume || 0);
    if (bvv) bvv.textContent = (s.bgVolume || 0) + "%";
    setSwitch("#liquidGlassSwitch", !!s.liquidGlass);
    const diag = $("#diagLogSwitch");
    if (diag) diag.setAttribute("aria-checked", s.diagnosticLog ? "true" : "false");
    setSegActive("#updateChannelSeg", "data-channel", s.updateChannel || "release");
    // Cubi 状态
    const ai = s.ai || {};
    const status = $(".cubi-status");
    const sub = $(".cubi-title small");
    if (status && sub) {
      if (ai.endpoint && ai.model) {
        status.innerHTML = "<i></i>在线 · " + escapeHtml(ai.model);
        sub.textContent = "在线模型已连接，问什么都可以";
      } else {
        status.innerHTML = "<i></i>离线知识库";
        sub.textContent = "离线知识库模式，可先配置在线模型";
      }
    }
  }
  function openFeedbackDialog() {
    const body = openModal("建议与反馈",
      '<p class="desc-line" style="margin-bottom:14px">在 GitHub 仓库提交反馈，描述越具体越容易处理。</p>' +
      '<div class="btn-col">' +
      '<a class="btn primary pressable" style="text-decoration:none" href="https://github.com/cn0323/Cube-launcher/issues/new?labels=enhancement" target="_blank" rel="noopener">新功能建议</a>' +
      '<a class="btn ghost pressable" style="text-decoration:none" href="https://github.com/cn0323/Cube-launcher/issues/new?labels=bug" target="_blank" rel="noopener">Bug 反馈</a>' +
      '</div>');
    $$("a.btn", body).forEach((a) => a.addEventListener("click", (e) => { e.preventDefault(); openExternal(a.getAttribute("href")); }));
  }

  /* ---------- 页内标签（全局设置 / 游戏设置 / 联机） ---------- */
  let currentSettingsTab = "general";
  let currentMpTab = "terracotta";
  function setSettingsTab(name) {
    if (name === "feedback" || !name) { if (name === "feedback") openFeedbackDialog(); return; }
    currentSettingsTab = name;
    $$("#settingsTabs .p-tab").forEach((t) => t.classList.toggle("active", t.getAttribute("data-st") === currentSettingsTab));
    $$(".st-panel").forEach((p) => p.classList.toggle("active", p.getAttribute("data-st-panel") === currentSettingsTab));
  }
  function setMpTab(name) {
    currentMpTab = name || "terracotta";
    $$("#mpTabs .p-tab").forEach((t) => t.classList.toggle("active", t.getAttribute("data-mp") === currentMpTab));
    $$(".mp-panel").forEach((p) => p.classList.toggle("active", p.getAttribute("data-mp-panel") === currentMpTab));
  }
  function activateSubTab(kind) {
    if (kind === "settings") setSettingsTab(currentSettingsTab);
    else if (kind === "mp") setMpTab(currentMpTab);
  }

  /* ---------- 游戏设置（桌面端 GameSettingsPageView：实例列表 + 详情九标签） ---------- */
  let gsStep = "list";
  let gsCategory = "all";
  let gsSection = "general";
  let gsSearch = "";
  let gsExportType = "curseforge";
  const GS_CATS = [["all", "全部"], ["mod_loader", "模组加载器"], ["release", "正式版"], ["snapshot", "快照版"], ["april_fools", "愚人节版"], ["ancient", "远古版"], ["local_import", "本地导入"]];
  const GS_SECS = [["general", "通用"], ["launch", "启动与内存"], ["java", "Java"], ["mod_management", "模组"], ["saves", "存档"], ["resource_packs", "资源包"], ["shaders", "光影"], ["backup", "备份"], ["export", "导出"]];
  function gsCatLabel(id) { const f = GS_CATS.find((c) => c[0] === id); return f ? f[1] : "全部"; }
  function gsInstanceSubtitle(v) {
    if (!v) return "";
    return "Minecraft " + v.id + " · " + (v.loader && v.loader !== "vanilla" ? loaderName(v.loader) : typeLabel(v.type));
  }
  function gsInstances() {
    const v = state.selectedVersion;
    if (!v) return [];
    return [{ id: v.id, name: versionDisplay(v), subtitle: gsInstanceSubtitle(v), date: v.releaseTime ? v.releaseTime.slice(0, 10) : "", version: v }];
  }
  function gsMatchesCategory(v, cat) {
    if (!v) return false;
    if (cat === "all") return true;
    if (cat === "local_import") return false;
    if (cat === "mod_loader") return !!(v.loader && v.loader !== "vanilla");
    if (cat === "release") return v.type === "release";
    if (cat === "snapshot") return v.type === "snapshot" && !isAprilFools(v.id);
    if (cat === "april_fools") return isAprilFools(v.id);
    if (cat === "ancient") return v.type === "old_beta" || v.type === "old_alpha";
    return true;
  }
  function renderGameSettings() {
    const view = $("#view-gamesettings");
    if (!view) return;
    const v = state.selectedVersion;
    if (gsStep === "detail" && !v) gsStep = "list";
    $$("#gsCats .p-tab").forEach((t) => t.classList.toggle("active", t.getAttribute("data-gs-cat") === gsCategory));
    $$("#gsSecs .p-tab").forEach((t) => t.classList.toggle("active", t.getAttribute("data-gs-sec") === gsSection));
    const cats = $("#gsCats"), secs = $("#gsSecs");
    if (cats) cats.classList.toggle("hidden", gsStep !== "list");
    if (secs) secs.classList.toggle("hidden", gsStep !== "detail");
    const dirBtn = $("#gsSwitchDir");
    if (dirBtn) dirBtn.classList.toggle("hidden", gsStep !== "list");
    const listFrame = $("#gsListFrame"), detailFrame = $("#gsDetailFrame");
    if (listFrame) listFrame.classList.toggle("hidden", gsStep !== "list");
    if (detailFrame) detailFrame.classList.toggle("hidden", gsStep !== "detail");
    $$(".gs-panel").forEach((p) => p.classList.toggle("active", p.getAttribute("data-gs-sec-panel") === gsSection));

    if (gsStep === "list") {
      const title = $("#gsListTitle");
      if (title) title.textContent = gsCatLabel(gsCategory);
      const box = $("#gsInstanceList");
      if (!box) return;
      const q = gsSearch.trim().toLowerCase();
      const items = gsInstances().filter((it) => gsMatchesCategory(it.version, gsCategory) && (!q || it.name.toLowerCase().indexOf(q) !== -1 || it.version.id.toLowerCase().indexOf(q) !== -1));
      if (!items.length) {
        const msg = (state.selectedVersion && gsSearch.trim()) ? "没有找到匹配的游戏。" : (gsCategory === "local_import" ? "还没有已下载的游戏。" : "还没有已下载的游戏。");
        box.innerHTML = '<div class="empty-state"><b>' + msg + '</b></div>';
        return;
      }
      box.innerHTML = items.map((it) => {
        return '<div class="row-item gs-row" data-gs-open="' + escapeHtml(it.id) + '">' +
          '<div class="row-ico ' + typeClass(it.version.type) + '">' + escapeHtml(String(it.version.id).slice(0, 1).toUpperCase()) + '</div>' +
          '<div class="row-main"><b>' + escapeHtml(it.name) + '</b><small>' + escapeHtml(it.subtitle) + '</small></div>' +
          '<div class="row-side gs-row-actions">' +
            '<button class="mini-btn pressable" data-gs-home="1" title="返回主页并选择此版本"><svg viewBox="0 0 24 24" width="14" height="14"><path d="M12 4v10.2M8.2 10.6 12 14.4l3.8-3.8" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"/></svg></button>' +
            '<button class="mini-btn pressable" data-mobile-folder="游戏目录" title="打开文件夹位置"><svg viewBox="0 0 24 24" width="14" height="14"><path d="M3.8 7.2a1.8 1.8 0 0 1 1.8-1.8h4l2 2h6.8a1.8 1.8 0 0 1 1.8 1.8v7.6a1.8 1.8 0 0 1-1.8 1.8H5.6a1.8 1.8 0 0 1-1.8-1.8Z" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round"/></svg></button>' +
            '<button class="mini-btn danger pressable" data-gs-delete="1" title="删除版本"><svg viewBox="0 0 24 24" width="14" height="14"><path d="M5 7h14M9.5 7V5.2h5V7M7 7l.8 12.2h8.4L17 7M10 10.5v5.5M14 10.5v5.5" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"/></svg></button>' +
          '</div></div>';
      }).join("");
      return;
    }

    // 详情步骤
    const meta = v && state.gameMeta ? (state.gameMeta[v.id] || {}) : {};
    const frameTitle = $("#gsFrameTitle");
    if (frameTitle) frameTitle.textContent = versionDisplay(v);
    const nameEl = $("#gsVersionName");
    if (nameEl) nameEl.textContent = versionDisplay(v);
    const subEl = $("#gsVersionSub");
    if (subEl) subEl.textContent = gsInstanceSubtitle(v);
    const descEl = $("#gsDesc");
    if (descEl && document.activeElement !== descEl) descEl.value = meta.desc || "";
    const createdEl = $("#gsCreated");
    if (createdEl) {
      const ts = Number(meta.created) || Date.parse((v && v.releaseTime) || "") || Date.now();
      const d = new Date(ts);
      const pad = (n) => String(n).padStart(2, "0");
      createdEl.textContent = d.getFullYear() + "-" + pad(d.getMonth() + 1) + "-" + pad(d.getDate()) + " " + pad(d.getHours()) + ":" + pad(d.getMinutes());
    }
    const s = state.settings || {};
    const mem = Number(s.memory) || 4096;
    const gsMemVal = $("#gsMemoryValue");
    if (gsMemVal) gsMemVal.textContent = mem + " MB";
    const gsMemRange = $("#gsMemoryRange");
    if (gsMemRange && document.activeElement !== gsMemRange) gsMemRange.value = String(mem);
    setSwitch("#gsPrecheck", s.precheck !== false);
    setSwitch("#gsAutoRepair", !!s.autoRepair);
    setSwitch("#gsFullscreen", !!s.fullscreen);
    setSwitch("#gsMinimize", !!s.minimize);
    setSwitch("#gsAutoJoin", !!s.autoJoin);
    const jvm = $("#gsJvmArgs");
    if (jvm && document.activeElement !== jvm) jvm.value = (s.jvmArgs || "");
    const ga = $("#gsGameArgs");
    if (ga && document.activeElement !== ga) ga.value = (s.gameArgs || "");
    const javaMajor = v ? guessJava(v.id) : null;
    const need = $("#gsJavaNeed");
    if (need) need.textContent = v ? ("Java " + javaMajor) : "—";
    const hint = $("#gsJavaHint");
    if (hint) hint.textContent = v ? ("《" + v.id + "》需要 Java " + javaMajor + " 或更高。") : "选择版本后显示该版本要求的 Java 大版本。";
    const env = readLauncherEnv();
    const gsJavaEnv = $("#gsJavaEnv");
    if (gsJavaEnv) {
      if (env.pkg) gsJavaEnv.textContent = env.label + "（" + env.pkg + "）";
      else if (deviceInfo.bridge) gsJavaEnv.textContent = "没有找到本机 Java。";
      else gsJavaEnv.textContent = "浏览器预览环境，未连接安卓运行器";
    }
    setSegActive("#gsJavaMode", "data-java-mode", s.javaSelect || "auto");
    setSegActive("#gsExportType", "data-export-type", gsExportType);
  }
  function openGsDetail() {
    if (!state.selectedVersion) { toast("还没有已下载的游戏，先到游戏下载选择版本"); return; }
    gsStep = "detail"; gsSection = "general";
    renderGameSettings();
  }
  function backGsList() { gsStep = "list"; renderGameSettings(); }

  /* ============================================================
   * 启动游戏：加载动画 + 启动前检查 + 唤起运行器
   * ============================================================ */
  let launchRunning = false;
  let launchCancelToken = 0;

  function openLaunchOverlay() {
    const ov = $("#launchOverlay");
    if (!ov) return;
    ov.classList.add("open");
    ov.setAttribute("aria-hidden", "false");
  }
  function closeLaunchOverlay() {
    if (launchRunning) { launchCancelToken += 1; launchRunning = false; }
    const btn = $("#launchBtn");
    if (btn) btn.classList.remove("busy");
    const ov = $("#launchOverlay");
    if (!ov) return;
    ov.classList.remove("open");
    ov.setAttribute("aria-hidden", "true");
  }
  function launchReset(face) {
    $("#loMark").classList.remove("hidden");
    $("#loFaceWrap").classList.add("hidden");
    const faceImg = $("#loFace");
    if (faceImg && face) faceImg.src = face;
    $("#loTitle").classList.remove("hidden");
    $("#loTitle").textContent = "正在初始化...";
    $("#loSub").classList.remove("hidden");
    $("#loSub").textContent = "正在准备启动环境";
    const steps = $("#loSteps");
    steps.classList.add("hidden");
    steps.innerHTML = "";
    const res = $("#loResult");
    res.className = "lo-result";
    res.innerHTML = "";
    const inner = $("#launchOverlay .lo-inner");
    if (inner) inner.scrollTop = 0;
  }
  function renderLaunchSteps(steps, currentIdx) {
    const box = $("#loSteps");
    if (!box) return;
    box.innerHTML = steps.map((s, i) => {
      const cls = s.state === "done" ? " done" : s.state === "fail" ? " fail" : (i === currentIdx ? " active" : "");
      const ico = s.state === "done" ? "✓" : s.state === "fail" ? "!" : "";
      return '<div class="lo-step' + cls + '"><span class="st-ico">' + ico + '</span><div class="st-main"><b>' + escapeHtml(s.title) + '</b><small>' + escapeHtml(s.detail || "") + '</small></div></div>';
    }).join("");
  }
  function showLaunchResult(kind, iconName, title, desc, summary, actions) {
    $("#loMark").classList.add("hidden");
    $("#loFaceWrap").classList.add("hidden");
    $("#loTitle").classList.add("hidden");
    $("#loSub").classList.add("hidden");
    $("#loSteps").classList.add("hidden");
    const icons = {
      check: '<svg viewBox="0 0 24 24" width="26" height="26"><path d="m5 12.5 4.5 4.5L19 7.5" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>',
      warn: '<svg viewBox="0 0 24 24" width="26" height="26"><path d="M12 4 3.6 19h16.8L12 4Z" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linejoin="round"/><path d="M12 9.5v4.5M12 16.4v.4" stroke="currentColor" stroke-width="2" stroke-linecap="round"/></svg>',
      err: '<svg viewBox="0 0 24 24" width="26" height="26"><path d="m6 6 12 12M18 6 6 18" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"/></svg>'
    };
    const box = $("#loResult");
    box.className = "lo-result show " + kind;
    box.innerHTML = '<div class="res-icon">' + (icons[iconName] || icons.warn) + '</div>' +
      '<h3>' + escapeHtml(title) + '</h3><p>' + escapeHtml(desc) + '</p>' +
      (summary ? '<div class="res-summary">' + escapeHtml(summary) + '</div>' : '') +
      '<div class="res-actions"></div>';
    const wrap = box.querySelector(".res-actions");
    (actions || []).forEach((a) => {
      const b = document.createElement("button");
      b.className = "btn " + (a.cls || "ghost") + " pressable";
      b.textContent = a.label;
      b.addEventListener("click", a.action);
      wrap.appendChild(b);
    });
    const inner = $("#launchOverlay .lo-inner");
    if (inner) inner.scrollTop = 0;
  }

  async function validateAccountForLaunch(acc, onProgress) {
    if (acc.type === "microsoft") {
      if (!acc.expiresAt || acc.expiresAt < Date.now() + 60000) {
        onProgress("正版令牌即将过期，正在自动续期…");
        await wait(40);
        return await refreshMicrosoft(acc);
      }
      onProgress("正在校验微软正版会话…");
      await wait(40);
      const r = await httpJson("GET", "https://api.minecraftservices.com/minecraft/profile", null, { "Authorization": "Bearer " + acc.accessToken, "Accept": "application/json" }, 15000);
      if (r.status === 401 || r.status === 403) {
        onProgress("令牌已失效，正在自动续期…");
        await wait(40);
        return await refreshMicrosoft(acc);
      }
      if (r.status === 0) return acc;
      if (!r.ok) throw new Error("正版会话校验失败（HTTP " + r.status + "）");
      return acc;
    }
    if (acc.type === "yggdrasil") {
      onProgress("正在向 " + hostOf(acc.server) + " 校验外置令牌…");
      await wait(40);
      const val = await httpJson("POST", acc.server + "/authserver/validate", JSON.stringify({ accessToken: acc.accessToken, clientToken: acc.clientToken }), jsonHeaders(), 15000);
      if (val.ok) return acc;
      if (val.status === 403) {
        onProgress("外置令牌已失效，正在续期…");
        await wait(40);
        return await refreshYggdrasil(acc);
      }
      if (val.status === 0) return acc;
      throw new Error("外置认证服务器校验失败（HTTP " + val.status + "）");
    }
    if (!acc.uuid) { acc.uuid = offlineUuid(acc.name); saveState(); }
    onProgress("离线账户无需联网校验");
    return acc;
  }
  async function fetchVersionInfo(v) {
    if (!v) return { javaMajor: 8, json: null };
    let major = guessJava(v.id);
    if (v.url) {
      const r = await httpJson("GET", v.url, null, null, 12000);
      if (r.ok && r.data) {
        const d = r.data;
        if (d.javaVersion && d.javaVersion.majorVersion) major = Number(d.javaVersion.majorVersion) || major;
        return { javaMajor: major, json: d };
      }
    }
    return { javaMajor: major, json: null };
  }
  function buildLaunchSummary(ctx) {
    const acc = ctx.account;
    const v = ctx.version;
    const now = new Date();
    const pad = (n) => String(n).padStart(2, "0");
    const lines = [
      "=== Cube APP 启动摘要 ===",
      "时间：" + now.getFullYear() + "-" + pad(now.getMonth() + 1) + "-" + pad(now.getDate()) + " " + pad(now.getHours()) + ":" + pad(now.getMinutes()) + ":" + pad(now.getSeconds()),
      "账户：" + acc.name + "（" + accountTypeLabel(acc) + "）",
      "UUID：" + (acc.uuid || offlineUuid(acc.name)),
      "版本：" + v.id + "（" + typeLabel(v.type) + "）",
      "加载器：" + loaderName(v.loader || "vanilla") + (v.loaderVersion ? " " + v.loaderVersion : ""),
      "Java：" + ctx.javaMajor,
      "内存：" + ((state.settings && state.settings.memory) || 4096) + " MB"
    ];
    if (acc.type === "microsoft") lines.push("正版会话：已校验" + (acc.expiresAt ? "（有效期至 " + pad(new Date(acc.expiresAt).getHours()) + ":" + pad(new Date(acc.expiresAt).getMinutes()) + "）" : ""));
    if (acc.type === "yggdrasil") lines.push("认证服务器：" + acc.server);
    if (ctx.launcherPkg) lines.push("运行器：" + ctx.launcherLabel + "（" + ctx.launcherPkg + "）");
    else lines.push("运行器：未检测到");
    lines.push("提示：账户令牌不会写入摘要；请在运行器中添加同一账户并选择该版本进入游戏。");
    return lines.join("\n");
  }
  function openInstalledLauncherBridge() {
    if (!Bridge || !Bridge.openInstalledLauncher) return "";
    try { return String(Bridge.openInstalledLauncher() || ""); } catch (e) { return ""; }
  }

  async function launchGame() {
    if (launchRunning) return;
    const account = selectedAccount();
    if (!state.selectedVersion) { toast("先选择一个版本"); openVersionPicker(); return; }
    if (!account) { toast("先添加一个账户"); switchTab("accounts"); return; }
    const token = ++launchCancelToken;
    launchRunning = true;
    const btn = $("#launchBtn");
    if (btn) btn.classList.add("busy");
    launchReset(account.face || faceForOffline(account.name));
    openLaunchOverlay();
    let result = null;
    try {
      await wait(950);
      if (token !== launchCancelToken) return;

      $("#loMark").classList.add("hidden");
      $("#loFaceWrap").classList.remove("hidden");
      $("#loTitle").textContent = "正在检查启动环境";
      $("#loSub").textContent = "账户 · 版本 · Java 运行器";
      const steps = [
        { key: "account", title: "校验账户会话", detail: "", state: "" },
        { key: "version", title: "读取版本信息", detail: "", state: "" },
        { key: "java", title: "检测 Java 运行环境", detail: "", state: "" },
        { key: "summary", title: "生成启动摘要", detail: "", state: "" }
      ];
      const stepsEl = $("#loSteps");
      stepsEl.classList.remove("hidden");
      renderLaunchSteps(steps, 0);
      const ctx = { account: account, version: state.selectedVersion, javaMajor: 8, launcherPkg: "", launcherLabel: "Java 运行器", summary: "" };
      const precheck = !state.settings || state.settings.precheck !== false;

      // 步骤 1：账户
      if (precheck) {
        let active = account;
        try {
          active = await validateAccountForLaunch(account, (txt) => { steps[0].detail = txt; renderLaunchSteps(steps, 0); });
        } catch (e) {
          // 网络类错误在离线时降级为本地校验
          if (e && e.message && /网络|network|无法连接|Failed/i.test(e.message) && account.accessToken) {
            active = account;
          } else { throw e; }
        }
        if (token !== launchCancelToken) return;
        ctx.account = active;
        steps[0].state = "done";
        steps[0].detail = accountTypeLabel(active) + " · " + active.name + " · " + shortUuid(active.uuid || offlineUuid(active.name));
      } else {
        ctx.account = account;
        steps[0].state = "done";
        steps[0].detail = "已跳过（设置中关闭了启动前检查）";
      }
      renderLaunchSteps(steps, 1);
      await wait(240);
      if (token !== launchCancelToken) return;

      // 步骤 2：版本
      if (precheck) {
        steps[1].detail = "正在读取 " + ctx.version.id + " 的版本 JSON…";
        renderLaunchSteps(steps, 1);
        const vinfo = await fetchVersionInfo(ctx.version);
        if (token !== launchCancelToken) return;
        ctx.javaMajor = vinfo.javaMajor || guessJava(ctx.version.id);
        steps[1].state = "done";
        steps[1].detail = ctx.version.id + " · Java " + ctx.javaMajor + " · " + loaderName(ctx.version.loader || "vanilla") + (ctx.version.loaderVersion ? " " + ctx.version.loaderVersion : "") + (vinfo.json ? "" : "（离线信息）");
      } else {
        ctx.javaMajor = guessJava(ctx.version.id);
        steps[1].state = "done";
        steps[1].detail = ctx.version.id + " · 已跳过校验";
      }
      renderLaunchSteps(steps, 2);
      await wait(220);
      if (token !== launchCancelToken) return;

      // 步骤 3：Java 运行器
      const env = readLauncherEnv();
      ctx.launcherPkg = env.pkg;
      ctx.launcherLabel = env.label;
      steps[2].state = "done";
      steps[2].detail = env.pkg
        ? "已检测到 " + env.label + "（" + env.pkg + "）"
        : (deviceInfo.bridge ? "未检测到 PojavLauncher / FCL / Zalith Launcher" : "浏览器预览环境，未连接安卓运行器");
      renderLaunchSteps(steps, 3);
      await wait(220);
      if (token !== launchCancelToken) return;

      // 步骤 4：启动摘要
      ctx.summary = buildLaunchSummary(ctx);
      steps[3].state = "done";
      steps[3].detail = "已生成启动摘要，登录令牌不会写入";
      renderLaunchSteps(steps, 4);
      await wait(520);
      if (token !== launchCancelToken) return;

      const summary = ctx.summary;
      const versionText = versionDisplay(ctx.version);
      if (env.pkg) {
        const opened = openInstalledLauncherBridge();
        if (opened) {
          result = {
            kind: "ok", icon: "check", title: "已请求启动 " + env.label,
            desc: "受 Android 沙箱限制，Cube APP 无法把登录令牌与版本文件直接注入第三方运行器。请在 " + env.label + " 中添加同一账户「" + ctx.account.name + "」，选择版本 " + versionText + " 并进入游戏。账户会话与启动摘要已为你准备好。",
            summary: summary,
            actions: [
              { label: "再次打开 " + env.label, cls: "primary", action: () => { const p = openInstalledLauncherBridge(); toast(p ? "已请求打开 " + env.label : "无法唤起 " + env.label); } },
              { label: "复制启动摘要", cls: "ghost", action: () => copyText(summary, "启动摘要已复制") },
              { label: "关闭", cls: "ghost", action: closeLaunchOverlay }
            ]
          };
        } else {
          result = {
            kind: "err", icon: "err", title: "无法唤起 " + env.label,
            desc: "已检测到 " + env.label + "，但系统没有响应启动请求。请确认运行器未被禁用，或在桌面手动打开它并添加同一账户「" + ctx.account.name + "」。",
            summary: summary,
            actions: [
              { label: "重试", cls: "primary", action: () => { closeLaunchOverlay(); setTimeout(launchGame, 260); } },
              { label: "复制启动摘要", cls: "ghost", action: () => copyText(summary, "启动摘要已复制") },
              { label: "关闭", cls: "ghost", action: closeLaunchOverlay }
            ]
          };
        }
      } else {
        result = {
          kind: "warn", icon: "warn", title: "未检测到 Java 版运行环境",
          desc: "账户与版本已经校验完成。安卓上运行 Minecraft Java 版需要安装自带 Java 运行时的启动器（如 PojavLauncher 或 Fold Craft Launcher）。安装完成后回到这里再点「启动游戏」，Cube APP 会自动唤起它；在电脑上可以直接使用 Cube Launcher 1.3.8 启动游玩。",
          summary: summary,
          actions: [
            { label: "下载 PojavLauncher", cls: "primary", action: () => openExternal(POJAV_URL) },
            { label: "下载 Fold Craft Launcher", cls: "ghost", action: () => openExternal(FCL_URL) },
            { label: "复制启动摘要", cls: "ghost", action: () => copyText(summary, "启动摘要已复制") },
            { label: "关闭", cls: "ghost", action: closeLaunchOverlay }
          ]
        };
      }
    } catch (err) {
      if (token !== launchCancelToken) return;
      const msg = (err && err.message) || "启动检查未通过";
      const stepsEl = $("#loSteps");
      const failStep = stepsEl ? stepsEl.querySelector(".lo-step.active") : null;
      if (failStep) {
        failStep.classList.remove("active");
        failStep.classList.add("fail");
        const ico = failStep.querySelector(".st-ico");
        if (ico) ico.textContent = "!";
        const detail = failStep.querySelector("small");
        if (detail) detail.textContent = msg;
      }
      await wait(200);
      result = {
        kind: "err", icon: "err", title: "启动检查未通过", desc: msg, summary: "",
        actions: [
          { label: "重试", cls: "primary", action: () => { closeLaunchOverlay(); setTimeout(launchGame, 260); } },
          { label: "前往账户", cls: "ghost", action: () => { closeLaunchOverlay(); switchTab("accounts"); } },
          { label: "关闭", cls: "ghost", action: closeLaunchOverlay }
        ]
      };
    } finally {
      if (token === launchCancelToken) {
        launchRunning = false;
        if (btn) btn.classList.remove("busy");
        if (result) showLaunchResult(result.kind, result.icon, result.title, result.desc, result.summary, result.actions);
      }
    }
  }

  /* ============================================================
   * 搜索面板
   * ============================================================ */
  const PALETTE_ICONS = {
    home: '<svg viewBox="0 0 24 24" width="16" height="16"><path d="M4 10.8 12 4l8 6.8V20h-5.6v-5.4h-4.8V20H4v-9.2Z" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/></svg>',
    versions: '<svg viewBox="0 0 24 24" width="16" height="16"><path d="M12 3.4 4.2 7.5v9L12 20.6l7.8-4.1v-9L12 3.4Z" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/><path d="M4.5 7.7 12 11.7l7.5-4M12 11.7v8.6" fill="none" stroke="currentColor" stroke-width="1.8"/></svg>',
    resources: '<svg viewBox="0 0 24 24" width="16" height="16"><rect x="4" y="4" width="6.6" height="6.6" rx="1.8" fill="none" stroke="currentColor" stroke-width="1.8"/><rect x="13.4" y="4" width="6.6" height="6.6" rx="1.8" fill="none" stroke="currentColor" stroke-width="1.8"/><rect x="4" y="13.4" width="6.6" height="6.6" rx="1.8" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="M16.7 13.4v6.6M13.4 16.7h6.6" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg>',
    servers: '<svg viewBox="0 0 24 24" width="16" height="16"><path d="M4.4 9.4a11 11 0 0 1 15.2 0M7.4 12.6a6.8 6.8 0 0 1 9.2 0" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/><circle cx="12" cy="17" r="1.7" fill="currentColor"/></svg>',
    accounts: '<svg viewBox="0 0 24 24" width="16" height="16"><circle cx="12" cy="8.2" r="3.6" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="M5 19.6c.8-3.3 3.6-5.2 7-5.2s6.2 1.9 7 5.2" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg>',
    cubi: '<svg viewBox="0 0 24 24" width="16" height="16"><path d="M5 5.4h14a1.6 1.6 0 0 1 1.6 1.6v8.4a1.6 1.6 0 0 1-1.6 1.6h-6.8L7.6 20v-3H5a1.6 1.6 0 0 1-1.6-1.6V7A1.6 1.6 0 0 1 5 5.4Z" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/></svg>',
    settings: '<svg viewBox="0 0 24 24" width="16" height="16"><circle cx="12" cy="12" r="3.1" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="M12 2.9v2.3M12 18.8v2.3M2.9 12h2.3M18.8 12h2.3M5.6 5.6l1.6 1.6M16.8 16.8l1.6 1.6M18.4 5.6l-1.6 1.6M7.2 16.8l-1.6 1.6" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg>',
    play: '<svg viewBox="0 0 24 24" width="16" height="16"><path d="M7.5 5.2v13.6L19 12 7.5 5.2Z" fill="currentColor"/></svg>'
  };
  function openPalette() {
    const body = openModal("搜索",
      '<div class="search-modal-input"><svg viewBox="0 0 24 24" width="17" height="17"><circle cx="11" cy="11" r="6.5" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="m16 16 4 4" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg><input id="paletteInput" placeholder="搜索页面、版本、Mod、服务器，或直接输入指令" autocomplete="off" /></div>' +
      '<div class="palette-list" id="paletteList"></div>');
    const input = $("#paletteInput", body);
    const listEl = $("#paletteList", body);
    const baseItems = () => ([
      { title: "前往 主页", sub: "启动游戏、版本胶囊与账户头像", icon: "home", keys: "home zhuye 首页 启动", run: () => switchTab("home") },
      { title: "启动游戏", sub: "初始化加载动画 + 账户、版本与运行环境检查", icon: "play", keys: "launch start 启动游戏 开始", run: () => launchGame() },
      { title: "前往 版本", sub: "Minecraft 官方版本清单、加载器与下载", icon: "versions", keys: "versions 版本 下载 minecraft", run: () => switchTab("versions") },
      { title: "前往 资源", sub: "Modrinth 模组、整合包、材质包、光影、数据包", icon: "resources", keys: "resources mod modrinth 资源 模组 光影 材质", run: () => switchTab("resources") },
      { title: "前往 联机", sub: "保存服务器并查询在线状态", icon: "servers", keys: "servers 联机 服务器 多人", run: () => switchTab("servers") },
      { title: "前往 账户", sub: "微软正版、第三方外置登录与离线账户", icon: "accounts", keys: "accounts 账户 账号 登录 正版 外置", run: () => switchTab("accounts") },
      { title: "登录微软正版账户", sub: "OAuth 2.0 登录并校验 Java 版所有权", icon: "accounts", keys: "microsoft 微软 正版 登录 xbox", run: () => { switchTab("accounts"); setTimeout(() => startMicrosoftLogin(false), 140); } },
      { title: "添加第三方外置登录", sub: "authlib-injector / Yggdrasil · 如 LittleSkin", icon: "accounts", keys: "yggdrasil 外置 littleskin 第三方 皮肤站", run: () => { switchTab("accounts"); setTimeout(openYggModal, 140); } },
      { title: "前往 Cubi", sub: "离线知识对话，问 Java、Mod 排错与登录问题", icon: "cubi", keys: "cubi ai 助手 对话 聊天", run: () => switchTab("cubi") },
      { title: "前往 设置", sub: "外观、默认加载器、内存、运行环境与关于", icon: "settings", keys: "settings 设置 主题 加载器 内存 java", run: () => switchTab("settings") }
    ]);
    let current = [];
    let activeIndex = 0;
    const paint = () => {
      const q = String(input.value || "").trim().toLowerCase();
      const items = [];
      baseItems().forEach((it) => {
        if (!q || (it.title + " " + it.sub + " " + it.keys).toLowerCase().indexOf(q) !== -1) items.push(it);
      });
      if (q) {
        if (versionsAll.length) {
          const matched = versionsAll.filter((v) => v.id.toLowerCase().indexOf(q) !== -1).slice(0, 5);
          matched.forEach((v) => items.push({ title: "选择版本 " + v.id, sub: typeLabel(v.type) + " · " + (v.releaseTime ? v.releaseTime.slice(0, 10) : ""), icon: "versions", run: async () => { await selectVersion(v); toast("已选择版本：" + versionDisplay(state.selectedVersion)); } }));
        }
        items.push({ title: "在资源中心搜索「" + q + "」", sub: "Modrinth · 模组 / 整合包 / 材质包 / 光影 / 数据包", icon: "resources", run: () => { switchTab("resources"); const inp = $("#resourceSearch"); if (inp) inp.value = q; resourceQuery = q; loadResources(); } });
        items.push({ title: "问 Cubi：「" + q + "」", sub: "离线知识对话", icon: "cubi", run: () => { switchTab("cubi"); const ci = $("#chatInput"); if (ci) ci.value = q; sendChat(); } });
      }
      current = items.slice(0, 14);
      if (activeIndex >= current.length) activeIndex = 0;
      listEl.innerHTML = current.length
        ? current.map((it, i) => '<button class="palette-item pressable' + (i === activeIndex ? " active" : "") + '" data-palette-idx="' + i + '"><span class="pi-ico">' + (PALETTE_ICONS[it.icon] || "") + '</span><span style="flex:1;min-width:0"><b>' + escapeHtml(it.title) + '</b><small>' + escapeHtml(it.sub) + '</small></span></button>').join("")
        : '<div class="empty-state"><b>没有找到相关内容</b>换个关键词，或直接前往版本、资源页搜索。</div>';
    };
    const runItem = (idx) => {
      const it = current[idx];
      if (!it) return;
      closeTopOverlay();
      setTimeout(() => { try { it.run(); } catch (e) { /* ignore */ } }, 40);
    };
    paint();
    input.addEventListener("input", () => { activeIndex = 0; paint(); });
    input.addEventListener("keydown", (e) => {
      if (e.key === "ArrowDown") { e.preventDefault(); activeIndex = Math.min(current.length - 1, activeIndex + 1); paint(); }
      else if (e.key === "ArrowUp") { e.preventDefault(); activeIndex = Math.max(0, activeIndex - 1); paint(); }
      else if (e.key === "Enter") { e.preventDefault(); runItem(activeIndex); }
    });
    listEl.addEventListener("click", (e) => {
      const btn = e.target.closest("[data-palette-idx]");
      if (!btn) return;
      runItem(parseInt(btn.getAttribute("data-palette-idx"), 10));
    });
    setTimeout(() => { try { input.focus(); } catch (e) { /* ignore */ } }, 330);
  }

  /* ============================================================
   * 事件绑定
   * ============================================================ */
  function bindEvents() {
    const on = (sel, ev, fn) => { const el = $(sel); if (el) el.addEventListener(ev, fn); };
    const toggleSwitch = (id, key, after) => {
      const el = $(id);
      if (!el) return;
      el.addEventListener("click", () => {
        const next = el.getAttribute("aria-checked") !== "true";
        state.settings[key] = next;
        saveState();
        el.setAttribute("aria-checked", next ? "true" : "false");
        if (after) after(next);
        renderSettings();
        renderGameSettings();
      });
    };

    // 导航（顶部悬浮任务栏，由桌面端左侧 Dock 横移而来）
    $$(".nav-btn").forEach((btn) => btn.addEventListener("click", () => switchTab(btn.getAttribute("data-tab"))));

    // 首页
    on("#verPill", "click", openVersionPicker);
    on("#launchBtn", "click", launchGame);
    on("#homeAccountBtn", "click", () => switchTab("accounts"));
    on("#accountQuick", "click", () => switchTab("accounts"));
    on("#homeLoaderBtn", "click", openLoaderPicker);
    on("#topThemeBtn", "click", () => {
      state.themeMode = resolvedTheme() === "dark" ? "light" : "dark";
      saveState();
      applyTheme();
      toast(state.themeMode === "dark" ? "已切换为深色主题" : "已切换为浅色主题");
    });
    on("#homeLocalCard", "click", () => {
      if (state.selectedVersion) { gsStep = "detail"; gsSection = "general"; switchTab("gamesettings"); renderGameSettings(); }
      else { switchTab("versions"); toast("先去「游戏下载」挑一个版本"); }
    });
    on("#mercyBell", "click", tapMercy);

    // 账户
    on("#openAddAccount", "click", openAddAccount);
    on("#accountChips", "click", (e) => {
      const btn = e.target.closest("[data-acc-select]");
      if (btn) selectAccount(btn.getAttribute("data-acc-select"));
    });
    on("#accountDetails", "click", (e) => {
      const selectBtn = e.target.closest("[data-acc-select]");
      if (selectBtn) { selectAccount(selectBtn.getAttribute("data-acc-select")); return; }
      const refreshBtn = e.target.closest("[data-acc-refresh]");
      if (refreshBtn) { refreshAccount(refreshBtn.getAttribute("data-acc-refresh")); return; }
      const deleteBtn = e.target.closest("[data-acc-delete]");
      if (deleteBtn) { confirmDeleteAccount(deleteBtn.getAttribute("data-acc-delete")); return; }
      const copyBtn = e.target.closest("[data-acc-copy]");
      if (copyBtn) { const txt = copyBtn.getAttribute("data-acc-copy"); if (txt) copyText(txt, "UUID 已复制"); }
    });

    // 游戏下载
    on("#versionSearch", "input", (e) => { versionQuery = e.target.value || ""; renderVersions(); });
    on("#versionFilters", "click", (e) => {
      const tab = e.target.closest(".p-tab");
      if (!tab) return;
      versionFilter = tab.getAttribute("data-filter");
      $$("#versionFilters .p-tab").forEach((c) => c.classList.toggle("active", c === tab));
      renderVersions();
      if (versionFilter === "local_import") {
        const t = $("#versionFrameTitle"); if (t) t.textContent = "本地导入";
      }
    });
    on("#versionRefresh", "click", () => { loadVersions(true); toast("正在刷新版本列表"); });
    on("#versionList", "click", (e) => {
      const item = e.target.closest("[data-version-id]");
      if (!item) return;
      const version = findVersionById(item.getAttribute("data-version-id"));
      if (version) openVersionDetail(version, () => { renderVersions(); renderGameSettings(); });
    });
    on("#liPick", "click", () => { const f = $("#liFile"); if (f) f.click(); });
    on("#liFile", "change", (e) => {
      const f = e.target.files && e.target.files[0];
      const nameEl = $("#liFileName");
      if (!f) { if (nameEl) nameEl.textContent = "尚未选择文件"; return; }
      if (nameEl) nameEl.textContent = f.name;
      toast("已选择 " + f.name + "，手机端请在运行器中导入整合包");
      e.target.value = "";
    });

    // 游戏设置：列表步骤
    on("#gsCats", "click", (e) => {
      const tab = e.target.closest(".p-tab");
      if (!tab) return;
      gsCategory = tab.getAttribute("data-gs-cat");
      renderGameSettings();
    });
    on("#gsSecs", "click", (e) => {
      const tab = e.target.closest(".p-tab");
      if (!tab) return;
      gsSection = tab.getAttribute("data-gs-sec");
      renderGameSettings();
    });
    on("#gsSearch", "input", (e) => { gsSearch = e.target.value || ""; renderGameSettings(); });
    on("#gsSwitchDir", "click", () => toast("当前目录由 Android 运行器管理：/storage/emulated/0/CubeAPP"));
    on("#gsInstanceList", "click", (e) => {
      const home = e.target.closest("[data-gs-home]");
      if (home) { e.stopPropagation(); state.selectedAccountId = state.selectedAccountId; switchTab("home"); return; }
      const del = e.target.closest("[data-gs-delete]");
      if (del) { e.stopPropagation(); confirmGsDelete(); return; }
      const folder = e.target.closest("[data-mobile-folder]");
      if (folder) { e.stopPropagation(); toast("安卓端游戏目录由 PojavLauncher / FCL 等运行器管理，请在运行器内打开"); return; }
      const row = e.target.closest("[data-gs-open]");
      if (row) openGsDetail();
    });
    on("#gsBack", "click", backGsList);
    on("#gsSaveDesc", "click", () => {
      const v = state.selectedVersion;
      if (!v) { toast("先选择一个游戏"); return; }
      state.gameMeta = state.gameMeta || {};
      state.gameMeta[v.id] = Object.assign({ created: Date.now() }, state.gameMeta[v.id] || {}, { desc: String(($("#gsDesc") || {}).value || "").slice(0, 300) });
      saveState();
      toast("游戏设置已保存");
    });
    on("#gsMemoryRange", "input", (e) => {
      state.settings.memory = parseInt(e.target.value, 10) || 4096;
      saveState(); renderSettings(); renderGameSettings();
    });
    toggleSwitch("#gsPrecheck", "precheck");
    toggleSwitch("#gsAutoRepair", "autoRepair");
    toggleSwitch("#gsFullscreen", "fullscreen");
    toggleSwitch("#gsMinimize", "minimize");
    toggleSwitch("#gsAutoJoin", "autoJoin");
    on("#gsSaveLaunch", "click", () => {
      state.settings.jvmArgs = String(($("#gsJvmArgs") || {}).value || "").slice(0, 400);
      state.settings.gameArgs = String(($("#gsGameArgs") || {}).value || "").slice(0, 400);
      saveState();
      toast("游戏设置已保存");
    });
    on("#gsJavaMode", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      state.settings.javaSelect = b.getAttribute("data-java-mode");
      saveState(); renderSettings(); renderGameSettings();
    });
    on("#gsDeleteGame", "click", confirmGsDelete);
    on("#gsExportType", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      gsExportType = b.getAttribute("data-export-type");
      renderGameSettings();
    });
    $$("[data-gs-export]").forEach((sw) => sw.addEventListener("click", () => {
      const next = sw.getAttribute("aria-checked") !== "true";
      sw.setAttribute("aria-checked", next ? "true" : "false");
    }));
    on("#gsExportBtn", "click", exportGsModpack);

    // 资源中心
    on("#resourceSearch", "input", (e) => {
      resourceQuery = e.target.value || "";
      if (resourceSearchTimer) clearTimeout(resourceSearchTimer);
      resourceSearchTimer = setTimeout(loadResources, 380);
    });
    on("#resourceTypes", "click", (e) => {
      const tab = e.target.closest(".p-tab");
      if (!tab) return;
      resourceType = tab.getAttribute("data-type");
      $$("#resourceTypes .p-tab").forEach((c) => c.classList.toggle("active", c === tab));
      const rt = $("#resourceFrameTitle"); if (rt) rt.textContent = resourceTypeLabel(resourceType);
      resourceItems = [];
      loadResources();
    });
    on("#resourceList", "click", (e) => {
      const item = e.target.closest("[data-project-id]");
      if (item) openResourceDetail(item.getAttribute("data-project-id"));
    });

    // 联机
    on("#mpTabs", "click", (e) => {
      const tab = e.target.closest(".p-tab");
      if (tab) setMpTab(tab.getAttribute("data-mp"));
    });
    const tcMode = (create) => {
      const cp = $("#tcCreatePane"), jp = $("#tcJoinPane"), cb = $("#tcCreateBtn"), jb = $("#tcJoinBtn");
      if (!cp || !jp || !cb || !jb) return;
      cp.classList.toggle("hidden", !create);
      jp.classList.toggle("hidden", create);
      cb.classList.toggle("primary", create); cb.classList.toggle("ghost", !create);
      jb.classList.toggle("primary", !create); jb.classList.toggle("ghost", create);
    };
    on("#tcCreateBtn", "click", () => tcMode(true));
    on("#tcJoinBtn", "click", () => tcMode(false));
    on("#tcCreateAction", "click", () => {
      const st = $("#tcStatus");
      if (st) st.textContent = "Terracotta 联机模块需要与游戏运行在同一设备并读取局域网端口。手机端请让已开房间的朋友把房间代码发给你，在「加入房间」粘贴代码，或改在电脑端 Cube Launcher 创建房间。";
      toast("手机端暂不支持自动创建陶瓦房间");
    });
    on("#tcJoinAction", "click", () => {
      const inp = $("#tcRoomCode"), st = $("#tcStatus");
      const code = String((inp && inp.value) || "").trim();
      if (!code) { if (st) st.textContent = "请输入由房主提供的房间代码。"; return; }
      if (st) st.textContent = "已记录房间代码 " + code.slice(0, 64) + "。手机端运行器暂不支持自动加入陶瓦房间，请改在电脑端 Cube Launcher 加入，或在运行器多人游戏中使用红石联机 / 局域网直连。";
      toast("已记录房间代码");
    });
    on("#tcPaste", "click", () => {
      const inp = $("#tcRoomCode");
      if (inp) inp.focus();
      toast("请长按输入框粘贴房间代码");
    });
    on("#tcAttribLink", "click", () => openExternal(TERRA_URL));
    on("#rsOpen", "click", () => openExternal("https://hongshi.site/"));
    on("#rsCopy", "click", () => copyText("https://hongshi.site/", "已复制红石联机官网地址"));

    // Cubi
    on("#chatSend", "click", sendChat);
    const chatInput = $("#chatInput");
    if (chatInput) {
      chatInput.addEventListener("keydown", (e) => { if (e.key === "Enter" && !e.shiftKey) { e.preventDefault(); sendChat(); } });
      chatInput.addEventListener("input", () => { chatInput.style.height = "auto"; chatInput.style.height = Math.min(108, chatInput.scrollHeight) + "px"; });
    }
    on("#chatClear", "click", () => { initChat(); toast("对话已清空"); });
    on("#chatSettings", "click", openAiSettings);

    // 全局设置：页内标签
    on("#settingsTabs", "click", (e) => {
      const tab = e.target.closest(".p-tab");
      if (!tab) return;
      const name = tab.getAttribute("data-st");
      if (name === "feedback") { openFeedbackDialog(); return; }
      setSettingsTab(name);
    });

    // 全局设置：通用
    on("#addMcDir", "click", () => toast("新增目录由运行器管理，当前使用 /storage/emulated/0/CubeAPP"));
    on("#changeMcDir", "click", () => toast("Android 端目录由 PojavLauncher / FCL 等运行器管理，请在运行器内修改"));
    on("#clearLogsBtn", "click", () => toast("启动器日志已清理"));
    toggleSwitch("#diagLogSwitch", "diagnosticLog", (on) => toast(on ? "已开启诊断日志" : "已关闭诊断日志"));

    // 全局设置：下载
    on("#downloadSourceSeg", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      state.settings.downloadSource = b.getAttribute("data-source");
      saveState(); renderSettings();
      toast("游戏下载源：" + (state.settings.downloadSource === "bmclapi" ? "BMCLAPI 优先" : "官方源优先"));
    });
    on("#maxThreadsRange", "input", (e) => {
      state.settings.maxThreads = parseInt(e.target.value, 10) || 16;
      saveState();
      const v = $("#maxThreadsValue"); if (v) v.textContent = String(state.settings.maxThreads);
    });
    on("#speedLimitInput", "change", (e) => {
      const v = Math.max(0, parseFloat(e.target.value) || 0);
      state.settings.speedLimit = v;
      e.target.value = String(v);
      saveState();
    });
    on("#customDownloadBtn", "click", openCustomDownloadModal);

    // 全局设置：语言
    on("#langSeg", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      state.settings.language = b.getAttribute("data-lang");
      saveState(); renderSettings();
      toast("语言将在重启应用后生效。");
    });
    toggleSwitch("#autoGameLang", "autoGameLanguage");

    // 全局设置：启动与内存
    on("#memoryModeSeg", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      state.settings.memoryMode = b.getAttribute("data-mem-mode");
      saveState(); renderSettings(); renderGameSettings();
    });
    on("#memoryRange", "input", (e) => {
      state.settings.memory = parseInt(e.target.value, 10) || 4096;
      saveState(); renderSettings(); renderGameSettings();
    });
    toggleSwitch("#precheckSwitch", "precheck");
    toggleSwitch("#autoRepairSwitch", "autoRepair");
    toggleSwitch("#fullscreenSwitch", "fullscreen");
    toggleSwitch("#minimizeSwitch", "minimize");

    // 全局设置：Java
    on("#javaSelectSeg", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      state.settings.javaSelect = b.getAttribute("data-java-select");
      saveState(); renderSettings(); renderGameSettings();
    });
    const detectJava = (label) => {
      refreshDeviceInfo();
      renderSettings(); renderGameSettings();
      const env = readLauncherEnv();
      toast(env.pkg ? (label + "：检测到 " + env.label) : (label + "：没有找到本机 Java。"));
    };
    on("#dlPojav", "click", () => detectJava("自动搜索"));
    on("#dlFcl", "click", () => detectJava("深度搜索"));
    on("#javaManualImport", "click", () => {
      const body = openModal("手动导入",
        '<p class="desc-line">选择 Java 运行环境，或先安装自带 Java 的手机端运行器。</p>' +
        '<div class="btn-col" style="margin-top:12px">' +
        '<button class="btn ghost pressable" id="jiPojav">下载 PojavLauncher</button>' +
        '<button class="btn ghost pressable" id="jiFcl">下载 Fold Craft Launcher</button></div>');
      const a = $("#jiPojav", body), b = $("#jiFcl", body);
      if (a) a.addEventListener("click", () => openExternal(POJAV_URL));
      if (b) b.addEventListener("click", () => openExternal(FCL_URL));
    });

    // 全局设置：主题
    on("#followSystemSwitch", "click", () => {
      state.themeMode = (state.themeMode || "auto") === "auto" ? resolvedTheme() : "auto";
      saveState(); applyTheme(); renderSettings();
    });
    on("#themeSeg", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      state.themeMode = b.getAttribute("data-theme-mode");
      saveState(); applyTheme(); renderSettings();
      toast(state.themeMode === "dark" ? "已切换为深色主题" : "已切换为浅色主题");
    });
    on("#accentSwatches", "click", (e) => {
      const swatch = e.target.closest(".swatch");
      if (!swatch) return;
      state.accent = swatch.getAttribute("data-accent");
      saveState(); applyAccent();
      toast("强调色已更新");
    });
    on("#customAccentBtn", "click", () => {
      const inp = $("#customAccentInput");
      const val = String((inp && inp.value) || "").trim();
      if (!/^#[0-9a-fA-F]{6}$/.test(val)) { toast("请输入 #RRGGBB 格式的颜色代码"); return; }
      state.accent = val.toUpperCase();
      saveState(); applyAccent();
      toast("强调色已更新");
    });
    on("#bgEffectSeg", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      state.settings.bgEffect = b.getAttribute("data-bg");
      saveState(); renderSettings();
      toast(state.settings.bgEffect === "none" ? "背景效果：无" : "背景效果已保存（手机端以纯色与渐变显示）");
    });
    on("#bgOpacityRange", "input", (e) => {
      state.settings.bgOpacity = parseInt(e.target.value, 10) || 100;
      saveState();
      const v = $("#bgOpacityValue"); if (v) v.textContent = state.settings.bgOpacity + "%";
    });
    on("#bgVolumeRange", "input", (e) => {
      state.settings.bgVolume = parseInt(e.target.value, 10) || 0;
      saveState();
      const v = $("#bgVolumeValue"); if (v) v.textContent = state.settings.bgVolume + "%";
    });
    toggleSwitch("#liquidGlassSwitch", "liquidGlass");

    // 全局设置：关于
    on("#meGithub", "click", () => openExternal(GITHUB_URL));
    on("#meWebsite", "click", () => openExternal(HOME_URL));
    on("#meReleases", "click", () => openExternal(RELEASES_URL));
    on("#mePreviewUpdate", "click", openUpdatePreview);
    on("#updateChannelSeg", "click", (e) => {
      const b = e.target.closest(".seg");
      if (!b) return;
      state.settings.updateChannel = b.getAttribute("data-channel");
      saveState(); renderSettings();
      toast("更新通道：" + (state.settings.updateChannel === "beta" ? "测试版" : "正式版"));
    });
    on("#meUninstall", "click", () => {
      openModal("卸载 Cube Launcher",
        '<p class="desc-line">在 Android 上请到「系统设置 → 应用 → Cube APP」卸载。设置、实例和存档都会留着。</p>' +
        '<div class="detail-actions"><button class="btn primary pressable" id="unOk">知道了</button></div>');
      const ok = $("#unOk"); if (ok) ok.addEventListener("click", closeTopOverlay);
    });
    on("#meOnboarding", "click", () => {
      openModal("首次启动向导",
        '<p class="desc-line">语言和外观还能在这里重新选一遍。外观选完立刻生效，语言下次启动时切换。</p>' +
        '<div class="btn-col" style="margin-top:12px">' +
        '<button class="btn primary pressable" id="obTheme">选外观</button>' +
        '<button class="btn ghost pressable" id="obLang">选语言</button></div>');
      const t = $("#obTheme"), l = $("#obLang");
      if (t) t.addEventListener("click", () => { closeTopOverlay(); setSettingsTab("theme"); });
      if (l) l.addEventListener("click", () => { closeTopOverlay(); setSettingsTab("language"); });
    });
    $$("[data-legal]").forEach((b) => b.addEventListener("click", () => openLegal(b.getAttribute("data-legal"))));
    on("#meBlockHelm", "click", () => openExternal("https://github.com/zqq-699/BlockHelm-Launcher"));
    on("#meClearData", "click", () => {
      const body = openModal("清空本地数据",
        '<p style="color:var(--text-2);line-height:1.75">会清空本机保存的账户（含正版与外置令牌）、服务器、已选版本、主题设置、下载记录与缓存的版本清单，操作无法撤销。</p>' +
        '<div class="detail-actions"><button class="btn ghost pressable" id="clearCancel">取消</button><button class="btn danger pressable" id="clearConfirm">确认清空</button></div>');
      const c = $("#clearCancel", body), ok = $("#clearConfirm", body);
      if (c) c.addEventListener("click", closeTopOverlay);
      if (ok) ok.addEventListener("click", () => {
        try {
          localStorage.removeItem(STORAGE_KEY);
          localStorage.removeItem(LEGACY_KEY);
          localStorage.removeItem(VERSION_CACHE_KEY);
          localStorage.removeItem(YGG_CLIENT_TOKEN_KEY);
        } catch (e) { /* ignore */ }
        closeTopOverlay();
        setTimeout(() => location.reload(), 180);
      });
    });

    // 通用：移动端说明 / 跳转
    $$("[data-mobile-folder]").forEach((b) => b.addEventListener("click", () => {
      const name = b.getAttribute("data-mobile-folder") || "目录";
      toast("安卓端" + name + "由 PojavLauncher / FCL 等运行器管理，请在运行器内操作");
    }));
    $$("[data-go-tab]").forEach((b) => b.addEventListener("click", () => switchTab(b.getAttribute("data-go-tab"))));

    // 下载任务
    on("#taskList", "click", (e) => {
      const rm = e.target.closest("[data-task-remove]");
      if (rm) {
        const id = rm.getAttribute("data-task-remove");
        state.tasks = (state.tasks || []).filter((t) => t.id !== id);
        saveState(); renderTasks();
        return;
      }
      const url = e.target.closest("[data-task-url]");
      if (url) { const u = url.getAttribute("data-task-url"); if (u) openExternal(u); }
    });

    // 启动浮层关闭
    on("#loClose", "click", closeLaunchOverlay);
    window.addEventListener("keydown", (e) => {
      if (e.key !== "Escape") return;
      const ov = $("#launchOverlay");
      if (ov && ov.classList.contains("open")) { closeLaunchOverlay(); return; }
      if (overlayStack.length) closeTopOverlay();
    });
  }
  function confirmGsDelete() {
    const v = state.selectedVersion;
    if (!v) { toast("还没有已下载的游戏"); return; }
    const body = openModal("删除版本",
      '<p class="desc-line">是否确定删除版本“' + escapeHtml(versionDisplay(v)) + '”？</p>' +
      '<div class="detail-actions"><button class="btn ghost pressable" id="gdCancel">取消</button><button class="btn danger pressable" id="gdOk">删除</button></div>');
    const c = $("#gdCancel", body), ok = $("#gdOk", body);
    if (c) c.addEventListener("click", closeTopOverlay);
    if (ok) ok.addEventListener("click", () => {
      state.selectedVersion = null;
      saveState();
      closeTopOverlay();
      gsStep = "list";
      renderHome(); renderVersions(); renderGameSettings();
      toast("已删除版本 " + v.id);
    });
  }
  function exportGsModpack() {
    const v = state.selectedVersion;
    if (!v) { toast("先选择一个游戏"); return; }
    const name = String(($("#gsExportName") || {}).value || "").trim();
    if (!name) { toast("整合包名称不可为空"); return; }
    const opts = {};
    $$("[data-gs-export]").forEach((sw) => { opts[sw.getAttribute("data-gs-export")] = sw.getAttribute("aria-checked") === "true"; });
    const lines = [
      "整合包信息",
      "整合包名称：" + name,
      "作者：" + String(($("#gsExportAuthor") || {}).value || "").trim(),
      "版本：" + String(($("#gsExportVersion") || {}).value || "1.0.0").trim(),
      "导出整合包类型：" + (gsExportType === "modrinth" ? "Modrinth" : "CurseForge"),
      "Minecraft：" + v.id + " · " + (v.loader && v.loader !== "vanilla" ? loaderName(v.loader) : typeLabel(v.type)),
      "导出模组：" + (opts.mods ? "是" : "否"),
      "导出已禁用模组：" + (opts.disabledMods ? "是" : "否"),
      "导出资源包：" + (opts.resourcePacks ? "是" : "否"),
      "导出光影包：" + (opts.shaderPacks ? "是" : "否"),
      "导出配置：" + (opts.saves ? "是" : "否")
    ];
    copyText(lines.join("\n"), "已复制整合包导出摘要");
  }
  function openLegal(kind) {
    const texts = {
      copyright: "版权声明\n\nCopyright © 2026 重念 · CubeLauncher\n\n完整声明见仓库根目录的「Cube launcher版权声明.txt」。",
      license: "开源协议\n\nCube Launcher 以 GPL-3.0 协议开源。开源协议与第三方组件许可见「Cube Launcher 软件声明.txt」，以该文件为准。",
      agreement: "用户协议\n\n使用本软件即表示同意仓库根目录的「USER_AGREEMENT.md」中所列条款与重要声明。"
    };
    const body = openModal(kind === "copyright" ? "版权声明" : kind === "license" ? "开源协议" : "用户协议",
      '<pre class="gs-summary" style="max-height:40vh;overflow:auto">' + escapeHtml(texts[kind] || "") + '</pre>');
    return body;
  }
  function openUpdatePreview() {
    const body = openModal("预览更新弹窗",
      '<div class="about-row"><img class="about-icon" src="icon.png" alt="" /><div class="about-main"><b>Cube APP ' + APP_VERSION + '</b><small>当前已是最新界面版本</small></div></div>' +
      '<p class="desc-line" style="margin-top:12px">整个界面 1:1 还原桌面端：顶部悬浮导航、账户、主页、Cubi、联机、游戏下载、游戏设置、资源中心、全局设置与下载页。</p>' +
      '<div class="detail-actions"><button class="btn ghost pressable" id="upSite">打开官网更新</button><button class="btn primary pressable" id="upOk">确定</button></div>');
    const s = $("#upSite", body), ok = $("#upOk", body);
    if (s) s.addEventListener("click", () => openExternal(HOME_URL));
    if (ok) ok.addEventListener("click", closeTopOverlay);
  }
  function openCustomDownloadModal() {
    const body = openModal("新建下载任务",
      '<div class="form-stack">' +
      '<label for="cdUrl">下载地址</label><input id="cdUrl" placeholder="https://…" autocomplete="off" />' +
      '<label for="cdName">保存文件名</label><input id="cdName" placeholder="例如 sodium.jar" autocomplete="off" /></div>' +
      '<div class="detail-actions"><button class="btn ghost pressable" id="cdCancel">取消</button><button class="btn primary pressable" id="cdOk">新建任务</button></div>');
    const c = $("#cdCancel", body), ok = $("#cdOk", body);
    if (c) c.addEventListener("click", closeTopOverlay);
    if (ok) ok.addEventListener("click", () => {
      const url = String(($("#cdUrl", body) || {}).value || "").trim();
      const name = String(($("#cdName", body) || {}).value || "").trim();
      if (!/^https?:\/\//i.test(url)) { toast("请输入 http:// 或 https:// 开头的下载地址"); return; }
      closeTopOverlay();
      downloadFile(url, name || url.split("/").pop().split("?")[0] || "download.bin", name || "自定义下载");
    });
  }

  /* ---------- Cubi 在线模型设置 ---------- */
  const AI_PRESETS = [
    ["DeepSeek", "https://api.deepseek.com/v1", "deepseek-chat"],
    ["通义千问", "https://dashscope.aliyuncs.com/compatible-mode/v1", "qwen-plus"],
    ["Kimi", "https://api.moonshot.cn/v1", "moonshot-v1-8k"],
    ["智谱 GLM", "https://open.bigmodel.cn/api/paas/v4", "glm-4-flash"],
    ["硅基流动", "https://api.siliconflow.cn/v1", "Qwen/Qwen2.5-7B-Instruct"],
    ["OpenAI", "https://api.openai.com/v1", "gpt-4o-mini"],
    ["Ollama 本地", "http://localhost:11434/v1", "qwen2.5:7b"],
    ["自定义", "", ""]
  ];
  async function aiRequest(endpoint, apiKey, model, messages, maxTokens) {
    const ctrl = typeof AbortController !== "undefined" ? new AbortController() : null;
    const timer = setTimeout(() => { try { if (ctrl) ctrl.abort(); } catch (e) { /* ignore */ } }, 20000);
    try {
      const base = String(endpoint || "").replace(/\/+$/, "");
      const res = await fetch(base + "/chat/completions", {
        method: "POST",
        headers: { "Content-Type": "application/json", "Authorization": "Bearer " + String(apiKey || "") },
        body: JSON.stringify({ model: model, messages: messages, max_tokens: maxTokens || 512, stream: false }),
        signal: ctrl ? ctrl.signal : undefined
      });
      if (!res.ok) throw new Error("HTTP " + res.status);
      const data = await res.json();
      const text = data && data.choices && data.choices[0] && data.choices[0].message ? data.choices[0].message.content : "";
      if (!text) throw new Error("empty");
      return String(text).trim();
    } finally { clearTimeout(timer); }
  }
  function openAiSettings() {
    const ai = Object.assign({ preset: "DeepSeek", endpoint: "https://api.deepseek.com/v1", apiKey: "", model: "deepseek-chat" }, (state.settings || {}).ai || {});
    const body = openModal("模型设置",
      '<p class="desc-line">填一个兼容 OpenAI 协议的接口，就能问任何问题。留空则使用内置知识库。</p>' +
      '<div class="field-hint" style="margin:12px 0 6px">服务商</div>' +
      '<div class="chip-wrap" id="aiPresets">' + AI_PRESETS.map((p) => '<button class="seg-chip pressable' + (p[0] === ai.preset ? " active" : "") + '" data-ai-preset="' + escapeHtml(p[0]) + '">' + escapeHtml(p[0]) + '</button>').join("") + '</div>' +
      '<div class="form-stack" style="margin-top:12px">' +
      '<label for="aiEndpoint">接口地址</label><input id="aiEndpoint" placeholder="例如 https://api.deepseek.com/v1" value="' + escapeHtml(ai.endpoint || "") + '" autocomplete="off" />' +
      '<label for="aiKey">API Key</label><input id="aiKey" type="password" value="' + escapeHtml(ai.apiKey || "") + '" autocomplete="off" />' +
      '<label for="aiModel">模型名</label><input id="aiModel" value="' + escapeHtml(ai.model || "") + '" autocomplete="off" />' +
      '</div>' +
      '<p class="field-hint" style="margin-top:8px">密钥只保存在本机配置中，不会上传。</p>' +
      '<p class="field-hint" id="aiTestResult"></p>' +
      '<div class="detail-actions"><button class="btn ghost pressable" id="aiCancel">取消</button><button class="btn ghost pressable" id="aiTest">测试连接</button><button class="btn primary pressable" id="aiSave">保存</button></div>');
    const ep = $("#aiEndpoint", body), key = $("#aiKey", body), md = $("#aiModel", body), res = $("#aiTestResult", body);
    $$("[data-ai-preset]", body).forEach((chip) => chip.addEventListener("click", () => {
      const name = chip.getAttribute("data-ai-preset");
      const p = AI_PRESETS.find((x) => x[0] === name) || AI_PRESETS[0];
      $$("[data-ai-preset]", body).forEach((c) => c.classList.toggle("active", c === chip));
      if (p[1]) { ep.value = p[1]; md.value = p[2]; }
      else { ep.value = ""; md.value = ""; ep.focus(); }
      chip.setAttribute("data-ai-preset-name", name);
    }));
    const collect = () => ({ preset: (body.querySelector(".seg-chip.active") || {}).getAttribute ? body.querySelector(".seg-chip.active").getAttribute("data-ai-preset") : "自定义", endpoint: ep.value.trim(), apiKey: key.value.trim(), model: md.value.trim() });
    $("#aiCancel", body).addEventListener("click", closeTopOverlay);
    $("#aiTest", body).addEventListener("click", async () => {
      const c = collect();
      if (!/^https?:\/\//i.test(c.endpoint) || !c.model) { res.textContent = "先填完接口地址、密钥和模型名"; return; }
      res.textContent = "正在测试…";
      $("#aiTest", body).disabled = true;
      try {
        await aiRequest(c.endpoint, c.apiKey, c.model, [{ role: "user", content: "ping" }], 4);
        res.textContent = "连接成功";
        res.className = "field-hint ok-text";
      } catch (e) {
        res.textContent = "连接失败";
        res.className = "field-hint err-text";
      } finally { $("#aiTest", body).disabled = false; }
    });
    $("#aiSave", body).addEventListener("click", () => {
      const c = collect();
      if (c.endpoint && !/^https?:\/\//i.test(c.endpoint)) { toast("接口地址格式不对"); return; }
      state.settings.ai = c;
      saveState();
      closeTopOverlay();
      renderSettings();
      toast("设置已保存");
    });
  }

  /* ============================================================
   * 启动
   * ============================================================ */
  async function init() {
    refreshDeviceInfo();
    applyTheme();
    applyAccent();
    bindEvents();
    startHomeClock();
    initChat();
    for (let i = 0; i < state.accounts.length; i++) {
      await ensureAccountVisual(state.accounts[i]);
    }
    saveState();
    renderHome();
    renderAccounts();
    renderSettings();
    renderVersions();
    renderTasks();
    renderGameSettings();
    setMpTab("terracotta");
    setSettingsTab("general");
    switchTab("home");
    setTimeout(() => { if (!versionsAll.length) loadVersions(false); }, 700);
  }

  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init);
  else init();
})();
