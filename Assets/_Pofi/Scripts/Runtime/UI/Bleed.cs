using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Güvenli alanın içindeki karartma ekranın kenarına kadar uzar (26 Aralık 2026: çentikli iPhone'da pencerenin arkasındaki karartma iki yanda
    /// kesiliyor, ekranda dikdörtgen gibi duruyordu). Yerleşim değişmez, yalnız çizilen yüz ve dokunma alanı büyür; doku kenarda aynen sürer.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class Bleed : BaseMeshEffect
    {
        private Vector4 _pad, _sides = Vector4.one; private static readonly Vector3[] W = new Vector3[4]; private readonly List<UIVertex> _v = new List<UIVertex>();

        public static void On(Graphic g) { if (g != null && g.GetComponent<Bleed>() == null) g.gameObject.AddComponent<Bleed>(); }

        /// <summary>Ekranın üst ya da alt kenarına yapışan sinema bandı: iki yana ve yalnız kendi kenarına uzar.</summary>
        public static void Edge(Graphic g, bool top) { if (g == null) return; On(g); g.GetComponent<Bleed>()._sides = new Vector4(1f, top ? 0f : 1f, 1f, top ? 1f : 0f); }

        /// <summary>Kendi alanı da ekranı kaplasın: çocukları ona göre yerleşen fonlar (Okti'nin masası).</summary>
        public static void Fit(RectTransform rt) { if (rt != null && rt.GetComponent<BleedFit>() == null) rt.gameObject.AddComponent<BleedFit>(); }

        /// <summary>Dikdörtgenin ekran kenarlarına uzaklığı (sol, alt, sağ, üst), kendi ölçüsünde. Ölçek sıfırsa (pencere büyürken) yanıt yok.</summary>
        internal static bool Pad(RectTransform rt, Canvas canvas, out Vector4 pad)
        {
            pad = Vector4.zero; if (rt == null || canvas == null) return false; var s = rt.lossyScale; if (Mathf.Abs(s.x) < 1e-5f || Mathf.Abs(s.y) < 1e-5f) return false;
            ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(W); var a = rt.InverseTransformPoint(W[0]); var b = rt.InverseTransformPoint(W[2]); var r = rt.rect;
            pad = new Vector4(Mathf.Max(0f, r.xMin - a.x), Mathf.Max(0f, r.yMin - a.y), Mathf.Max(0f, b.x - r.xMax), Mathf.Max(0f, b.y - r.yMax)); return true;
        }

        private void LateUpdate()
        {
            if (graphic == null || !Pad(graphic.rectTransform, graphic.canvas, out var p)) return;
            var r = graphic.rectTransform.rect; p = r.width < 1f || r.height < 1f ? Vector4.zero : Vector4.Scale(p, _sides);      // kapanmış bant dokunuşu da tutmaz
            if ((p - _pad).sqrMagnitude < 0.25f) return;
            _pad = p; graphic.raycastPadding = -p; graphic.SetVerticesDirty();
        }

        protected override void OnDisable() { _pad = Vector4.zero; if (graphic != null) graphic.raycastPadding = Vector4.zero; base.OnDisable(); }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || _pad == Vector4.zero || vh.currentVertCount != 4) return;
            var r = graphic.rectTransform.rect; if (r.width < 1f || r.height < 1f) return; _v.Clear(); var v = new UIVertex(); vh.PopulateUIVertex(ref v, 0); var lo = v; vh.PopulateUIVertex(ref v, 2); var hi = v;
            if (Mathf.Abs(hi.position.x - lo.position.x) < 1e-3f || Mathf.Abs(hi.position.y - lo.position.y) < 1e-3f) return;
            var du = (hi.uv0.x - lo.uv0.x) / (hi.position.x - lo.position.x); var dv = (hi.uv0.y - lo.uv0.y) / (hi.position.y - lo.position.y); var mid = r.center;
            for (var i = 0; i < 4; i++)
            {
                vh.PopulateUIVertex(ref v, i); var dx = v.position.x < mid.x ? -_pad.x : _pad.z; var dy = v.position.y < mid.y ? -_pad.y : _pad.w;
                v.position += new Vector3(dx, dy, 0f); v.uv0 = new Vector4(v.uv0.x + dx * du, v.uv0.y + dy * dv, v.uv0.z, v.uv0.w); vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary><see cref="Bleed.Fit"/>: güvenli alandaki fonun kendisi ekran kadar olur.</summary>
    public sealed class BleedFit : MonoBehaviour
    {
        private void OnEnable() => LateUpdate();

        private void LateUpdate()
        {
            var rt = (RectTransform)transform; var parent = rt.parent as RectTransform; if (parent == null) return;
            if (!Bleed.Pad(parent, GetComponentInParent<Canvas>(), out var p)) return; var min = new Vector2(-p.x, -p.y); var max = new Vector2(p.z, p.w);
            if ((rt.offsetMin - min).sqrMagnitude + (rt.offsetMax - max).sqrMagnitude > 0.25f) { rt.offsetMin = min; rt.offsetMax = max; }
        }
    }
}
