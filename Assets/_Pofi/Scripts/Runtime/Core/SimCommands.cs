#if POFI_SIM
using System.IO;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Yalnız Mac'teki iPhone ve Android benzetiminde derlenir (ios.yml ve ci.yml "sim" → BuildScript POFI_SIM): uygulamanın belge klasöründeki pofi_cmd.txt dosyasına yazılan
    /// <see cref="DebugCommands"/> satırlarını sırayla çalıştırır, sonucu günlüğe yazar. Telefona giden sürümde bu dosya yoktur.
    /// </summary>
    public sealed class SimCommands : MonoBehaviour
    {
        private string _path; private float _next, _t0; private int _frames; private float _worst;

        private void Start() { Debug.developerConsoleEnabled = false; _path = Path.Combine(Application.persistentDataPath, "pofi_cmd.txt"); _t0 = Time.realtimeSinceStartup; Debug.Log("[PofiSim] hazır " + _path + " · " + SystemInfo.graphicsDeviceType + " · " + SystemInfo.deviceModel); }

        private void Update()
        {
            _frames++; _worst = Mathf.Max(_worst, Time.unscaledDeltaTime);
            if (Time.realtimeSinceStartup < _next) return; _next = Time.realtimeSinceStartup + 0.1f;
            if (!File.Exists(_path)) return;
            string[] lines; try { lines = File.ReadAllLines(_path); File.Delete(_path); } catch (IOException) { return; }
            foreach (var l in lines)
            {
                var c = l.Trim(); if (c.Length == 0) continue;
                if (c == "fps") { var s = Time.realtimeSinceStartup - _t0; Debug.Log($"[PofiSim] fps {_frames / Mathf.Max(s, 0.01f):0.0} · en uzun kare {_worst * 1000f:0} ms"); _frames = 0; _worst = 0f; _t0 = Time.realtimeSinceStartup; continue; }
                Debug.Log("[PofiSim] > " + c); SendMessage("PofiDebug", c);
            }
        }
    }
}
#endif
