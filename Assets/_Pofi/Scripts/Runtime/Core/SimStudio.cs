#if POFI_SIM
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Mağaza resmi ve videosu çekimi; yalnız Mac'teki benzetimde derlenir, telefona giden sürümde yoktur.
    /// "foto ad [kat]": oyunun kendi görüntüsü, belge klasörüne ad.png (kat 2 = yalnız sahne, iki kat büyük; saat, çentik ve alt çizgi girmez).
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
                case "foto": break;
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
            if (!host.TryGetComponent<SimStudio>(out var me)) me = host.AddComponent<SimStudio>();
            if (p[0] == "foto") me.StartCoroutine(p.Length > 2 && p[2] != "1" ? Wide(p[1], int.Parse(p[2])) : Shot(p[1]));
            Debug.Log("[PofiSim] çekim " + c); return true;
        }

        /// <summary>Ekranın o anki karesi, yazı ve düğmeleriyle (ekran görüntüsü modülü pakette yok, kare doğrudan okunur).</summary>
        private static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0f, 0f, Screen.width, Screen.height), 0, 0); t.Apply(false); Save(name, t);
        }

        /// <summary>Yalnız sahne (yazısız, düğmesiz), ekranın kat katı büyüklükte: sayfa başlığı ve üst görsel için.</summary>
        private static IEnumerator Wide(string name, int times)
        {
            yield return new WaitForEndOfFrame();
            var cam = Camera.main; if (cam == null) yield break; int w = Screen.width * times, h = Screen.height * times;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); var old = cam.targetTexture; var act = RenderTexture.active;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = old; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0f, 0f, w, h), 0, 0); t.Apply(false); RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt); Save(name, t);
        }

        private static void Save(string name, Texture2D t)
        {
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath, name + ".png"), t.EncodeToPNG()); Destroy(t); Debug.Log("[PofiSim] foto " + name + " " + t.width + "x" + t.height);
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
