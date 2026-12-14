# Moyo Oyun Android günlüğü

Yalnız Android. En yeni üstte.

- 2026-12-14 · **Android işi oyunun en güncel koluna taşındı.** Depo varsayılan dalı (`claude/zen-noether-nlt3wm`) en güncel oyunun 376 commit gerisindeydi; en güncel hâl `claude/stoic-cannon-zxjgma` (TestFlight 43, 3 Aralık 2026). Android değişiklikleri onun üstüne alındı (bu dal); çakışmalar: `SecureStoreFactory` artık iOS'ta Keychain'li `SecureStore`'u, Android'de `AndroidSecureStore`'u verir; geri düğmesi (`NavBar`) yeni çarpı düğmesiyle `AppFlow.BackTarget` kuralını kullanır; Haptics'te ses oturumu yeni hâliyle. Kullanıcı emülatördeki oyunun eski olduğunu fark etti. Oyun penceresinin dalına yazılmadı; birleştirme Oyun penceresi / kullanıcı kararı.
- 2026-12-14 · Yeni derleme (CI 49175624397, `pofi-adasi-android`): geri tuşu; mantık ve Unity testleri geçti.
- 2026-12-14 · Varsayılan dalla eşitlendi. Android geri tuşu (`Core/AndroidBack.cs`): ekrandaki geri düğmesinin kuralı `AppFlow.BackTarget` (birim testli; `ScreenBase.NavBar` da onu kullanır), açık kutu varsa dokunmaz, adada uygulamayı arka plana alır.
- 2026-12-12 · **İlk Android deneme APK'sı hazır** (CI 48955178469, artifact `pofi-adasi-android`, 71 MB, `com.gameapp.oyun`; imza secret'ları bu depoda yok, deneme anahtarıyla). Emülatörde denenecek.
- 2026-12-12 · İlk Android derlemesi (CI 48953589223) C# derlemesinde düştü: `AndroidJavaClass` için `com.unity.modules.androidjni` paketi eksikti; `Packages/manifest.json`'a eklendi. Not: bu daldaki her CI çalışması WebGL önizlemesini (`webgl-preview` dalı) bu daldan yeniden yazıyor; WebGL davranışı aynı (Android kodu `#if UNITY_ANDROID` içinde).
- 2026-12-11 · Paket adları kullanıcı kararıyla: `com.parentapp.ebeveyn` (Moyo), `com.clinicapp.uzman` (Moyo Mercek, iOS ile aynı), `com.gameapp.oyun` (Moyo Oyun; Java paketi de `com.gameapp.pofi`). Play'de ilk yüklemeden sonra değişmez.
- 2026-12-11 · Başlangıç kodu: imzalı AAB, IL2CPP + ARM64, titreşim, şifreli saklama.
