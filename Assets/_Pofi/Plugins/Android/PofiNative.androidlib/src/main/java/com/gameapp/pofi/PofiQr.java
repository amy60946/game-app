package com.gameapp.pofi;

import android.app.Activity;
import android.content.Context;

import com.google.android.gms.common.ConnectionResult;
import com.google.android.gms.common.GoogleApiAvailability;
import com.google.mlkit.vision.barcode.common.Barcode;
import com.google.mlkit.vision.codescanner.GmsBarcodeScannerOptions;
import com.google.mlkit.vision.codescanner.GmsBarcodeScanning;

/**
 * QR ile oyuna bağlanma, Android (iOS'taki PofiQrScan karşılığı; C#: Scripts/Runtime/Core/QrScanner.cs).
 * Google Play hizmetlerinin hazır QR okuyucusu açılır: kamera görüntüsü Play hizmetlerinde kalır, uygulamaya yalnız okunan metin
 * gelir; uygulama kamera izni istemez. Play hizmetleri yoksa available() false, giriş ekranı kod kutusuyla kalır.
 */
public final class PofiQr {
    /** reason: null (okundu) | "cancel" | "failed" */
    public interface Callback { void onResult(String text, String reason); }

    private PofiQr() {}

    public static boolean available(Context ctx) {
        try {
            return GoogleApiAvailability.getInstance().isGooglePlayServicesAvailable(ctx) == ConnectionResult.SUCCESS;
        } catch (Throwable t) {
            return false;
        }
    }

    public static void scan(final Activity activity, final Callback cb) {
        if (activity == null) { cb.onResult(null, "failed"); return; }
        activity.runOnUiThread(() -> {
            try {
                GmsBarcodeScannerOptions options = new GmsBarcodeScannerOptions.Builder()
                        .setBarcodeFormats(Barcode.FORMAT_QR_CODE)
                        .build();
                GmsBarcodeScanning.getClient(activity, options).startScan()
                        .addOnSuccessListener(b -> cb.onResult(b.getRawValue(), b.getRawValue() == null ? "failed" : null))
                        .addOnCanceledListener(() -> cb.onResult(null, "cancel"))
                        .addOnFailureListener(e -> cb.onResult(null, "failed"));
            } catch (Throwable t) {
                cb.onResult(null, "failed");
            }
        });
    }
}
