package com.cubelauncher.app;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.app.DownloadManager;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Color;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.view.View;
import android.view.Window;
import android.webkit.JavascriptInterface;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;

import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.Iterator;
import java.util.Locale;

public class MainActivity extends Activity {
    private static final int REQUEST_STORAGE = 4201;
    private static final int REQUEST_MS_LOGIN = 4202;
    private static final String APP_VERSION = "1.1.1";
    private static final String[] JAVA_LAUNCHER_PACKAGES = {
            "net.kdt.pojavlaunch", "com.tungsten.fcl", "com.zalithlauncher", "org.levimc"
    };

    private WebView webView;
    private String pendingDownloadUrl;
    private String pendingDownloadName;
    private String pendingDownloadTitle;

    @SuppressLint("SetJavaScriptEnabled")
    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        requestWindowFeature(Window.FEATURE_NO_TITLE);

        webView = new WebView(this);
        webView.setBackgroundColor(Color.parseColor("#EEF1F6"));
        WebSettings settings = webView.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(true);
        settings.setDatabaseEnabled(true);
        settings.setAllowFileAccess(true);
        settings.setAllowContentAccess(true);
        settings.setMediaPlaybackRequiresUserGesture(false);
        settings.setMixedContentMode(WebSettings.MIXED_CONTENT_COMPATIBILITY_MODE);
        settings.setUserAgentString(settings.getUserAgentString() + " CubeAPP/" + APP_VERSION);

