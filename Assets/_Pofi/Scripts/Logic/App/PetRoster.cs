using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.Data;
using Pofi.Logic.State;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Seçilebilir arkadaşlar: Okti, Çıt, Seki, Tını, Kömür (23 Aralık 2026, kullanıcı). Emekli pete sahip eski kayıt Okti'ye geçer;
    /// eşyaları ve ilerlemesi korunur. Çocuk ad yazmaz (gerçek adını yazmasın): ad karakterin kendi adıdır.
    /// </summary>
    public static class PetRoster
    {
        /// <summary>Metinlerin yazıldığı ad ve sesli okuma kayıtlarındaki ad.</summary>
        public const string Name = "Okti";

        /// <summary>
        /// Oyuna ilk kez giren çocuğun gördüğü ilk arkadaş: Seki (24 Aralık 2026, kullanıcı). Giriş ekranı, giriş filmi, yükleme görselleri
        /// ve seçim ekranı onunla açılır; öteki arkadaşlar da seçilebilir. Eski kayıtların arkadaşı değişmez.
        /// </summary>
        public const string FirstId = "pet_15";
        /// <summary>Giriş filminde kumsala gelen arkadaş (resimdeki): <see cref="FirstId"/>'nin adı.</summary>
        public const string FirstName = "Seki";

        /// <summary>Seçim ekranındaki sıra: önce <see cref="FirstId"/>, sonra ötekiler veri sırasıyla.</summary>
        public static List<PetSpeciesDef> PickList(GameData data) => data.ActivePets.OrderBy(p => p.Id == FirstId ? 0 : 1).ToList();

        /// <summary>Karakterin kendi adı; bilinmeyen ya da emekli pette <see cref="Name"/>.</summary>
        public static string NameOf(string petId, GameData data)
        {
            var d = string.IsNullOrEmpty(petId) ? null : data?.Pet(petId);
            return d == null || d.Retired || string.IsNullOrEmpty(d.Name) ? Name : d.Name;
        }

        /// <summary>Kaydı geçirir; değiştiyse true (çağıran kaydeder).</summary>
        public static bool Migrate(GameState s, GameData data)
        {
            if (s == null || data == null || string.IsNullOrEmpty(s.PetId)) return false;
            var cur = data.Pet(s.PetId);
            if (cur != null && !cur.Retired) return false;
            var next = data.ActivePets.FirstOrDefault();
            if (next == null || next.Id == s.PetId) return false;
            s.PetId = next.Id;
            return true;
        }

        /// <summary>
        /// Yüklemede: pet seçilmiş kayıtta ad karakterin kendi adı olur (eski kayıtta çocuğun verdiği ad da). Ad hiç konmamışsa
        /// (eski akışta ad ekranında kalmış) <paramref name="starter"/> hoş geldin hediyesi de verilir. Değiştiyse true (çağıran kaydeder).
        /// </summary>
        public static bool FixName(GameState s, StarterKit starter = null, GameData data = null)
        {
            if (s == null || string.IsNullOrEmpty(s.PetId)) return false;
            var name = NameOf(s.PetId, data);
            if (s.PetName == name) return false;
            var unnamed = string.IsNullOrEmpty(s.PetName);
            s.PetName = name;
            if (unnamed && starter != null && data != null) starter.GiveOnce(s, data);
            return true;
        }
    }
}
