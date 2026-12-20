package com.cubelauncher.app;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.view.Window;
import android.webkit.CookieManager;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;

/** 承载 Microsoft OAuth 登录页，拦截回调地址并把授权结果交回 MainActivity。 */
public class LoginWebActivity extends Activity {
    public static final String EXTRA_AUTH_URL = "authUrl";
    public static final String EXTRA_REDIRECT_URL = "redirectUrl";
    public static final String EXTRA_RESULT_URL = "redirectUrlResult";

    private WebView webView;
    private String redirectUrl;
    private boolean finished;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        requestWindowFeature(Window.FEATURE_NO_TITLE);
        String authUrl = getIntent().getStringExtra(EXTRA_AUTH_URL);
        redirectUrl = getIntent().getStringExtra(EXTRA_REDIRECT_URL);
        if (authUrl == null || redirectUrl == null) {
            finishWithError("登录参数无效");
            return;
        }

        webView = new WebView(this);
        WebSettings settings = webView.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(true);
        settings.setDatabaseEnabled(true);
        settings.setLoadsImagesAutomatically(true);
        settings.setMediaPlaybackRequiresUserGesture(false);
        settings.setUserAgentString(settings.getUserAgentString() + " CubeAPP/1.1.2");

        CookieManager cookies = CookieManager.getInstance();
        cookies.setAcceptCookie(true);
        cookies.setAcceptThirdPartyCookies(webView, true);

        webView.setWebViewClient(new WebViewClient() {
            @Override
            public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
                Uri uri = request.getUrl();
                if (uri != null && handleUrl(uri.toString())) return true;
                return false;
            }

            @Override
            public void onPageStarted(WebView view, String url, android.graphics.Bitmap favicon) {
                if (url != null && handleUrl(url)) {
                    view.stopLoading();
                }
            }
        });
        setContentView(webView);
        webView.loadUrl(authUrl);
    }

    private boolean handleUrl(String url) {
        if (url == null || redirectUrl == null) return false;
        if (url.startsWith(redirectUrl)) {
            Intent data = new Intent();
            data.putExtra(EXTRA_RESULT_URL, url);
            setResult(RESULT_OK, data);
            finished = true;
            finish();
            return true;
        }
        return false;
    }

    private void finishWithError(String message) {
        if (finished) return;
        finished = true;
        Intent data = new Intent();
        data.putExtra("error", message);
        setResult(RESULT_CANCELED, data);
        finish();
    }

    @Override
    public void onBackPressed() {
        if (webView != null && webView.canGoBack()) {
            webView.goBack();
            return;
        }
        finishWithError("已取消登录");
    }

    @Override
    protected void onDestroy() {
        if (webView != null) {
            try {
                webView.stopLoading();
                webView.destroy();
            } catch (Exception ignored) {
            }
            webView = null;
        }
        super.onDestroy();
    }
}
