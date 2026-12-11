package com.gameapp.pofi;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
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

    public static synchronized String get(Context ctx, String key) {
        String stored = prefs(ctx).getString(key, null);
        if (stored == null) return null;
        try {
            byte[] all = Base64.decode(stored, Base64.NO_WRAP);
            Cipher c = Cipher.getInstance("AES/GCM/NoPadding");
            c.init(Cipher.DECRYPT_MODE, secretKey(), new GCMParameterSpec(TAG_BITS, all, 0, IV_LEN));
            byte[] plain = c.doFinal(all, IV_LEN, all.length - IV_LEN);
            return new String(plain, StandardCharsets.UTF_8);
        } catch (Exception e) {
            // Anahtar silinmiş (ör. ekran kilidi değişti, uygulama verisi yedekten döndü): değer okunamaz, oturum yeniden açılır
            prefs(ctx).edit().remove(key).apply();
            return null;
        }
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
        prefs(ctx).edit().remove(key).commit();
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
