package com.gameapp.pofi;

import android.Manifest;
import android.app.Activity;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.os.Bundle;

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
        done(text, text != null ? null : "cancel");
    }

    private void done(String text, String reason) {
        PofiQr.finish(text, reason);
        finish();
        overridePendingTransition(0, 0);
    }
}
