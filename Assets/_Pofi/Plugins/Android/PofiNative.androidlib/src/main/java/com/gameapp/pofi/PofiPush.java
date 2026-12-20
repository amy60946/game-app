package com.gameapp.pofi;

import android.app.Activity;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.os.Build;
import android.os.Bundle;

import com.google.android.gms.common.ConnectionResult;
import com.google.android.gms.common.GoogleApiAvailability;
import com.google.firebase.FirebaseApp;
import com.google.firebase.messaging.FirebaseMessaging;

/**
 * Çocuğa anlık bildirim, Android (iOS'taki PofiPush* karşılığı; C#: Scripts/Runtime/Core/PushBridge.cs, ortak akislar.md 29).
 * Gönderim sunucuda: push-apns Android anahtarlarına FCM HTTP v1 ile, kanal "default". Firebase ayarı derlemede yazılan
 * res/values/firebase.xml'den gelir (CI, secret ANDROID_GOOGLE_SERVICES_JSON); yoksa available() false ve akış hiç başlamaz.
 * Anahtar kendiliğinden üretilmez (AndroidManifest: firebase_messaging_auto_init_enabled false); yalnız veli izni verince istenir.
 */
public final class PofiPush {
    public static final String CHANNEL = "default";

    /** reason: null (anahtar geldi) | "failed" */
    public interface Callback { void onToken(String token, String reason); }

    private PofiPush() {}

    public static boolean available(Context ctx) {
        try {
            if (FirebaseApp.getApps(ctx).isEmpty()) return false;
            return GoogleApiAvailability.getInstance().isGooglePlayServicesAvailable(ctx) == ConnectionResult.SUCCESS;
        } catch (Throwable t) {
            return false;
        }
    }

    /** Android 13 ve sonrasında bildirim izni henüz verilmemiş (soru C# tarafında Unity'nin izin penceresiyle sorulur). */
    public static boolean needsPermission(Context ctx) {
        return Build.VERSION.SDK_INT >= 33
                && ctx.checkSelfPermission("android.permission.POST_NOTIFICATIONS") != PackageManager.PERMISSION_GRANTED;
    }

    /** Bildirimler açık mı (izin + uygulamanın bildirim ayarı). */
    public static boolean enabled(Context ctx) {
        NotificationManager nm = (NotificationManager) ctx.getSystemService(Context.NOTIFICATION_SERVICE);
        return nm != null && nm.areNotificationsEnabled();
    }

    public static void ensureChannel(Context ctx) {
        if (Build.VERSION.SDK_INT < 26) return;
        NotificationManager nm = (NotificationManager) ctx.getSystemService(Context.NOTIFICATION_SERVICE);
        if (nm == null || nm.getNotificationChannel(CHANNEL) != null) return;
        nm.createNotificationChannel(new NotificationChannel(CHANNEL, "Hatırlatmalar", NotificationManager.IMPORTANCE_DEFAULT));
    }

    public static void token(Context ctx, final Callback cb) {
        try {
            ensureChannel(ctx);
            FirebaseMessaging.getInstance().getToken().addOnCompleteListener(t -> {
                String tok = t.isSuccessful() ? t.getResult() : null;
                cb.onToken(tok, tok == null || tok.isEmpty() ? "failed" : null);
            });
        } catch (Throwable e) {
            cb.onToken(null, "failed");
        }
    }

    /**
     * Bildirime dokunulup oyun açıldıysa türünü ("task_reminder" …) bir kez verir. FCM, bildirimin veri alanlarını açılan
     * etkinliğin intent'ine ekler; okununca silinir (aynı dokunma ikinci kez sayılmasın).
     */
    public static synchronized String takeTap(Activity activity) {
        if (activity == null) return null;
        Intent in = activity.getIntent();
        Bundle ex = in != null ? in.getExtras() : null;
        if (ex == null || !ex.containsKey("google.message_id")) return null;
        String kind = ex.getString("kind");
        in.removeExtra("google.message_id");
        in.removeExtra("kind");
        return kind;
    }
}
