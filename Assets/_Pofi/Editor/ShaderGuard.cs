using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.EditorTools
{
    /// <summary>
    /// Gölgelendirici bekçisi (26 Aralık 2026). Unity, derlenemeyen bir gölgelendirici sürümünü yalnız günlüğe yazar ve oyunu yine de "başarılı" sayar: Oyun 62 ve 63'te
    /// Pofi/Craft iPhone'da derlenmedi, ev içi, sepet, istiridye görünmedi; web önizlemesinde her şey yerindeydi. Artık (1) her platform derlemesi hatada durur,
    /// (2) <see cref="Compile"/> bütün gölgelendiricileri iPhone (Metal) ve Android (Vulkan, GLES) için her itişte dener (Unity testi <c>ShaderMetalTests</c>).
    /// </summary>
    public sealed class ShaderGuard : IDisposable
    {
        private readonly HashSet<string> _bad = new HashSet<string>();

        public ShaderGuard() { Application.logMessageReceivedThreaded += Hear; }
        public void Dispose() { Application.logMessageReceivedThreaded -= Hear; }

        private void Hear(string text, string stack, LogType type) { if (Ours(text)) lock (_bad) _bad.Add(First(text)); }

        private static bool Ours(string t) => t != null && t.StartsWith("Shader error in '", StringComparison.Ordinal);
        private static string First(string t) { var i = t.IndexOf('\n'); return i < 0 ? t : t.Substring(0, i); }

        public void Read(BuildReport report)
        {
            if (report == null) return;
            foreach (var m in report.steps.SelectMany(s => s.messages)) if (Ours(m.content)) lock (_bad) _bad.Add(First(m.content));
        }

        public bool Clean()
        {
            string[] bad; lock (_bad) bad = _bad.ToArray();
            if (bad.Length == 0) { Debug.Log("[Pofi] Gölgelendirici bekçisi: hata yok"); return true; }
            Debug.LogError($"[Pofi] Gölgelendirici bekçisi: {bad.Length} hata, derleme durduruldu (bu sürümlerde nesneler görünmez olur)\n" + string.Join("\n", bad.Take(12)));
            return false;
        }

        /// <summary>Oyunun bütün gölgelendiricilerini verilen telefon için derler; hatalar "ad · geçiş · anahtarlar: ileti" olarak döner.</summary>
        public static List<string> Compile(ShaderCompilerPlatform api, BuildTarget phone, out int tried)
        {
            var bad = new List<string>(); tried = 0;
            foreach (var sh in Resources.LoadAll<Shader>("Shaders"))
            {
                var data = ShaderUtil.GetShaderData(sh); if (data == null || data.SubshaderCount == 0) { bad.Add(sh.name + ": okunamadı"); continue; }
                var sub = data.GetSubshader(0);
                for (var p = 0; p < sub.PassCount; p++)
                {
                    var pass = sub.GetPass(p);
                    foreach (var type in new[] { ShaderType.Vertex, ShaderType.Fragment })
                    {
                        if (!pass.HasShaderStage(type)) continue;
                        var known = new HashSet<string>(ShaderUtil.GetPassKeywords(sh, new PassIdentifier(0u, (uint)p), type, api).Select(k => k.name));
                        foreach (var set in Sets.Select(s => s.Where(known.Contains).ToArray()).GroupBy(s => string.Join(" ", s)).Select(g => g.First()))
                        {
                            tried++; var info = pass.CompileVariant(type, set, api, phone);
                            var err = info.Messages == null ? null : info.Messages.Where(m => m.severity == ShaderCompilerMessageSeverity.Error).Select(m => m.message).FirstOrDefault();
                            if (!info.Success || err != null) bad.Add($"{sh.name} · {pass.Name} · {type} · {(set.Length == 0 ? "sade" : string.Join(" ", set))}: {err ?? "derlenmedi"}");
                        }
                    }
                }
            }
            return bad;
        }

        // oyunda gerçekten kullanılan birleşimler: ada ve özel sahneler (ev, mağara, su altı…), gölgeli ve gölgesiz
        private static readonly string[][] Sets =
        {
            new string[0],
            new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT" },
            new[] { "_POFI_OZEL" },
            new[] { "_MAIN_LIGHT_SHADOWS", "_POFI_OZEL" },
            new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT", "_POFI_OZEL" },
        };
    }
}
