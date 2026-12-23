using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Yer tutucu pete hayat: göz kırpma, kulak/kuyruk/anten salınımı, uyurken kapalı göz ve yavaş nefes.
    /// Parçaları adlarından bulur (PetModels: eye_*, ear_*, tail*, antenna_*, flipper_*, wing_*). Gerçek modelde Animator devralır.
    /// </summary>
    public sealed class PetLife : MonoBehaviour
    {
        public bool Sleeping;

        private readonly List<(Transform t, Quaternion rest, float phase, float amp, Vector3 axis)> _swing = new List<(Transform, Quaternion, float, float, Vector3)>();
        private readonly List<(Transform t, Vector3 rest)> _eyes = new List<(Transform, Vector3)>();
        private float _blinkAt, _blink;

        private void Start()
        {
            var i = 0;
            foreach (Transform c in transform)
            {
                var n = c.name;
                if (n.StartsWith("eye_") || n.StartsWith("glint_")) _eyes.Add((c, c.localScale));
                else if (n.StartsWith("ear_") && !n.StartsWith("ear_in")) _swing.Add((c, c.localRotation, i++ * 0.7f, 6f, Vector3.forward));
                else if (n.StartsWith("tail")) _swing.Add((c, c.localRotation, i++ * 0.5f, 10f, Vector3.up));
                else if (n.StartsWith("antenna_")) _swing.Add((c, c.localRotation, i++ * 0.9f, 12f, Vector3.forward));
                else if (n.StartsWith("flipper_") || n.StartsWith("wing_") || n.StartsWith("arm_")) _swing.Add((c, c.localRotation, i++ * 1.3f, 5f, Vector3.forward));
                else if (n.StartsWith("trunk_")) _swing.Add((c, c.localRotation, i++ * 0.4f, 4f, Vector3.right));
            }
            _blinkAt = Time.time + Random.Range(1.5f, 4f);
        }

        private void Update()
        {
            if (UI.Theme.ReduceMotion && !Sleeping) return;
            var speed = Sleeping ? 0.5f : 2.2f;
            foreach (var s in _swing)
            {
                var a = Mathf.Sin(Time.time * speed + s.phase) * s.amp * (Sleeping ? 0.3f : 1f);
                s.t.localRotation = s.rest * Quaternion.AngleAxis(a, s.axis);
            }
            // göz kırpma (uyurken kapalı)
            if (!Sleeping && Time.time >= _blinkAt)
            {
                _blink = 0.16f;
                _blinkAt = Time.time + Random.Range(2.5f, 5.5f);
            }
            _blink = Mathf.Max(0f, _blink - Time.deltaTime);
            var open = Sleeping ? 0.12f : _blink > 0f ? 0.15f : 1f;
            foreach (var e in _eyes) e.t.localScale = new Vector3(e.rest.x, e.rest.y * open, e.rest.z);
        }
    }
}
