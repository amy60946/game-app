using System.Collections;
using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Bitki örtüsünün çizimi (22 Aralık 2026): <see cref="Flora"/> yerleşimini 12 m'lik karelerde tek ağa birleştirir. Yakın kareler ayrıntılı,
    /// uzaktakiler sade (üçgenin beşte biri); 46 m'de titreşimle söner. Kareler Okti yürüdükçe, kare başına küçük parçalar hâlinde kurulur.
    /// Gölge düşürmez, yalnız alır. Çarpışması yok: Okti içinden geçer, bitkiler yana yatar.
    /// </summary>
    public sealed class Undergrowth : MonoBehaviour
    {
        /// <summary>Görünen uzaklık ve ayrıntılı biçimin sınırı (m). Ayıklama ve zayıf cihaz için değiştirilebilir.</summary>
        public static float Reach = 46f, Detail = 20f;
        private const float Hyst = 4f;
        private const int PerStep = 10;          // karede en çok bu kadar bitki birleştirilir

        private sealed class Patch
        {
            public int I, J; public List<Plant> Plants; public GameObject Go; public Mesh Mesh; public bool Low;
            public Vector2 Mid => new Vector2((I + 0.5f) * Flora.Chunk, (J + 0.5f) * Flora.Chunk);
        }

        private MapWorld _world;
        private Flora _flora;
        private Material _mat;
        private readonly Dictionary<long, Patch> _patches = new Dictionary<long, Patch>();
        private readonly List<long> _drop = new List<long>();
        private readonly Color[] _slots = new Color[4];
        private readonly List<Vector3> _v = new List<Vector3>(16384), _n = new List<Vector3>(16384);
        private readonly List<Vector2> _u = new List<Vector2>(16384);
        private readonly List<Color32> _c = new List<Color32>(16384);
        private readonly List<int> _t = new List<int>(32768);
        private IEnumerator _work;
        private bool _filled;

        public Flora Flora => _flora;

        /// <summary>Çevrede bir çiçek (kelebek konar): <paramref name="at"/> çevresinde en az/çok uzaklıkta rastgele biri; yoksa false.</summary>
        public bool FlowerNear(Vector2 at, float min, float max, out Vector3 top)
        {
            top = default; var seen = 0;
            foreach (var kv in _patches)
            {
                var pa = kv.Value;
                if (pa.Plants == null || (pa.Mid - at).sqrMagnitude > (max + Flora.Chunk) * (max + Flora.Chunk)) continue;
                foreach (var p in pa.Plants)
                {
                    if (p.Kind != PlantKind.Lupin && p.Kind != PlantKind.Daisy && p.Kind != PlantKind.Poppy) continue;
                    float dx = p.X - at.x, dz = p.Z - at.y, d = dx * dx + dz * dz;
                    if (d < min * min || d > max * max || Random.Range(0, ++seen) != 0) continue;
                    top = new Vector3(p.X, _world.Terrain.Height(p.X, p.Z) + (p.Kind == PlantKind.Lupin ? 0.78f : p.Kind == PlantKind.Daisy ? 0.40f : 0.46f) * p.Scale, p.Z);
                }
            }
            return seen > 0;
        }

        public void Init(MapWorld world)
        {
            _world = world;
            var sh = Shader.Find("Pofi/Flora");
            if (sh == null) { enabled = false; return; }
            _mat = new Material(sh);
            _mat.SetVector("_Far", new Vector4(Reach - 9f, Reach, 0f, 0f));
            _flora = new Flora(world.Terrain);
        }

        /// <summary>Çevresi açık kalacak yer (toplanacak malzeme, adalı); ilk kareden önce verilir.</summary>
        public void KeepClear(float x, float z, float r) => _flora?.KeepClear(x, z, r);

        private static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;

        private void Update()
        {
            if (_flora == null || _world.Walker == null) return;
            var p = _world.Walker.Position;
            if (_work == null)
            {
                Drop(p);
                var next = Pick(p, _filled ? Reach : Detail);
                if (next == null) { _filled = true; return; }
                _urgent = !_filled || (next.Go == null && Far(next, p) < 9f);
                _work = Build(next, Far(next, p) > Detail + (next.Go != null && !next.Low ? Hyst : 0f));
            }
            // kare başına süre payı: ada açılırken ve ışınlanınca yakın çevre çabuk hazır olur, yürürken kare takılmaz
            var until = Time.realtimeSinceStartup + (!_filled ? 0.010f : _urgent ? 0.006f : 0.002f);
            do { if (!_work.MoveNext()) { _work = null; return; } } while (Time.realtimeSinceStartup < until);
        }

        private bool _urgent;

        private static float Far(int i, int j, Vector2 p) => Mathf.Max(0f, Vector2.Distance(new Vector2((i + 0.5f) * Flora.Chunk, (j + 0.5f) * Flora.Chunk), p) - Flora.Chunk * 0.5f);
        private static float Far(Patch c, Vector2 p) => Mathf.Max(0f, Vector2.Distance(c.Mid, p) - Flora.Chunk * 0.5f);

        /// <summary>En yakın kurulmamış ya da ayrıntısı değişecek kare.</summary>
        private Patch Pick(Vector2 p, float reach)
        {
            Patch best = null; var bestD = float.MaxValue; int bi = 0, bj = 0; var any = false;
            int ci = Mathf.FloorToInt(p.x / Flora.Chunk), cj = Mathf.FloorToInt(p.y / Flora.Chunk), n = Mathf.CeilToInt(reach / Flora.Chunk);
            for (var j = cj - n; j <= cj + n; j++)
            for (var i = ci - n; i <= ci + n; i++)
            {
                var d = Far(i, j, p);
                if (d > reach || d >= bestD) continue;
                _patches.TryGetValue(Key(i, j), out var c);
                if (c != null && c.Plants != null && (c.Plants.Count == 0 || (c.Go != null && c.Low == d > Detail + (c.Low ? 0f : Hyst)))) continue;
                best = c; bestD = d; bi = i; bj = j; any = true;
            }
            if (any && best == null) _patches[Key(bi, bj)] = best = new Patch { I = bi, J = bj };
            return best;
        }

        private void Drop(Vector2 p)
        {
            _drop.Clear();
            foreach (var kv in _patches) if (kv.Value.Go != null && Far(kv.Value, p) > Reach + 10f) _drop.Add(kv.Key);
            foreach (var k in _drop) { Free(_patches[k]); _patches[k].Go = null; }
        }

        private static void Free(Patch c)
        {
            if (c.Mesh != null) Destroy(c.Mesh);
            if (c.Go != null) Destroy(c.Go);
            c.Mesh = null;
        }

        private IEnumerator Build(Patch c, bool low)
        {
            if (c.Plants == null) { c.Plants = new List<Plant>(); _flora.Fill(c.I, c.J, c.Plants); yield return null; }
            if (c.Plants.Count == 0) yield break;
            _v.Clear(); _n.Clear(); _u.Clear(); _c.Clear(); _t.Clear();
            var mid = c.Mid; var y0 = _world.Terrain.Height(mid.x, mid.y); var done = 0;
            foreach (var pl in c.Plants)
            {
                if (++done % PerStep == 0) yield return null;
                var m = PlantMeshes.Get(pl.Kind, Mathf.Abs((int)pl.Yaw) % PlantMeshes.Variants, low);
                PlantMeshes.Palette(pl.Kind, pl.Tone, _slots);
                var at = new Vector3(pl.X - mid.x, _world.Terrain.Height(pl.X, pl.Z) - y0 - 0.02f, pl.Z - mid.y);
                float cs = Mathf.Cos(pl.Yaw * Mathf.Deg2Rad), sn = Mathf.Sin(pl.Yaw * Mathf.Deg2Rad); var b = _v.Count;
                // kar yastığı ve dalgası yamaca yatar: düz levha gibi havada kalmaz
                float gx = 0f, gz = 0f; if (pl.Kind >= PlantKind.SnowTuft) { gx = (_world.Terrain.Height(pl.X + 0.35f, pl.Z) - _world.Terrain.Height(pl.X - 0.35f, pl.Z)) / 0.7f; gz = (_world.Terrain.Height(pl.X, pl.Z + 0.35f) - _world.Terrain.Height(pl.X, pl.Z - 0.35f)) / 0.7f; }
                for (var i = 0; i < m.V.Count; i++)
                {
                    var q = m.V[i]; var nn = m.N[i]; var s = m.S[i]; var col = _slots[(int)s.x];
                    float ox = (q.x * cs + q.z * sn) * pl.Scale, oz = (-q.x * sn + q.z * cs) * pl.Scale; _v.Add(at + new Vector3(ox, q.y * pl.Scale + ox * gx + oz * gz, oz));
                    _n.Add(new Vector3(nn.x * cs + nn.z * sn, nn.y, -nn.x * sn + nn.z * cs));
                    _u.Add(m.U[i]);
                    _c.Add(new Color(col.r, col.g, col.b, s.y));
                }
                for (var i = 0; i < m.T.Count; i++) _t.Add(b + m.T[i]);
            }
            yield return null;
            Free(c);
            var mesh = new Mesh { name = "Flora" };
            if (_v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetUVs(0, _u); mesh.SetColors(_c); mesh.SetTriangles(_t, 0);
            mesh.UploadMeshData(true);
            var go = new GameObject("flora_" + c.I + "_" + c.J);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(mid.x, y0, mid.y);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            c.Go = go; c.Mesh = mesh; c.Low = low;
        }

        private void OnDestroy()
        {
            foreach (var c in _patches.Values) if (c.Mesh != null) Destroy(c.Mesh);
            if (_mat != null) Destroy(_mat);
        }
    }
}
