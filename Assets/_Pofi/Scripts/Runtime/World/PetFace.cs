using System.Collections.Generic;
using Pofi.Logic.Pet;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Karakterin yüzü (24 Aralık 2026, beş karakter): göz kapağı, kaş, bakış ve ağız biçimleri oynayan klibin yüz eğrisini izler. Klipler
    /// birbirine geçerken yüz de aynı ağırlıkla karışır. Eğri dosyası olmayan eski petlere eklenmez.
    /// </summary>
    public sealed class PetFace : MonoBehaviour
    {
        private static readonly Dictionary<string, FaceTrack> Tracks = new Dictionary<string, FaceTrack>();
        private FaceTrack _t; private Animation _anim; private SkinnedMeshRenderer _body; private int[] _index; private float[] _now;
        private int _l5, _l0, _r5, _r0, _smile;   // kapak biçimleri: yarı ve tam (sol, sağ), gülerken kapalı
        private readonly List<AnimationState> _states = new List<AnimationState>();
        private readonly List<string> _names = new List<string>();

        /// <summary>Modelin yüz eğrisi (yoksa null). Dosya bir kez okunur.</summary>
        public static FaceTrack Track(string model)
        {
            if (string.IsNullOrEmpty(model)) return null;
            if (Tracks.TryGetValue(model, out var t)) return t;
            var a = Resources.Load<TextAsset>("Pets/" + model + "/" + model + "_yuz");
            return Tracks[model] = a != null ? FaceTrack.Parse(a.text) : null;
        }

        public static void Add(GameObject go, string model, Animation anim)
        {
            var t = Track(model); if (t == null) return;
            SkinnedMeshRenderer body = null;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.sharedMesh != null && r.sharedMesh.blendShapeCount > 0) body = r;
            if (body == null) return;
            var f = go.AddComponent<PetFace>(); f._t = t; f._anim = anim; f._body = body; f._now = new float[t.Shapes.Length]; f._index = new int[t.Shapes.Length];
            for (var i = 0; i < t.Shapes.Length; i++)
            {
                f._index[i] = -1;
                for (var k = 0; k < body.sharedMesh.blendShapeCount; k++)
                { var n = body.sharedMesh.GetBlendShapeName(k); if (n == t.Shapes[i] || n.EndsWith("." + t.Shapes[i])) { f._index[i] = k; break; } }
            }
            int At(string n) => System.Array.IndexOf(t.Shapes, n);
            f._l5 = At("kL5"); f._l0 = At("kL0"); f._r5 = At("kR5"); f._r0 = At("kR0"); f._smile = At("gulK");
            foreach (AnimationState s in anim) { f._states.Add(s); f._names.Add(s.name); }   // ad her okunuşta bellek ayırır: bir kez al
        }

        private void LateUpdate()
        {
            if (_anim == null || _body == null || !_body.isVisible) return;
            var sum = 0f; for (var i = 0; i < _now.Length; i++) _now[i] = 0f;
            for (var k = 0; k < _states.Count; k++)
            {
                var s = _states[k];
                if (s == null || !s.enabled || s.weight < 0.01f) continue;
                if (_t.Add(_names[k], s.time, s.wrapMode == WrapMode.Loop, s.weight, _now)) sum += s.weight;
            }
            if (sum < 0.01f) return;
            for (var i = 0; i < _now.Length; i++) _now[i] = Mathf.Clamp(_now[i] / sum, 0f, 100f);
            Lid(_l5, _l0); Lid(_r5, _r0);
            for (var i = 0; i < _now.Length; i++) if (_index[i] >= 0) _body.SetBlendShapeWeight(_index[i], _now[i]);
        }

        /// <summary>Kapak düz çizgide değil, gözün üstünde yayda iner; gülen kapalı gözde (gulK) üst kapak yarı yola iner, alt kapak kalkar.</summary>
        private void Lid(int half, int shut)
        {
            if (half < 0 || shut < 0 || _index[half] < 0 || _index[shut] < 0) return;
            var smile = _smile >= 0 && _index[_smile] >= 0 ? _now[_smile] : 0f;
            FaceTrack.Lid((_now[half] * 0.5f + _now[shut] + smile * 0.5f) / 100f, out var h, out var s, _t.LidArc);
            _now[half] = h * 100f - smile; _now[shut] = s * 100f;
        }
    }
}
