package com.gameapp.pofi;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import android.util.Log;
import android.security.keystore.KeyPermanentlyInvalidatedException;
import java.security.UnrecoverableKeyException;
import javax.crypto.AEADBadTagException;
import android.view.HapticFeedbackConstants;
import android.view.View;

import java.nio.charset.StandardCharsets;
import java.security.KeyStore;

import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/**
 * Pofi Adası Android yerel parçası. C# tarafı: Scripts/Runtime/Core/AndroidSecureStore.cs, Audio/Haptics.cs.
 *  - Titreşim: iOS'taki UIImpactFeedbackGenerator karşılığı; izin istemez (sistem "dokunma titreşimi" ayarına uyar).
 *  - Güvenli saklama: oturum belirteci Android Keystore'daki AES-256-GCM anahtarıyla şifrelenip uygulamanın özel
 *    SharedPreferences dosyasında tutulur. Anahtar cihazdan çıkmaz; yedeklemeyle başka cihaza geçmez.
 */
public final class PofiNative {
    private static final String KEY_ALIAS = "pofi_secure_store";
    private static final String PREFS = "pofi_secure";
    private static final int IV_LEN = 12;
    private static final int TAG_BITS = 128;

    private PofiNative() {}

    // ---- Titreşim ----

    public static void haptic(final Activity activity, final boolean strong) {
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            View v = activity.getWindow() != null ? activity.getWindow().getDecorView() : null;
            if (v == null) return;
            v.performHapticFeedback(strong ? HapticFeedbackConstants.CONTEXT_CLICK : HapticFeedbackConstants.KEYBOARD_TAP);
        });
    }

    // ---- Güvenli saklama ----

    private static final int READ_RETRIES = 3;
    private static final String SPARE = ".okunamayan";      // GameBootstrap.SpareSave ile aynı

    public static synchronized boolean hasRecord(Context ctx, String key) {
        return prefs(ctx).contains(key);
    }

    public static synchronized String get(Context ctx, String key) {
        for (int attempt = 0; ; attempt++) {
            String value = read(ctx, key);
            // Anahtar deposu kısa süre yanıt vermeyebilir (güncelleme, açılış anı): kayıt duruyorsa birkaç kez daha denenir.
            if (value != null || attempt >= READ_RETRIES || !prefs(ctx).contains(key)) {
                if (value == null) keepUnread(ctx, key);
                return value;
            }
            try {
                Thread.sleep(80L);
            } catch (InterruptedException stop) {
                Thread.currentThread().interrupt();
                return null;
            }
        }
    }

    /** Okunamayan oyun kaydının şifreli hâli kopyalanır: üstüne yeni kayıt yazılsa da okunabildiği gün geri gelir (SaveMend.Open). */
    private static void keepUnread(Context ctx, String key) {
        String stored = prefs(ctx).getString(key, null);
        String spare = key + SPARE;
        if (stored == null || !key.startsWith("pofi.save.") || key.endsWith(SPARE) || prefs(ctx).contains(spare)) return;
        prefs(ctx).edit().putString(spare, stored).commit();
    }

    private static String read(Context ctx, String key) {
        String stored = prefs(ctx).getString(key, null);
        if (stored == null) return null;
        try {
            byte[] all;
            try {
                all = Base64.decode(stored, Base64.NO_WRAP);
            } catch (IllegalArgumentException malformed) {
                return discardCorrupt(ctx, key, "Base64");
            }
            if (all.length < IV_LEN + TAG_BITS / 8) return discardCorrupt(ctx, key, "eksik veri");
            Cipher c = Cipher.getInstance("AES/GCM/NoPadding");
            c.init(Cipher.DECRYPT_MODE, secretKey(), new GCMParameterSpec(TAG_BITS, all, 0, IV_LEN));
            byte[] plain = c.doFinal(all, IV_LEN, all.length - IV_LEN);
            return new String(plain, StandardCharsets.UTF_8);
        } catch (Exception e) {
            for (Throwable cause = e; cause != null; cause = cause.getCause()) {
                if (cause instanceof KeyPermanentlyInvalidatedException ||
                    cause instanceof UnrecoverableKeyException || cause instanceof AEADBadTagException) {
                    return discardCorrupt(ctx, key, cause.getClass().getSimpleName());
                }
            }
            // Geçici veya bilinmeyen hatada kaydı koru.
            Log.w("Pofi", "Güvenli kayıt okunamadı, korundu: " + e.getClass().getSimpleName());
            return null;
        }
    }

    private static String discardCorrupt(Context ctx, String key, String reason) {
        Log.w("Pofi", "Kalıcı çözme hatası, güvenli kayıt siliniyor: " + reason);
        prefs(ctx).edit().remove(key).apply();
        return null;
    }

    public static synchronized boolean set(Context ctx, String key, String value) {
        try {
            Cipher c = Cipher.getInstance("AES/GCM/NoPadding");
            c.init(Cipher.ENCRYPT_MODE, secretKey());
            byte[] iv = c.getIV();
            byte[] enc = c.doFinal(value.getBytes(StandardCharsets.UTF_8));
            byte[] all = new byte[iv.length + enc.length];
            System.arraycopy(iv, 0, all, 0, iv.length);
            System.arraycopy(enc, 0, all, iv.length, enc.length);
            return prefs(ctx).edit().putString(key, Base64.encodeToString(all, Base64.NO_WRAP)).commit();
        } catch (Exception e) {
            return false;
        }
    }

    public static synchronized void delete(Context ctx, String key) {
        if (!prefs(ctx).edit().remove(key).commit()) {
            throw new IllegalStateException("Güvenli kayıt silinemedi.");
        }
    }

    private static SharedPreferences prefs(Context ctx) {
        return ctx.getApplicationContext().getSharedPreferences(PREFS, Context.MODE_PRIVATE);
    }

    private static SecretKey secretKey() throws Exception {
        KeyStore ks = KeyStore.getInstance("AndroidKeyStore");
        ks.load(null);
        KeyStore.Entry entry = ks.getEntry(KEY_ALIAS, null);
        if (entry instanceof KeyStore.SecretKeyEntry) return ((KeyStore.SecretKeyEntry) entry).getSecretKey();
        KeyGenerator gen = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, "AndroidKeyStore");
        gen.init(new KeyGenParameterSpec.Builder(KEY_ALIAS, KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
            .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
            .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
            .setKeySize(256)
            .build());
        return gen.generateKey();
    }
}
