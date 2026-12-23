using System.Collections.Generic;
using Pofi.Logic.App;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Adalının iskeleti (23 Aralık 2026): Logic/App/ResidentPose'un ürettiği açıları modelin kemiklerine uygular. Model kökünün nasıl
    /// taşındığına karışmaz: yürüyüşü ve uçuşu kökün hareketinden okur; hikâye sahnesi, ada ve portre aynı bileşeni kullanır.
    /// Kemiksiz (eski) modelde kurulmaz.
    /// </summary>
    public sealed class ResidentRig : MonoBehaviour, IMood
    {
        // modelin tasarım boyu (art/code3d/adali, metre): duruştaki kaymalar bu ölçüde yazılıdır
        private static readonly Dictionary<string, float> Design = new Dictionary<string, float>
        {
            { "kiskac", 1.25f }, { "mavi", 1.15f }, { "pus", 1f }, { "tosbi", 1.15f }, { "pitir", 2.55f }, { "hisir", 2.1f }, { "nur", 1.5f },
        };

        // ilk 3B dosyaların boyu: ölçekle yerleştiren oyun ekranları (RealAssets.EnvScaled) aynı boyu görsün
        public static float OldHeight(string who)
        {
            switch (who) { case "mavi": return 1.90f; case "kiskac": return 1.86f; case "pus": return 1.30f; case "tosbi": return 1.14f; case "pitir": return 2.57f; case "hisir": return 2.09f; default: return 1.5f; }
        }

        private struct Joint { public int Id; public Transform T; public Quaternion L0, Q0, Q0Inv; public Vector3 P0, S0, Ax, Ay, Az, Up; }

        private ResidentPose _pose;
        private Joint[] _joints;
        private SkinnedMeshRenderer _skin;
        private int _smile = -1, _sad = -1, _oh = -1, _open = -1;
        private string _mood = "normal";
        private Vector3 _last;
        private bool _has;
        private float _speed, _climb, _turn, _yaw, _step, _fly, _wait;

        /// <summary>Baktığı şey (dünya); boşsa kendi hâlinde bakınır.</summary>
        public Transform LookAt;
        public float LookUp;
        /// <summary>Portrede kök yürümez: hareketi okunmaz, zaman oyunun duraklamasından etkilenmez.</summary>
        public bool Portrait;
        /// <summary>Yol arkadaşı kendi sayılarını verir (kanat gücü, dönüş); yoksa kökün hareketinden çıkar.</summary>
        public Logic.Island.Companion Drive;

        public bool Talking { get; set; }
        public float Fly { get; set; }
        public void Mood(string ad) { _mood = string.IsNullOrEmpty(ad) ? "normal" : ad; }
        public void React() { _pose?.React(); }
        public void Idle(int act) { _pose?.Idle(act); }

        /// <summary>Kemikli adalıysa boyuna getirir ve bağlar; değilse null (çağıran eski yolla sığdırır).</summary>
        public static ResidentRig Attach(Transform root, Transform model, string who, float height)
        {
            var all = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (!all.ContainsKey(t.name)) all[t.name] = t;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin == null || !Design.TryGetValue(who, out var design) || !all.TryGetValue("top", out var top) || !all.ContainsKey("body")) return null;
            // boy "top" kemiğinden: deri ağının sınırı kapalı kanatları da sayar. Orijin ayak tabanıdır, yatayda ortalanmaz.
            var h = root.InverseTransformPoint(top.position).y - root.InverseTransformPoint(model.position).y;
            if (h <= 0.0001f) return null;
            model.localScale *= height / h;
            var rig = root.gameObject.AddComponent<ResidentRig>();
            rig._skin = skin; rig._pose = new ResidentPose(who);
            var unit = height / design; var inv = Quaternion.Inverse(root.rotation); var list = new List<Joint>();
            for (var i = 0; i < ResidentPose.Names.Length; i++)
            {
                if (!all.TryGetValue(ResidentPose.Names[i], out var t)) continue;
                var q = inv * t.rotation; var p = t.parent;
                Vector3 Axis(Vector3 a) => p.InverseTransformVector(root.TransformVector(a * unit));
                var u = Quaternion.Inverse(q) * Vector3.up;
                list.Add(new Joint { Id = i, T = t, L0 = t.localRotation, Q0 = q, Q0Inv = Quaternion.Inverse(q), P0 = t.localPosition, S0 = t.localScale,
                    Ax = Axis(Vector3.right), Ay = Axis(Vector3.up), Az = Axis(Vector3.forward), Up = new Vector3(u.x * u.x, u.y * u.y, u.z * u.z) });
            }
            rig._joints = list.ToArray();
            var mesh = skin.sharedMesh;
            if (mesh != null)
                for (var i = 0; i < mesh.blendShapeCount; i++)
                {
                    var n = mesh.GetBlendShapeName(i);
                    if (n.EndsWith("sevinc")) rig._smile = i; else if (n.EndsWith("uzgun")) rig._sad = i; else if (n.EndsWith("saskin")) rig._oh = i; else if (n.EndsWith("ac")) rig._open = i;
                }
            // sınır elle geniş: her karede yeniden hesaplanmasın, kol ve kanat açılınca ekrandan düşmesin
            skin.updateWhenOffscreen = false;
            var b = skin.localBounds; b.Expand(b.size * 0.35f); skin.localBounds = b;
            rig.Apply();
            return rig;
        }

        private void OnEnable() { _has = false; }

        private void LateUpdate()
        {
            if (_pose == null) return;
            var dt = Portrait ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f) return;
            Track(dt);
            if (_skin != null && !_skin.isVisible && !Portrait) return;      // görünmeyen adalı işlem harcamaz
            var n = new ResidentPose.Input { Mood = _mood, Talking = Talking, Speed = _speed, Step = _step, Fly = _fly, Climb = _climb, Turn = _turn, Waiting = _wait };
            if (Drive != null) { n.Speed = Drive.Speed; n.Step = Drive.Step; n.Fly = Drive.Fly; n.Flap = Drive.Flap; n.Climb = Drive.Climb; n.Turn = Drive.Turn; n.Waiting = Drive.Waiting; }
            else n.Flap = Mathf.Clamp01(0.45f + _climb * 0.4f + (_speed < 2f ? 0.4f : 0f));
            if (LookAt != null)
            {
                var d = transform.InverseTransformPoint(LookAt.position + Vector3.up * LookUp) - transform.InverseTransformPoint(Head());
                var flat = new Vector2(d.x, d.z).magnitude; var yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                n.LookYaw = yaw; n.LookPitch = -Mathf.Atan2(d.y, Mathf.Max(0.05f, flat)) * Mathf.Rad2Deg;
                n.Look = Mathf.Abs(yaw) < 115f ? 0.85f : 0f;      // arkasındakine başını çevirmez
            }
            _pose.Tick(dt, n);
            Apply();
        }

        /// <summary>Kökün hareketi: yürüme hızı, adım, yükselme, dönüş. Işınlanma hareket sayılmaz.</summary>
        private void Track(float dt)
        {
            _fly = Mathf.MoveTowards(_fly, Mathf.Clamp01(Fly), dt * 3.5f);
            if (Portrait) { _wait += dt; return; }
            var p = transform.position; var y = transform.eulerAngles.y;
            if (!_has) { _last = p; _yaw = y; _has = true; }
            var d = p - _last; _last = p; var v = new Vector2(d.x, d.z).magnitude / dt; if (v > 25f) { v = 0f; d = Vector3.zero; }
            var k = 1f - Mathf.Exp(-10f * dt);
            _speed += (v - _speed) * k; _climb += (d.y / dt - _climb) * k; _turn += (Mathf.DeltaAngle(_yaw, y) / dt - _turn) * k; _yaw = y;
            if (_speed > 0.05f && _fly < 0.5f) _step += dt * _speed * 2f * Mathf.PI / (0.40f + 0.15f * _speed);
            _wait = _speed < 0.1f && _fly < 0.05f ? _wait + dt : 0f;
        }

        private Vector3 Head()
        {
            foreach (var j in _joints) if (ResidentPose.Names[j.Id] == "head" && j.T != null) return j.T.position;
            return transform.position + Vector3.up;
        }

        private void Apply()
        {
            for (var i = 0; i < _joints.Length; i++)
            {
                var j = _joints[i]; if (j.T == null) continue;
                var b = _pose.Bones[j.Id]; var r = Quaternion.Euler(b.Rx, b.Ry, b.Rz);
                j.T.localRotation = j.L0 * (j.Q0Inv * r * j.Q0);
                j.T.localPosition = j.P0 + j.Ax * b.Px + j.Ay * b.Py + j.Az * b.Pz;
                var s = b.S <= 0f ? 1f : b.S; var sy = b.Sy <= 0f ? s : b.Sy;
                j.T.localScale = new Vector3(j.S0.x * Mathf.Lerp(s, sy, j.Up.x), j.S0.y * Mathf.Lerp(s, sy, j.Up.y), j.S0.z * Mathf.Lerp(s, sy, j.Up.z));
            }
            if (_skin == null) return;
            if (_smile >= 0) _skin.SetBlendShapeWeight(_smile, _pose.Smile * 100f);
            if (_sad >= 0) _skin.SetBlendShapeWeight(_sad, _pose.Sad * 100f);
            if (_oh >= 0) _skin.SetBlendShapeWeight(_oh, _pose.Oh * 100f);
            if (_open >= 0) _skin.SetBlendShapeWeight(_open, _pose.Open * 100f);
        }
    }
}
