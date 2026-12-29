#if POFI_SIM
using System.Globalization;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Mağaza resmi ve videosu çekimi; yalnız Mac'teki benzetimde derlenir, telefona giden sürümde yoktur.
    /// "foto ad [kat]": oyunun kendi görüntüsü, belge klasörüne ad.png (kat 2 = iki kat büyük; saat, çentik ve alt çizgi girmez).
    /// "kamera x y z hx hy hz [görüş]": kamera sabit yerden hedefe bakar, "kamera 0" oyuna geri verir. "oklar 0|1": yol gösterme işaretleri. "gizle yazı": üstünde bu yazı olan düğme (deneme düğmesi).
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class SimStudio : MonoBehaviour
    {
        private static bool _on, _noArrows; private static Vector3 _at, _to; private static float _fov;

        public static bool Run(string c, GameObject host)
        {
            var p = c.Split(' ');
            switch (p[0])
            {
                case "foto": ScreenCapture.CaptureScreenshot(p[1] + ".png", p.Length > 2 ? int.Parse(p[2]) : 1); break;
                case "oklar": _noArrows = p[1] == "0"; break;
                case "kamera":
                    _on = p.Length > 6; if (!_on) break;
                    _at = new Vector3(F(p[1]), F(p[2]), F(p[3])); _to = new Vector3(F(p[4]), F(p[5]), F(p[6])); _fov = p.Length > 7 ? F(p[7]) : 40f; break;
                case "gizle":
                    var name = c.Substring(6).Trim();
                    foreach (var t in FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)) if (t.text == name) { var b = t.GetComponentInParent<UnityEngine.UI.Button>(); (b != null ? b.gameObject : t.gameObject).SetActive(false); }
                    break;
                default: return false;
            }
            if (!host.TryGetComponent<SimStudio>(out _)) host.AddComponent<SimStudio>();
            Debug.Log("[PofiSim] çekim " + c); return true;
        }

        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        private void LateUpdate()
        {
            foreach (var g in FindObjectsByType<World.PathGuide>(FindObjectsSortMode.None)) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = !_noArrows;
            if (!_on) return;
            var cam = Camera.main; if (cam == null) return;
            cam.transform.position = _at; cam.transform.LookAt(_to); cam.fieldOfView = _fov;
        }
    }
}
#endif