        webView.setWebViewClient(new WebViewClient() {
            @Override
            public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
                Uri uri = request.getUrl();
                if (uri != null && (uri.getScheme().equals("http") || uri.getScheme().equals("https"))) {
                    try {
                        startActivity(new Intent(Intent.ACTION_VIEW, uri));
                        return true;
                    } catch (Exception ignored) {
                        return false;
                    }
                }
                return false;
            }
        });
        webView.setWebChromeClient(new WebChromeClient());
        webView.addJavascriptInterface(new Bridge(), "CubeBridge");
        setContentView(webView);
        webView.loadUrl("file:///android_asset/www/index.html");
    }

    @Override
    public void onBackPressed() {
        if (webView != null && webView.canGoBack()) {
            webView.goBack();
        } else {
            super.onBackPressed();
        }
    }

    private String findInstalledJavaLauncher() {
        PackageManager manager = getPackageManager();
        for (String pkg : JAVA_LAUNCHER_PACKAGES) {
            try {
                if (manager.getLaunchIntentForPackage(pkg) != null) return pkg;
            } catch (Exception ignored) {
            }
        }
        return "";
    }

    private void enqueueDownload(String url, String filename, String title) {
        try {
            String safeName = filename == null ? "cube-download.bin" : filename.replaceAll("[\\\\/:*?\"<>|]", "_");
            DownloadManager.Request request = new DownloadManager.Request(Uri.parse(url));
            request.setTitle(title == null || title.isEmpty() ? safeName : title);
            request.setDescription("Cube APP 下载");
            request.setNotificationVisibility(DownloadManager.Request.VISIBILITY_VISIBLE_NOTIFY_COMPLETED);
            request.setDestinationInExternalPublicDir(Environment.DIRECTORY_DOWNLOADS, "CubeAPP/" + safeName);
            DownloadManager manager = (DownloadManager) getSystemService(Context.DOWNLOAD_SERVICE);
            manager.enqueue(request);
            runOnUiThread(() -> Toast.makeText(this, "已开始下载：" + safeName, Toast.LENGTH_SHORT).show());
        } catch (Exception e) {
            runOnUiThread(() -> Toast.makeText(this, "下载失败：" + e.getMessage(), Toast.LENGTH_LONG).show());
        }
    }

    @Override
    public void onRequestPermissionsResult(int requestCode, String[] permissions, int[] grantResults) {
        super.onRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode == REQUEST_STORAGE && pendingDownloadUrl != null) {
            if (grantResults.length > 0 && grantResults[0] == PackageManager.PERMISSION_GRANTED) {
                enqueueDownload(pendingDownloadUrl, pendingDownloadName, pendingDownloadTitle);
            } else {
                Toast.makeText(this, "没有存储权限，无法保存到下载目录", Toast.LENGTH_SHORT).show();
            }
            pendingDownloadUrl = null;
        }
    }

    private void dispatchLoginResult(boolean ok, String url, String error) {
        JSONObject result = new JSONObject();
        try {
            result.put("ok", ok);
            result.put("url", url == null ? "" : url);
            result.put("error", error == null ? "" : error);
        } catch (Exception ignored) {
        }
        final String script = "window.__cubeLoginResult && window.__cubeLoginResult(" + result + ");";
        runOnUiThread(() -> {
            try {
                if (webView != null) webView.evaluateJavascript(script, null);
            } catch (Exception ignored) {
            }
        });
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode != REQUEST_MS_LOGIN) return;
        if (resultCode == RESULT_OK && data != null) {
            String url = data.getStringExtra(LoginWebActivity.EXTRA_RESULT_URL);
            dispatchLoginResult(url != null, url, url == null ? "登录未返回授权地址" : "");
        } else {
            String error = data == null ? null : data.getStringExtra("error");
            dispatchLoginResult(false, "", error == null || error.isEmpty() ? "已取消登录" : error);
        }
    }

    private final class Bridge {
        @JavascriptInterface
        public String getDeviceInfo() {
            try {
                JSONObject obj = new JSONObject();
                obj.put("model", Build.MANUFACTURER + " " + Build.MODEL);
                obj.put("android", Build.VERSION.RELEASE);
                obj.put("sdk", Build.VERSION.SDK_INT);
                obj.put("version", APP_VERSION);
                obj.put("bridge", true);
                obj.put("javaLauncher", findInstalledJavaLauncher());
                return obj.toString();
            } catch (Exception e) {
                return "{\"bridge\":true,\"version\":\"" + APP_VERSION + "\"}";
            }
        }

        @JavascriptInterface
        public void openUrl(String url) {
            if (url == null || url.isEmpty()) return;
            runOnUiThread(() -> {
                try {
                    Intent intent = new Intent(Intent.ACTION_VIEW, Uri.parse(url));
                    intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                    startActivity(intent);
                } catch (Exception e) {
                    Toast.makeText(MainActivity.this, "无法打开链接", Toast.LENGTH_SHORT).show();
                }
            });
        }

        @JavascriptInterface
        public void startMicrosoftLogin(final String authorizeUrl, final String redirectUrl) {
            if (authorizeUrl == null || redirectUrl == null
                    || !authorizeUrl.startsWith("https://") || !redirectUrl.startsWith("https://")) {
                dispatchLoginResult(false, "", "登录地址无效");
                return;
            }
            runOnUiThread(() -> {
                try {
                    Intent intent = new Intent(MainActivity.this, LoginWebActivity.class);
                    intent.putExtra(LoginWebActivity.EXTRA_AUTH_URL, authorizeUrl);
                    intent.putExtra(LoginWebActivity.EXTRA_REDIRECT_URL, redirectUrl);
                    startActivityForResult(intent, REQUEST_MS_LOGIN);
                } catch (Exception e) {
                    dispatchLoginResult(false, "", "无法打开登录页面：" + e.getMessage());
                }
            });
        }

        @JavascriptInterface
        public void downloadUrl(String url, String filename, String title) {
            if (url == null || url.isEmpty()) return;
            if (Build.VERSION.SDK_INT <= 28
                    && checkSelfPermission(Manifest.permission.WRITE_EXTERNAL_STORAGE) != PackageManager.PERMISSION_GRANTED) {
                pendingDownloadUrl = url;
                pendingDownloadName = filename;
                pendingDownloadTitle = title;
                runOnUiThread(() -> requestPermissions(
                        new String[]{Manifest.permission.WRITE_EXTERNAL_STORAGE}, REQUEST_STORAGE));
                return;
            }
            enqueueDownload(url, filename, title);
        }

        @JavascriptInterface
        public void copyText(String text) {
            runOnUiThread(() -> {
                try {
                    ClipboardManager clipboard = (ClipboardManager) getSystemService(Context.CLIPBOARD_SERVICE);
                    clipboard.setPrimaryClip(ClipData.newPlainText("Cube APP", text == null ? "" : text));
                    Toast.makeText(MainActivity.this, "已复制", Toast.LENGTH_SHORT).show();
                } catch (Exception ignored) {
                }
            });
        }

        @JavascriptInterface
        public void shareText(String text) {
            runOnUiThread(() -> {
                try {
                    Intent send = new Intent(Intent.ACTION_SEND);
                    send.setType("text/plain");
                    send.putExtra(Intent.EXTRA_TEXT, text == null ? "" : text);
                    startActivity(Intent.createChooser(send, "分享"));
                } catch (Exception ignored) {
                }
            });
        }

        @JavascriptInterface
        public void toast(String message) {
            runOnUiThread(() -> Toast.makeText(MainActivity.this, message == null ? "" : message, Toast.LENGTH_SHORT).show());
        }

        @JavascriptInterface
        public String openInstalledLauncher() {
            String pkg = findInstalledJavaLauncher();
            if (pkg.isEmpty()) return "";
            try {
                Intent intent = getPackageManager().getLaunchIntentForPackage(pkg);
                if (intent == null) return "";
                intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                runOnUiThread(() -> {
                    try {
                        startActivity(intent);
                    } catch (Exception ignored) {
                    }
                });
                return pkg;
            } catch (Exception e) {
                return "";
            }
        }

        @JavascriptInterface
        public void setStatusBar(final String colorHex, final boolean lightIcons) {
            runOnUiThread(() -> {
                try {
                    Window window = getWindow();
                    int color = Color.parseColor(colorHex);
                    window.setStatusBarColor(color);
                    window.setNavigationBarColor(color);
                    View decor = window.getDecorView();
                    int flags = decor.getSystemUiVisibility();
                    if (lightIcons) {
                        flags &= ~View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
                    } else if (Build.VERSION.SDK_INT >= 23) {
                        flags |= View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
                    }
                    if (Build.VERSION.SDK_INT >= 26) {
                        if (lightIcons) {
                            flags &= ~View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
                        } else {
                            flags |= View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
                        }
                    }
                    decor.setSystemUiVisibility(flags);
                    webView.setBackgroundColor(color);
                } catch (Exception ignored) {
                }
            });
        }

        @JavascriptInterface
        public String httpGet(String urlString) {
            HttpURLConnection connection = null;
            try {
                URL url = new URL(urlString);
                connection = (HttpURLConnection) url.openConnection();
                connection.setConnectTimeout(15000);
                connection.setReadTimeout(20000);
                connection.setRequestMethod("GET");
                connection.setRequestProperty("User-Agent", "CubeAPP/" + APP_VERSION + " (Android)");
                connection.setRequestProperty("Accept", "application/json, text/plain, */*");
                connection.setInstanceFollowRedirects(true);
                int status = connection.getResponseCode();
                InputStream stream = status >= 400 ? connection.getErrorStream() : connection.getInputStream();
                if (stream == null) return "ERROR:HTTP " + status;
                StringBuilder builder = new StringBuilder();
                try (BufferedReader reader = new BufferedReader(new InputStreamReader(stream, StandardCharsets.UTF_8))) {
                    char[] buffer = new char[8192];
                    int read;
                    while ((read = reader.read(buffer)) > 0) {
                        builder.append(buffer, 0, read);
                        if (builder.length() > 6_000_000) break;
                    }
                }
                if (status >= 400) return "ERROR:HTTP " + status;
                return builder.toString();
            } catch (Exception e) {
                return "ERROR:" + (e.getMessage() == null ? "network error" : e.getMessage());
            } finally {
                if (connection != null) connection.disconnect();
            }
        }

        /** 通用 HTTP 请求，供第三方认证（Yggdrasil）与微软 OAuth 交换令牌使用。 */
        @JavascriptInterface
        public String httpRequest(String method, String urlString, String headersJson, String body) {
            JSONObject result = new JSONObject();
            HttpURLConnection connection = null;
            try {
                String verb = method == null || method.isEmpty() ? "GET" : method.toUpperCase(Locale.ROOT);
                URL url = new URL(urlString);
                connection = (HttpURLConnection) url.openConnection();
                connection.setConnectTimeout(15000);
                connection.setReadTimeout(25000);
                connection.setRequestMethod(verb);
                connection.setInstanceFollowRedirects(true);
                connection.setRequestProperty("User-Agent", "CubeAPP/" + APP_VERSION + " (Android)");
                connection.setRequestProperty("Accept", "application/json, text/plain, */*");
                if (headersJson != null && !headersJson.isEmpty()) {
                    JSONObject headers = new JSONObject(headersJson);
                    Iterator<String> keys = headers.keys();
                    while (keys.hasNext()) {
                        String key = keys.next();
                        String value = headers.optString(key, null);
                        if (value != null) connection.setRequestProperty(key, value);
                    }
                }
                if (body != null && !body.isEmpty() && !"GET".equals(verb) && !"HEAD".equals(verb)) {
                    byte[] payload = body.getBytes(StandardCharsets.UTF_8);
                    connection.setDoOutput(true);
                    if (connection.getRequestProperty("Content-Type") == null) {
                        connection.setRequestProperty("Content-Type", "application/json; charset=utf-8");
                    }
                    connection.setFixedLengthStreamingMode(payload.length);
                    try (OutputStream out = connection.getOutputStream()) {
                        out.write(payload);
                    }
                }
                int status = connection.getResponseCode();
                InputStream stream = status >= 400 ? connection.getErrorStream() : connection.getInputStream();
                StringBuilder builder = new StringBuilder();
                if (stream != null) {
                    try (BufferedReader reader = new BufferedReader(new InputStreamReader(stream, StandardCharsets.UTF_8))) {
                        char[] buffer = new char[8192];
                        int read;
                        while ((read = reader.read(buffer)) > 0) {
                            builder.append(buffer, 0, read);
                            if (builder.length() > 4_000_000) break;
                        }
                    }
                }
                result.put("ok", status >= 200 && status < 400);
                result.put("status", status);
                result.put("body", builder.toString());
            } catch (Exception e) {
                try {
                    result.put("ok", false);
                    result.put("status", 0);
                    result.put("error", e.getMessage() == null ? e.getClass().getSimpleName() : e.getMessage());
                } catch (Exception ignored) {
                }
            } finally {
                if (connection != null) connection.disconnect();
            }
            return result.toString();
        }

        /** 读取皮肤 PNG 并转成 data URL，供 H5 裁出角色头像。 */
        @JavascriptInterface
        public String httpGetBase64(String urlString) {
            HttpURLConnection connection = null;
            try {
                URL url = new URL(urlString);
                connection = (HttpURLConnection) url.openConnection();
                connection.setConnectTimeout(15000);
                connection.setReadTimeout(20000);
                connection.setRequestMethod("GET");
                connection.setRequestProperty("User-Agent", "CubeAPP/" + APP_VERSION + " (Android)");
                connection.setRequestProperty("Accept", "image/png,image/*,*/*");
                connection.setInstanceFollowRedirects(true);
                int status = connection.getResponseCode();
                if (status < 200 || status >= 400) return "ERROR:HTTP " + status;
                String contentType = connection.getContentType();
                String mime = contentType != null && contentType.startsWith("image/") ? contentType.split(";")[0] : "image/png";
                ByteArrayOutputStream out = new ByteArrayOutputStream();
                try (InputStream in = connection.getInputStream()) {
                    byte[] buffer = new byte[8192];
                    int read;
                    int total = 0;
                    while ((read = in.read(buffer)) > 0) {
                        total += read;
                        if (total > 3_000_000) return "ERROR:image too large";
                        out.write(buffer, 0, read);
                    }
                }
                return "data:" + mime + ";base64," + android.util.Base64.encodeToString(out.toByteArray(), android.util.Base64.NO_WRAP);
            } catch (Exception e) {
                return "ERROR:" + (e.getMessage() == null ? "network error" : e.getMessage());
            } finally {
                if (connection != null) connection.disconnect();
            }
        }
    }
}
