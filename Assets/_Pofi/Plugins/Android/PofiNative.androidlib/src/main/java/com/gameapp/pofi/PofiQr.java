package com.gameapp.pofi;

import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageManager;

/**
 * QR ile oyuna bağlanma, Android (iOS'taki PofiQrScan karşılığı; C#: Scripts/Runtime/Core/QrScanner.cs).
 * Okuma tamamen cihazın içinde, uygulamanın kendi okuyucusuyla yapılır (ZXing, açık kaynak; PofiQrActivity): görüntü ya da okuma
 * bilgisi hiçbir hizmete gönderilmez, görüntü kaydedilmez; uygulamaya yalnız okunan metin (giriş kodu) gelir
 * (ortak hukuk/11 §7.1, 22 Aralık 2026; eski Google Play hizmetleri okuyucusu kaldırıldı).
 * Kamera izni yalnız okuyucu açılınca, giriş ekranında ebeveyn kapısından sonra istenir (C#: LoginScreen.ScanQr).
 * Kamerası olmayan cihazda available() false: giriş ekranı kod kutusuyla kalır.
 */
public final class PofiQr {
    /** reason: null (okundu) | "cancel" | "denied" | "failed" */
    public interface Callback { void onResult(String text, String reason); }

    static Callback pending;
    static String title;

    private PofiQr() {}

    public static boolean available(Context ctx) {
        try {
            return ctx.getPackageManager().hasSystemFeature(PackageManager.FEATURE_CAMERA_ANY);
        } catch (Throwable t) {
            return false;
        }
    }

    public static void scan(final Activity activity, final String prompt, final Callback cb) {
        if (activity == null) { cb.onResult(null, "failed"); return; }
        activity.runOnUiThread(() -> {
            try {
                finish(null, "cancel");   // açık kalmış eski istek varsa kapanır
                pending = cb;
                title = prompt;
                activity.startActivity(new Intent(activity, PofiQrActivity.class));
            } catch (Throwable t) {
                pending = null;
                cb.onResult(null, "failed");
            }
        });
    }

    /** Sonucu bir kez iletir. */
    static void finish(String text, String reason) {
        Callback cb = pending;
        pending = null;
        if (cb != null) cb.onResult(text, reason);
    }
}
