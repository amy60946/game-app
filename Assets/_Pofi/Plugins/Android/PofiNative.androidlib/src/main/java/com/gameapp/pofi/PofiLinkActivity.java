package com.gameapp.pofi;

import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;

/**
 * pofiadasi://baglan?kod=… bağlantısı (telefonun kendi kamerasıyla Moyo'daki QR okutulunca). Görünmez ara etkinlik: bağlantıyı
 * oyunun ana etkinliğine iletir ve kapanır; C# tarafı Application.deepLinkActivated / absoluteURL ile okur (Core/QrScanner.cs
 * DeepLink: kod yalnız giriş kutusuna yazılır, giriş kendiliğinden başlamaz). Unity'nin etkinlik türünden (Activity / GameActivity)
 * bağımsız olsun diye ana etkinliğin manifestine dokunulmaz.
 */
public final class PofiLinkActivity extends Activity {
    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        Intent src = getIntent();
        Intent launch = getPackageManager().getLaunchIntentForPackage(getPackageName());
        if (launch != null && src != null && src.getData() != null) {
            launch.setAction(Intent.ACTION_VIEW);
            launch.setData(src.getData());
            launch.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_SINGLE_TOP);
            startActivity(launch);
        }
        finish();
    }
}
