using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Kıyıda deniz canlılığı (22 Aralık 2026): Okti denize yakınken ara sıra küçük balıklar sıçrar; fenerde ya da Mercan Koyu'nda tanışılan
    /// yunus, balina ve kaplumbağa artık adanın açığında da görünür. Oyunlardaki tanışma adaya taşınır; dokunma ya da görev yok, yalnız eşlik.
    /// </summary>
    public sealed class SeaLife : MonoBehaviour
    {
        private MapWorld _world;
        private System.Func<string, bool> _met;
        private System.Func<bool> _quiet;
        private float _wait = 7f;
        private bool _busy;
        private const float Sea = -0.05f;

        public void Init(MapWorld world, System.Func<string, bool> met, System.Func<bool> quiet) { _world = world; _met = met; _quiet = quiet; }

        /// <summary>Ayıklama: hemen bir gösteri (kind boşsa sıradaki).</summary>
        public string Now(string kind)
        {
            var at = Spot(true);
            if (!at.HasValue) return "deniz görünmüyor";
            StartCoroutine(Show(string.IsNullOrEmpty(kind) ? Pick() : kind, at.Value));
            return "tamam";
        }

        private void Update()
        {
            if (_world == null || _world.Walker == null || _busy || (_wait -= Time.deltaTime) > 0f) return;
            _wait = 3f;                                   // yer yoksa az sonra yeniden bakar
            if (_quiet != null && _quiet()) return;
            var at = Spot(false);
            if (!at.HasValue) return;
            _wait = Random.Range(16f, 34f);
            StartCoroutine(Show(Pick(), at.Value));
        }

        private string Pick()
        {
            var l = new List<string> { "fish" };
            foreach (var k in new[] { "dolphin", "whale", "turtle" }) if (_met != null && _met(k)) { l.Add(k); l.Add(k); }
            return l[Random.Range(0, l.Count)];
        }

        /// <summary>Kameranın baktığı yönde, 12–32 m uzakta açık su (ada yerel koordinatı).</summary>
        private Vector2? Spot(bool wide)
        {
            var cam = Camera.main; if (cam == null) return null;
            var p = _world.Walker.Position; var f = _world.transform.InverseTransformDirection(cam.transform.forward); var yaw = Mathf.Atan2(f.x, f.z);
            for (var i = 0; i < (wide ? 60 : 14); i++)
            {
                var a = yaw + Random.Range(-0.5f, 0.5f); var d = Random.Range(12f, 32f);
                var at = new Vector2(p.x + Mathf.Sin(a) * d, p.y + Mathf.Cos(a) * d); var ok = true;
                for (var k = 0; k < 5 && ok; k++) ok = _world.Terrain.Height(at.x + (k == 1 ? 3f : k == 2 ? -3f : 0f), at.y + (k == 3 ? 3f : k == 4 ? -3f : 0f)) < -0.5f;
                if (ok && !_world.Terrain.InLake(at.x, at.y)) return at;
            }
            return null;
        }

        private IEnumerator Show(string kind, Vector2 at)
        {
            _busy = true;
            var holder = new GameObject("sea_" + kind).transform; holder.SetParent(transform, false); holder.localPosition = new Vector3(at.x, Sea, at.y);
            // yandan görünsün: kameraya dik yönde yüzer
            var cam = Camera.main; var right = cam != null ? cam.transform.right : Vector3.right; right.y = 0f; right = right.normalized * (Random.value < 0.5f ? 1f : -1f);
            holder.rotation = Quaternion.LookRotation(right);
            var big = kind == "whale"; var size = big ? 2.4f : kind == "dolphin" ? 1.5f : kind == "turtle" ? 1.3f : 0.9f;
            var m = RealAssets.EnvScaled("sf_" + kind, holder, size);
            if (m == null) { Destroy(holder.gameObject); _busy = false; yield break; }
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (kind == "dolphin" || kind == "fish")
            {
                var hops = kind == "dolphin" ? 3 : 2; var len = kind == "dolphin" ? 4.2f : 1.5f; var high = kind == "dolphin" ? 1.9f : 0.8f; var dur = kind == "dolphin" ? 1.15f : 0.7f;
                for (var h = 0; h < hops; h++)
                {
                    var z0 = (h - hops * 0.5f) * len * 1.25f;
                    Ripple.Spawn(holder.TransformPoint(new Vector3(0f, 0.05f, z0)), size * 0.9f, 2, null);
                    for (var t = 0f; t < 1f; t += Time.deltaTime / dur)
                    {
                        var y = Mathf.Sin(t * Mathf.PI); m.localPosition = new Vector3(0f, y * high - 0.7f * size * (1f - y), z0 + t * len);
                        m.localRotation = Quaternion.Euler(-Mathf.Cos(t * Mathf.PI) * 52f, 0f, Mathf.Sin(t * 6f) * 5f);
                        yield return null;
                    }
                    Ripple.Spawn(holder.TransformPoint(new Vector3(0f, 0.05f, z0 + len)), size * 1.2f, 3, null);
                    m.localPosition = Vector3.down * 6f;
                    yield return new WaitForSeconds(0.18f);
                }
            }
            else
            {
                // balina ve kaplumbağa: yavaşça yükselir, süzülür, balina su püskürtür, geri dalar
                var total = big ? 7f : 6f; var blown = false;
                for (var t = 0f; t < 1f; t += Time.deltaTime / total)
                {
                    var up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 4f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) * 4f));
                    m.localPosition = new Vector3(0f, Mathf.Lerp(-1.6f * size, big ? -1.75f : -0.3f, up) + Mathf.Sin(Time.time * 1.7f) * 0.06f, (t - 0.5f) * (big ? 5f : 3f));
                    m.localRotation = Quaternion.Euler(Mathf.Lerp(16f, 0f, up) * (t < 0.5f ? -1f : 1f), 0f, Mathf.Sin(Time.time * 1.3f) * 3f);
                    if (!blown && t > 0.32f)
                    {
                        blown = true; Ripple.Spawn(m.position, size * 1.4f, 3, null);
                        if (big) StartCoroutine(Spout(m));
                    }
                    yield return null;
                }
            }
            Destroy(holder.gameObject);
            _busy = false;
        }

        private IEnumerator Spout(Transform whale)
        {
            var drops = new List<Transform>();
            for (var i = 0; i < 9; i++) { var g = GainFx.Glow(whale.parent, new Color(0.85f, 0.95f, 1f), 0.9f, false); g.localScale = Vector3.zero; drops.Add(g); }
            for (var t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                for (var i = 0; i < drops.Count; i++)
                {
                    if (drops[i] == null || whale == null) yield break;
                    var k = t - i * 0.05f; if (k < 0f) continue;
                    var a = i * 2.4f; var r = k * 0.55f * (0.3f + i % 3 * 0.35f);
                    drops[i].localPosition = whale.localPosition + new Vector3(Mathf.Cos(a) * r, 1.5f + k * 3.4f - k * k * 3.1f, Mathf.Sin(a) * r);
                    drops[i].localScale = Vector3.one * (0.55f * Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1.5f - k) * 2f));
                }
                yield return null;
            }
            foreach (var d in drops) if (d != null) Destroy(d.gameObject);
        }

        private void OnDisable() { _busy = false; }
    }
}
