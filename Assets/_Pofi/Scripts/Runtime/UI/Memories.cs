using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Anı fotoğrafları (23 Aralık 2026): yer oyunlarının güzel ânında çekilen küçük resimler. Yalnız oyunun çizdiği dünya görünür (kamera, kişi, metin yok), yalnız bu cihazda
    /// durur, hiçbir yere gönderilmez; hesap bağlantısı kesilince silinir. Yer başına bir resim: yenisi eskinin yerine geçer.
    /// </summary>
    public static class Memories
    {
        /// <summary>Defter'deki sıra: oyun kimliği.</summary>
        public static readonly string[] Ids = { "sail", "soar", "whale", "climb", "sand", "reef", "beam" };
        private const int W = 640, H = 360;
        /// <summary>Oturumdaki çocuk: her çocuğun resimleri kendi klasöründe (aynı cihazda kardeşler karışmaz).</summary>
        public static string Owner { get; set; }
        private static string DirOf(string child) => Path.Combine(Application.persistentDataPath, "anilar", Pofi.Logic.Audio.VoiceKey.Of(child ?? "yok"));
        private static string Dir => DirOf(Owner);
        private static string At(string id) => Path.Combine(Dir, id + ".jpg");

        public static Texture2D Take(Camera cam)
        {
            if (cam == null) return null; var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32); var old = cam.targetTexture; var act = RenderTexture.active; Texture2D t = null;
            try { cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); }
            catch (Exception e) { Debug.LogWarning("Anı resmi çekilemedi: " + e.Message); if (t != null) UnityEngine.Object.Destroy(t); t = null; }
            finally { cam.targetTexture = old; RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt); } return t;
        }

        public static void Keep(string id, Texture2D t)
        {
            try { Directory.CreateDirectory(Dir); var to = At(id); var part = to + ".yeni"; File.WriteAllBytes(part, t.EncodeToJPG(82)); if (File.Exists(to)) File.Delete(to); File.Move(part, to); }
            catch (Exception e) { Debug.LogWarning("Anı resmi saklanamadı: " + e.Message); }      // yer yoksa oyun sürer, resim yalnız sonuçta görünür
        }

        public static bool Has(string id) => File.Exists(At(id));

        public static Texture2D Load(string id)
        {
            try { if (!Has(id)) return null; var raw = File.ReadAllBytes(At(id)); var t = new Texture2D(2, 2, TextureFormat.RGB24, false); if (t.LoadImage(raw)) return t; UnityEngine.Object.Destroy(t); }
            catch (Exception e) { Debug.LogWarning("Anı resmi okunamadı: " + e.Message); } return null;
        }

        public static DateTime When(string id) => File.GetLastWriteTime(At(id));

        public static void Forget(string child) { try { var d = DirOf(child); if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception e) { Debug.LogWarning("Anı resimleri silinemedi: " + e.Message); } }

        /// <summary>Beyaz kenarlı, hafif eğik fotoğraf.</summary>
        public static RectTransform Frame(RectTransform parent, Texture photo, Vector2 anchor, float width, float tilt)
        {
            var h = width * H / W; var r = Ui.Rect(parent, "Photo", anchor, new Vector2(width + 26f, h + 44f)); r.localRotation = Quaternion.Euler(0f, 0f, tilt); var bg = r.gameObject.AddComponent<Image>(); bg.color = new Color(1f, 0.995f, 0.97f); bg.raycastTarget = false; var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.10f, 0.14f, 0.28f, 0.30f); sh.effectDistance = new Vector2(3f, -5f);
            var p = Ui.Rect(r, "Picture", new Vector2(0.5f, 0.5f), new Vector2(width, h)); p.anchoredPosition = new Vector2(0f, 9f); var img = p.gameObject.AddComponent<RawImage>(); img.texture = photo; img.raycastTarget = false; return r;
        }
    }
}
