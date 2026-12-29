using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Filmde taşınan eşya gerçekten elde durur (28 Aralık 2026): arkadaşın kolları eşyaya uzanır (iki kemikli çözüm), eşya da kolun
    /// yetiştiği yere çekilir. Yana taşınan eşya o taraftaki elde, önde taşınan iki el arasında. Kıskaç'ta eşya kıskacın ucuna oturur.
    /// Animasyon, yürüyüş yumuşatması ve FilmActor'dan sonra çalışır.
    /// </summary>
    [DefaultExecutionOrder(80)]
    public sealed class HandHold : MonoBehaviour
    {
        private sealed class Arm { public Transform A, B, C; public float W; public Vector3 Goal, Lay; public bool Want; }
        private readonly List<FilmActor> _items = new List<FilmActor>();
        private FilmActor _who; private Arm _r, _l; private Transform _clawR, _clawL;

        public static void Add(FilmActor who, Transform body, FilmActor item)
        {
            if (who == null || body == null || item == null || !item.Prop) return;
            var h = On(who, body); if (!h._items.Contains(item)) h._items.Add(item);
        }

        private void Find(Transform body)
        {
            var n = new Dictionary<string, Transform>();
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) { var k = t.name; var i = k.LastIndexOf(':'); if (i >= 0) k = k.Substring(i + 1); if (!n.ContainsKey(k)) n[k] = t; }
            Arm Of(string s) => n.TryGetValue(s + "Arm", out var a) && n.TryGetValue(s + "ForeArm", out var b) && n.TryGetValue(s + "Hand", out var c) ? new Arm { A = a, B = b, C = c } : null;
            Arm Stub(string s) => n.TryGetValue("arm_" + s, out var a) && n.TryGetValue("hand_" + s, out var c) ? new Arm { A = a, C = c } : null;      // adalının tek kemikli kolu
            _r = Of("Right"); _l = Of("Left"); if (_r == null || _l == null) { _r = Stub("r"); _l = Stub("l"); } n.TryGetValue("claw_r", out _clawR); n.TryGetValue("claw_l", out _clawL);
        }

        private void LateUpdate()
        {
            if (_who == null) return;
            if (_r != null) _r.Want = false; if (_l != null) _l.Want = false;
            for (var i = _items.Count - 1; i >= 0; i--)
            {
                var it = _items[i]; if (it == null || !it.RidesOn(_who)) { _items.RemoveAt(i); continue; }
                if (it.Off || _who.Off) continue;
                if (_r != null && _l != null) Carry(it); else if (_clawR != null && _clawL != null) Pinch(it);
            }
            Gesture(); Reach(_r); Reach(_l);
        }

        private FilmActor _touch; private Vector3 _point;
        private static HandHold On(FilmActor who, Transform body) { var h = who.GetComponent<HandHold>(); if (h == null) { h = who.gameObject.AddComponent<HandHold>(); h._who = who; h.Find(body); } return h; }
        /// <summary>Yakındaki kol öteki oyuncunun omzuna uzanır (kol kola oturmak); null bırakır.</summary>
        public static void Touch(FilmActor who, Transform body, FilmActor to) { if (who != null && body != null && (to != null || who.GetComponent<HandHold>() != null)) On(who, body)._touch = to; }
        /// <summary>Boştaki kol bir yönü gösterir; sıfır yön indirir.</summary>
        public static void Point(FilmActor who, Transform body, Vector3 dir) { if (who != null && body != null && (dir != Vector3.zero || who.GetComponent<HandHold>() != null)) On(who, body)._point = dir; }

        private void Gesture()
        {
            if (_r == null || _l == null || _who.Off) return;
            Arm busy = null;
            if (_touch != null && !_touch.Off)
            {
                var c = _touch.transform.position + Vector3.up * (_touch.Height * _touch.Puff * 0.62f);
                busy = (_r.A.position - c).sqrMagnitude < (_l.A.position - c).sqrMagnitude ? _r : _l;
                var d = busy.A.position - c; d.y = 0f; if (!busy.Want) { busy.Goal = c + d.normalized * (_touch.Height * _touch.Puff * 0.34f); busy.Want = true; }
            }
            if (_point == Vector3.zero) return;
            var arm = busy == _r ? _l : busy == _l ? _r : Vector3.Dot(_r.A.position - _l.A.position, _point) > 0f ? _r : _l;
            if (!arm.Want) { arm.Goal = arm.A.position + (_point + Vector3.up * 0.18f).normalized * (Len(arm) * 0.97f); arm.Want = true; }
        }

        /// <summary>Eşya ince bir yaprak mı (liste, sayfa, mektup, defter)? Öyleyse yarı eni.</summary>
        private static bool Sheet(FilmActor it, out float half)
        {
            half = 0f; var thick = 0f; var t = it.transform; var ax = t.right; var az = t.forward;
            foreach (var m in it.GetComponentsInChildren<MeshFilter>())
            {
                if (m.name == "Glow" || m.name == "Ring" || m.sharedMesh == null) continue; var mb = m.sharedMesh.bounds;
                for (var i = 0; i < 8; i++) { var w = m.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))) - t.position; half = Mathf.Max(half, Mathf.Abs(Vector3.Dot(w, ax))); thick = Mathf.Max(thick, Mathf.Abs(Vector3.Dot(w, az))); }
            }
            return half > 0.01f && thick < half * 0.45f;
        }
        /// <summary>Eşyanın kendi boyu; ışık hâlesi sayılmaz (28 Aralık 2026: hâleli taş ve kristal elden uzakta duruyordu).</summary>
        private static Bounds Size(FilmActor it)
        {
            var b = new Bounds(it.transform.position, Vector3.one * 0.1f); var ilk = true;
            foreach (var r in it.GetComponentsInChildren<MeshRenderer>()) { if (r.name == "Glow" || r.name == "Ring") continue; if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); }
            return b;
        }
        private static void Shift(FilmActor it, Vector3 by) { it.transform.position += by; it.At = it.transform.localPosition; if (it.Rider != null) it.HeldYaw = it.Rider.Yaw; }
        private static float Len(Arm a) => a.B == null ? Vector3.Distance(a.A.position, a.C.position) : Vector3.Distance(a.A.position, a.B.position) + Vector3.Distance(a.B.position, a.C.position);

        private void Carry(FilmActor it)
        {
            _r.Lay = _l.Lay = Vector3.zero; var b = Size(it); var fwd = Quaternion.Euler(0f, _who.Yaw, 0f) * Vector3.forward; var right = Vector3.Cross(Vector3.up, fwd);
            var chest = (_r.A.position + _l.A.position) * 0.5f; var side = it.RideSide; var reach = Mathf.Min(Len(_r), Len(_l)); var thick = Mathf.Min(b.extents.x, b.extents.z);
            if (Mathf.Abs(side) > 0.2f)
            {
                // tek elde: avuç belin önünde yana açık, eşya üstünde
                var arm = side > 0f ? _r : _l; var s = Mathf.Sign(side);
                var palm = arm.A.position + right * (s * reach * 0.30f) + fwd * (reach * 0.62f) - Vector3.up * (reach * 0.42f);
                arm.Goal = palm; arm.Want = true;
                Shift(it, Vector3.Lerp(b.center, Vector3.Lerp(arm.C.position, palm, arm.W) + Vector3.up * (b.extents.y * 0.75f) + fwd * (thick * 0.35f), 1f) - b.center); return;
            }
            if (_r.B == null)
            {
                // kısa, tek kemikli kollar göbeğin önüne yetişmez: eşya anlatılan yerde göğüs hizasında durur, iki kol kenarlarına uzanır
                var edge = Mathf.Max(b.extents.x, b.extents.z) * 0.8f; var up = Mathf.Clamp(b.center.y, chest.y - b.extents.y * 0.55f, chest.y) - b.center.y; Shift(it, Vector3.up * up); var mid = b.center + Vector3.up * up;
                var hand = Vector3.Dot(_r.A.position - _l.A.position, right) > 0f ? 1f : -1f; // kol dümdüz uzansa da eşyayı delmesin: eşya elin ucundan ileride durur, eller arkasından kavrar
                var len = Mathf.Max(Len(_r), Len(_l)) + _who.Height * 0.10f; var wideGap = edge - Vector3.Distance(_r.A.position, _l.A.position) * 0.5f; var need = Mathf.Sqrt(Mathf.Max(0f, len * len - wideGap * wideGap)); var have = Vector3.Dot(mid - chest, fwd);
                if (have < need) { Shift(it, fwd * (need - have)); mid += fwd * (need - have); }
                _r.Goal = mid + right * (edge * hand) - fwd * (thick + _who.Height * 0.06f); _l.Goal = mid - right * (edge * hand) - fwd * (thick + _who.Height * 0.06f); _r.Want = _l.Want = true; return;
            }
            // iki elde: eşya göğsün önünde, eller iki kenarında
            var wide = Mathf.Min(Mathf.Sqrt(b.extents.x * b.extents.x + b.extents.z * b.extents.z), reach * 0.8f); var y = Mathf.Clamp(b.center.y, chest.y - reach * 0.55f, chest.y + reach * 0.1f);
            var at = new Vector3(chest.x, y, chest.z) + fwd * (reach * 0.72f);
            Shift(it, at - b.center);
            if (Sheet(it, out var half))
            {
                // sayfa kameraya döner, gövde yana: bilek sayfanın arkasında kalır, yalnız parmaklar iki kenardan görünür; yazının önünden kol geçmez (28 Aralık 2026)
                var face = it.transform.forward; face.y = 0f; face.Normalize(); var along = Vector3.Cross(Vector3.up, face); var low = at - Vector3.up * (b.extents.y * 0.35f) - face * (_who.Height * 0.085f); var grip = Mathf.Max(half * 0.4f, half - _who.Height * 0.06f);
                Vector3 e1 = low + along * grip, e2 = low - along * grip; var straight = (_r.A.position - e1).magnitude + (_l.A.position - e2).magnitude <= (_r.A.position - e2).magnitude + (_l.A.position - e1).magnitude;
                _r.Goal = straight ? e1 : e2; _l.Goal = straight ? e2 : e1; _r.Lay = straight ? along : -along; _l.Lay = -_r.Lay; _r.Want = _l.Want = true; return;
            }
            if (wide < _who.Height * 0.17f)
            {
                // küçük eşya (Güneş Taşı, kristal) iki avucun İÇİNDE, üstte durur: yandaki el önünü kapatmaz (28 Aralık 2026)
                var cup = at - Vector3.up * (b.extents.y * 0.6f); Shift(it, cup + Vector3.up * (_who.Height * 0.035f + b.extents.y * 0.95f) - at);
                _r.Goal = cup + right * (_who.Height * 0.045f) - fwd * (_who.Height * 0.075f); _l.Goal = cup - right * (_who.Height * 0.045f) - fwd * (_who.Height * 0.075f); _r.Want = _l.Want = true; return;
            }
            _r.Goal = at + right * (wide * 0.85f) - fwd * (reach * 0.06f); _l.Goal = at - right * (wide * 0.85f) - fwd * (reach * 0.06f); _r.Want = _l.Want = true;
        }

        private void Pinch(FilmActor it)
        {
            if (Mathf.Abs(it.RideSide) <= 0.3f) return;
            var c = it.RideSide > 0f == Vector3.Dot(_clawR.position - _clawL.position, Quaternion.Euler(0f, _who.Yaw, 0f) * Vector3.right) > 0f ? _clawR : _clawL;
            var b = Size(it); var tip = c.position; var far = 0f;
            foreach (Transform k in c) { var d = (k.position - c.position).sqrMagnitude; if (d > far) { far = d; tip = k.position; } }
            var dir = tip - c.position; if (dir.sqrMagnitude < 1e-5f) dir = c.position - c.parent.position; dir = dir.normalized;
            // iri eşya (tencere kapağı) kenarından tutulur ve gövdenin yanında durur; küçük eşya kıskacın iki ucu arasında
            var big = Mathf.Max(b.extents.x, b.extents.z);
            if (big > _who.Height * 0.2f) { var away = it.transform.right; away.y = 0f; away.Normalize(); if (Vector3.Dot(away, c.position - _who.transform.position) < 0f) away = -away;      // kapağın yüzü kameraya bakar: kendi eni boyunca yana açılır, tutanın yüzü açık kalır
                Shift(it, c.position + away * (big * 0.9f) + Vector3.up * (b.extents.y * 0.45f) - b.center); return; }
            Shift(it, c.position + dir * (_who.Height * 0.17f + b.extents.y * 0.5f) - b.center);
        }

        private static void Reach(Arm m)
        {
            if (m == null) return;
            m.W = Mathf.MoveTowards(m.W, m.Want ? 1f : 0f, Time.deltaTime * 4f); if (m.W <= 0f) return;
            if (m.B == null)
            {
                Vector3 now = m.C.position - m.A.position, want = m.Goal - m.A.position; if (now.sqrMagnitude < 1e-6f || want.sqrMagnitude < 1e-6f) return;
                m.A.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, want), Mathf.SmoothStep(0f, 1f, m.W)) * m.A.rotation; return;
            }
            Vector3 a = m.A.position, b = m.B.position, c = m.C.position; float l1 = Vector3.Distance(a, b), l2 = Vector3.Distance(b, c); if (l1 < 1e-4f || l2 < 1e-4f) return;
            var k = Mathf.SmoothStep(0f, 1f, m.W); var to = Vector3.Lerp(c, m.Goal, k) - a; var d = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.985f); var dir = to.normalized;
            // dirsek: bugünkü dirseğin tarafına, hafif aşağı
            var pole = (b - a) + Vector3.down * (l1 * 0.6f * k); pole -= dir * Vector3.Dot(pole, dir); if (pole.sqrMagnitude < 1e-6f) return;
            var x = (l1 * l1 - l2 * l2 + d * d) / (2f * d); var e = a + dir * x + pole.normalized * Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            m.A.rotation = Quaternion.FromToRotation(b - a, e - a) * m.A.rotation;
            m.B.rotation = Quaternion.FromToRotation(m.C.position - m.B.position, a + dir * d - m.B.position) * m.B.rotation;
            if (m.Lay != Vector3.zero) m.C.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(m.C.position - m.B.position, m.Lay), k) * m.C.rotation;
        }
    }
}
