using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Yüzen joystick'in tabanı (Moyo Oyun 6, kullanıcı 30 Kasım 2026: "yürüme efor gerektiriyor, parmağın ekranın ortasına
    /// kadar kaydığı durumlar yaşadım"). İki kural:
    /// (1) <see cref="Follow"/>: parmak tabandan yarıçapın <see cref="Slack"/> katından fazla uzaklaşınca taban parmağı izler;
    /// parmak nereye kayarsa kaysın taban hemen dibinde kalır, küçük bir ters hareket yönü hemen değiştirir.
    /// (2) <see cref="Realign"/>: joystick yönü dokunuş başındaki kamera yönüne kilitlidir (kamera arkaya dönerken Okti'nin yolu
    /// kaymasın, dönme döngüsü olmasın). Kamera Okti'nin arkasına yerleşince bu kilit ekranla uyuşmaz olur (Okti ekranda yukarı
    /// yürürken parmak sağda durur; çocuk "yukarı"ya itince Okti yana döner). Kamera yerleştiği anda kilit yeniden kurulur:
    /// tutulan yön "yukarı = ileri" sayılır, taban parmağın altına kayar. Okti'nin gittiği yön değişmez; bundan sonra parmağı
    /// sola çekmek ekranda sola döndürür.
    /// Ekran koordinatı: x sağa, y yukarı. Açı: derece, ekranda "yukarı"dan saat yönüne (Unity yaw ile aynı yön).
    /// </summary>
    public static class StickAnchor
    {
        public const float Slack = 1.15f;
        /// <summary>Kamera Okti'nin arkasına bu kadar yaklaşınca yerleşmiş sayılır (°).</summary>
        public const float SettleDeg = 6f;
        /// <summary>Joystick'in dünya yönü kamera yönüyle bu kadar örtüşmeli (°): Okti gerçekten tutulan yöne yürüyor.</summary>
        public const float AlignDeg = 10f;
        /// <summary>Parmak ekranda "yukarı"dan en az bu kadar sapmışsa hizalanır (°); azsa gerek yok.</summary>
        public const float MinOffDeg = 10f;
        /// <summary>Parmak tabana bundan yakınsa (yarıçapın katı) hizalanmaz: yön belirsiz.</summary>
        public const float MinPush = 0.35f;

        /// <summary>Taban parmağı izler. Dönen: yeni taban merkezi.</summary>
        public static (float x, float y) Follow(float baseX, float baseY, float fingerX, float fingerY, float radius)
        {
            var dx = fingerX - baseX; var dy = fingerY - baseY;
            var mag = (float)Math.Sqrt(dx * dx + dy * dy);
            var max = radius * Slack;
            if (mag <= max || mag < 0.001f) return (baseX, baseY);
            return (fingerX - dx / mag * max, fingerY - dy / mag * max);
        }

        /// <summary>Joystick'in dünya yönü (°): kilit yönü + parmağın ekrandaki açısı.</summary>
        public static float WorldYaw(float stickYaw, float baseX, float baseY, float fingerX, float fingerY) =>
            stickYaw + (float)(Math.Atan2(fingerX - baseX, fingerY - baseY) * 180.0 / Math.PI);

        /// <summary>
        /// Kamera Okti'nin arkasına yerleştiyse kilidi yeniden kurar. <paramref name="minBaseY"/>: tabanın inebileceği en alt yer
        /// (ekranın altına kaçarsa çocuk geri dönemez; yer yoksa hizalanmaz). Dönen: hizalandı mı (kilit yönü ve taban değişti).
        /// </summary>
        public static bool Realign(float camYaw, float heading, ref float stickYaw, ref float baseX, ref float baseY,
            float fingerX, float fingerY, float radius, float minBaseY)
        {
            var dx = fingerX - baseX; var dy = fingerY - baseY;
            var mag = (float)Math.Sqrt(dx * dx + dy * dy);
            if (radius <= 0f || mag < radius * MinPush) return false;
            var off = (float)(Math.Atan2(dx, dy) * 180.0 / Math.PI);
            if (Math.Abs(off) < MinOffDeg) return false;
            if (Math.Abs(FollowCam.DeltaAngle(camYaw, heading)) > SettleDeg) return false;
            var world = stickYaw + off;
            if (Math.Abs(FollowCam.DeltaAngle(camYaw, world)) > AlignDeg) return false;
            var m = Math.Min(mag, radius * Slack);
            if (fingerY - m < minBaseY) return false;
            stickYaw = world;            // "yukarı" tam olarak tutulan yön: Okti'nin yolu hiç oynamaz
            baseX = fingerX; baseY = fingerY - m;
            return true;
        }
    }
}
