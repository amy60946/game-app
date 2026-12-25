using System.Collections.Generic;
using Pofi.Logic.App;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Tüylü arkadaşın (Çıt, Tını, Kömür) kürkü (26 Aralık 2026): gövdenin tüylü yüzleri ağın ikinci bölümüdür (PofiArtImporter, _tuy.bytes);
    /// fazladan her malzeme o bölümü bir kat daha dışarıda yeniden çizer (Pofi/Fur), deri bir kez hesaplanır. Uzakta ve hafif görüntüde kat azalır.
    /// </summary>
    public sealed class FurLayers : MonoBehaviour
    {
        /// <summary>Tüyün boyu (m): harita 1 iken, 1,75 m'lik pette.</summary>
        public const float Length = 0.026f;
        private static readonly int[] Counts = { 14, 9, 5 };
        private static readonly int BoyId = Shader.PropertyToID("_Boy");
        private static readonly Dictionary<string, Material[]> Sets = new Dictionary<string, Material[]>();
        private SkinnedMeshRenderer _body; private Material _skin; private string _tex; private MaterialPropertyBlock _mpb; private int _tier = -1; private float _boy = -1f;

        public static bool Has(SkinnedMeshRenderer body) => body != null && body.GetComponent<FurLayers>() != null;

        public static void Add(GameObject go, string texBase)
        {
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null || r.sharedMesh.subMeshCount < 2) continue;
                if (Layers(texBase, 0) == null) return;
                var f = r.gameObject.AddComponent<FurLayers>(); f._body = r; f._skin = r.sharedMaterial; f._tex = texBase; f._mpb = new MaterialPropertyBlock(); f.Refresh();
            }
        }

        /// <summary>Kat malzemelerinin kaydı unutulur; ekrandaki arkadaşın malzemeleri çizicisinde durur, ötekiler bellekten kalkar.</summary>
        public static void Forget() => Sets.Clear();

        private void LateUpdate() { if (_body != null && _body.isVisible) Refresh(); }

        private void Refresh()
        {
            var cam = Camera.main; var d = cam != null ? Vector3.Distance(cam.transform.position, _body.bounds.center) / Mathf.Max(0.2f, transform.lossyScale.y) : 0f;
            var near = (_tier == 0 ? 6.5f : 5.8f) * (ViewCare.Level == ViewQuality.Middle ? 0.6f : 1f);      // orta kademede (iPhone 13) en sık kat yalnız yakın planda
             var tier = d < near ? 0 : d < (_tier == 2 ? 13f : 15f) ? 1 : 2; if (ViewCare.Level <= ViewQuality.Light) tier = Mathf.Min(2, tier + 1);
            if (tier != _tier) { var set = Layers(_tex, tier); if (set == null) return; _tier = tier; set[0] = _skin; _body.sharedMaterials = set; }
            var boy = Length * Mathf.Abs(transform.root == transform ? 1f : Scale());
            if (Mathf.Abs(boy - _boy) > Length * 0.01f) { _boy = boy; _body.GetPropertyBlock(_mpb); _mpb.SetFloat(BoyId, boy); _body.SetPropertyBlock(_mpb); }
        }

        // modelin kökü ("<ad>_real") boyu 1,75 m'ye sığdırır: onun ölçeği petin gerçek büyüklüğüdür
        private Transform _root;
        private float Scale() { if (_root == null) { _root = transform; while (_root.parent != null && !_root.name.EndsWith("_real")) _root = _root.parent; } return _root.lossyScale.y; }

        /// <summary>[0] boş (gövdenin kendi malzemesi), sonra dipten uca katlar. Paylaşılır: yok edilmez.</summary>
        private static Material[] Layers(string texBase, int tier)
        {
            var n = Counts[tier]; var key = texBase + "/" + n; if (Sets.TryGetValue(key, out var set) && set[1] != null) return set;
            var map = Resources.Load<Texture2D>(texBase + "_kurk"); var color = Resources.Load<Texture2D>(texBase + "_basecolor"); var sh = Resources.Load<Shader>("Shaders/PofiFur"); if (map == null || color == null || sh == null) return null;
            set = new Material[n + 1];
            for (var i = 1; i <= n; i++) { var m = new Material(sh) { name = texBase + "_tuy" + i, renderQueue = 2600 + i }; m.SetTexture("_BaseMap", color); m.SetTexture("_KurkMap", map); m.SetFloat("_Kat", i / (float)n); set[i] = m; }
            Sets[key] = set; return set;
        }
    }
}
