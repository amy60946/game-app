using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Petin ayağında yumuşak temas gölgesi (kumsal görseli önünde: gerçek gölgeyi alacak zemin yok, pet havada durmasın).
    /// Yere yatık, ışıksız saydam yüzey (Pofi/Sprite); boyunu Stage petin ölçeğine ve zıplamasına göre ayarlar.
    /// </summary>
    public static class ContactShadow
    {
        private static Texture2D _tex;

        public static Transform Create(Transform parent)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "ContactShadow";
            q.transform.SetParent(parent, false);
            q.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // yüzü yukarı
            var r = q.GetComponent<MeshRenderer>();
            var m = InkHeart.SpriteMat(Tex());
            m.renderQueue = 3001;   // uzak kumsal görselinden (3000) sonra çizilsin
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return q.transform;
        }

        /// <summary>Ortası koyu, kenarı tamamen sönen sıcak kahve elips (kumun gölge tonu).</summary>
        private static Texture2D Tex()
        {
            if (_tex != null) return _tex;
            const int n = 64;
            _tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "contact_shadow" };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var u = (x + 0.5f) / n * 2f - 1f; var v = (y + 0.5f) / n * 2f - 1f;
                var d = Mathf.Clamp01(u * u + v * v);
                var a = Mathf.Pow(1f - d, 1.8f) * 0.5f;
                px[y * n + x] = new Color(0.36f, 0.24f, 0.12f, a);
            }
            _tex.SetPixels32(px); _tex.Apply();
            return _tex;
        }
    }
}
