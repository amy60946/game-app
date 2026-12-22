package com.gameapp.pofi;

import android.Manifest;
import android.app.Activity;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.os.Bundle;

import com.google.zxing.client.android.Intents;
import com.google.zxing.integration.android.IntentIntegrator;
import com.google.zxing.integration.android.IntentResult;

/**
 * Görünmez ara etkinlik: kamera iznini ister, ZXing okuyucusunu (zxing-android-embedded, cihaz içi, ağ yok) açar, sonucu PofiQr'a
 * verir ve kapanır. Yalnız QR biçimi okunur; okuyucu görüntü kaydetmez (setBarcodeImageEnabled(false)), ses çalmaz.
 */
public final class PofiQrActivity extends Activity {
    private static final int PERMISSION_REQUEST = 4711;
    private boolean started;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        // süreç öldürülüp yeniden kurulduysa bekleyen istek yoktur: sessizce kapan
        if (PofiQr.pending == null) { finish(); return; }
        if (state != null) { started = state.getBoolean("started"); return; }
        if (checkSelfPermission(Manifest.permission.CAMERA) == PackageManager.PERMISSION_GRANTED) open();
        else requestPermissions(new String[] { Manifest.permission.CAMERA }, PERMISSION_REQUEST);
    }

    @Override
    protected void onSaveInstanceState(Bundle out) {
        super.onSaveInstanceState(out);
        out.putBoolean("started", started);
    }

    @Override
    public void onRequestPermissionsResult(int requestCode, String[] permissions, int[] results) {
        if (requestCode != PERMISSION_REQUEST) return;
        if (results.length > 0 && results[0] == PackageManager.PERMISSION_GRANTED) open();
        else done(null, "denied");
    }

    private void open() {
        try {
            started = true;
            new IntentIntegrator(this)
                    .setDesiredBarcodeFormats(IntentIntegrator.QR_CODE)
                    .setPrompt(PofiQr.title != null ? PofiQr.title : "")
                    .setBeepEnabled(false)
                    .setBarcodeImageEnabled(false)
                    .setOrientationLocked(false)
                    .initiateScan();
        } catch (Throwable t) {
            done(null, "failed");
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        IntentResult r = IntentIntegrator.parseActivityResult(requestCode, resultCode, data);
        if (r == null) { super.onActivityResult(requestCode, resultCode, data); return; }
        String text = r.getContents();
        // okuyucunun kendi izin reddi de boş sonuç döner: iOS'taki gibi "denied"
        boolean noPermission = data != null && data.getBooleanExtra(Intents.Scan.MISSING_CAMERA_PERMISSION, false);
        done(text, text != null ? null : noPermission ? "denied" : "cancel");
    }

    @Override
    protected void onDestroy() {
        // sonuç vermeden kapanırsa bekleyen istek iptal sayılır (çift sonuç olmaz: finish yalnız bir kez iletir)
        if (isFinishing()) PofiQr.finish(null, "cancel");
        super.onDestroy();
    }

    private void done(String text, String reason) {
        PofiQr.finish(text, reason);
        finish();
        overridePendingTransition(0, 0);
    }
}
