using System;
using System.Collections.Generic;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Adalıların duruşu ve yüzü (23 Aralık 2026): ruh hâli, konuşma, bakış, yürüme, uçma ve dokunma tepkisinden her karede kemik açıları
    /// üretir. Unity'siz: aynı sayılar oyunda (World/ResidentRig) ve tanıtım videosunda (art/code3d/adali) kullanılır.
    /// Eksenler: x karakterin sağı, y yukarı, z ileri; açılar derece (Unity sırası); uzunluklar modelin tasarım ölçüsünde metre.
    /// </summary>
    public sealed class ResidentPose
    {
        /// <summary>Kemik adları; modelde olmayanı oyun atlar.</summary>
        public static readonly string[] Names =
        {
            "body", "head", "eye_l", "eye_r", "lid_l", "lid_r", "low_l", "low_r", "brow_l", "brow_r", "beak_low", "arm_l", "arm_r", "hand_l", "hand_r", "leg_l", "leg_r", "foot_l", "foot_r",
            "mid_l", "mid_r", "back_l", "back_r", "claw_l", "claw_r", "fing_l", "fing_r", "shell", "basket", "tail", "hat", "bag", "fold_l", "fold_r", "wing_l", "wing_r", "wing2_l", "wing2_r",
            "scarf", "beard", "glasses", "cane", "lantern", "bend", "nuts", "cicek", "dal0", "dal1_l", "dal1_r", "dal2_l", "dal2_r", "dal3_l", "dal3_r", "dal4", "puf_l", "puf_r", "gokkusagi", "damla", "biyik",
        };
        private static readonly Dictionary<string, int> Index = MakeIndex();
        private static Dictionary<string, int> MakeIndex() { var d = new Dictionary<string, int>(); for (var i = 0; i < Names.Length; i++) d[Names[i]] = i; return d; }
        public static int Of(string bone) => Index.TryGetValue(bone, out var i) ? i : -1;

        public struct Bone { public float Rx, Ry, Rz, Px, Py, Pz, S, Sy; }

        /// <summary>Her karede verilenler.</summary>
        public struct Input
        {
            public string Mood;             // normal, sevinc, saskin, uzgun, korku, kararli, uykulu
            public bool Talking;
            public float Speed, Step;       // yürüme hızı (m/sn) ve adım evresi (radyan)
            public float Fly, Flap, Climb, Turn;
            public float LookYaw, LookPitch;   // baktığı şeyin yönü (derece; gövdeye göre); Look = 0 ise kendi hâlinde bakınır
            public float Look;              // 0..1
            public float Waiting;           // boş bekleme süresi (sn)
        }

        private struct Face
        {
            public float Lid, LidRoll, Low, BrowRoll, BrowUp, Smile, Sad, Oh, Head, Tilt, Arm, Shiver, Pace, Sink;
            public static Face Lerp(Face a, Face b, float k)
            {
                float L(float x, float y) => x + (y - x) * k;
                return new Face { Lid = L(a.Lid, b.Lid), LidRoll = L(a.LidRoll, b.LidRoll), Low = L(a.Low, b.Low), BrowRoll = L(a.BrowRoll, b.BrowRoll), BrowUp = L(a.BrowUp, b.BrowUp), Smile = L(a.Smile, b.Smile), Sad = L(a.Sad, b.Sad), Oh = L(a.Oh, b.Oh), Head = L(a.Head, b.Head), Tilt = L(a.Tilt, b.Tilt), Arm = L(a.Arm, b.Arm), Shiver = L(a.Shiver, b.Shiver), Pace = L(a.Pace, b.Pace), Sink = L(a.Sink, b.Sink) };
            }
        }

        public static readonly string[] Moods = { "normal", "sevinc", "saskin", "uzgun", "korku", "kararli", "uykulu" };

        // Lid + kapanır; LidRoll/BrowRoll + iç uç yukarı (üzgün), − iç uç aşağı (kararlı); Head + öne eğik; Arm + kollar yukarı
        private static Face Of_(string mood)
        {
            switch (mood)
            {
                case "sevinc": return new Face { Lid = -5, Low = 22, BrowUp = .010f, BrowRoll = 3, Smile = 1, Head = -5, Arm = 30, Pace = 1.5f };
                case "saskin": return new Face { Lid = -16, BrowUp = .024f, Oh = 1, Head = -7, Arm = 14, Pace = .7f };
                case "uzgun": return new Face { Lid = 16, LidRoll = 17, BrowRoll = 16, BrowUp = .004f, Sad = 1, Head = 13, Tilt = 4, Arm = -10, Pace = .55f, Sink = .5f };
                case "korku": return new Face { Lid = -13, LidRoll = 9, BrowRoll = 18, BrowUp = .018f, Oh = .45f, Sad = .45f, Head = 5, Arm = 24, Shiver = 1, Pace = 1.9f, Sink = 1 };
                case "kararli": return new Face { Lid = 9, LidRoll = -9, Low = 8, BrowRoll = -15, BrowUp = -.006f, Smile = .35f, Head = -4, Arm = 6, Pace = 1 };
                case "uykulu": return new Face { Lid = 50, LidRoll = 15, Low = 8, BrowUp = .006f, Head = 10, Tilt = 5, Arm = -8, Pace = .45f, Sink = .4f };
                default: return new Face { Smile = .12f, Pace = 1 };
            }
        }

        public readonly string Who;
        public readonly Bone[] Bones = new Bone[Names.Length];
        /// <summary>Ağız biçimleri (0..1): gülümse, üzgün, yuvarlak, konuşurken açık.</summary>
        public float Smile, Sad, Oh, Open;

        private readonly uint _seed;
        private uint _rnd;
        private Face _f;
        private float _t, _blinkAt, _blink = -1f, _react = -1f, _talk, _jaw, _jawTo, _jawT, _lookY, _lookP, _headY, _headP, _wanderT, _wanderY, _wanderP, _idleAt, _idle = -1f, _flap, _walk, _pace, _breath, _bank, _pitch;
        private int _act;

        public ResidentPose(string who)
        {
            Who = who; uint h = 2166136261; foreach (var c in who) h = (h ^ c) * 16777619; _seed = _rnd = h | 1u; _f = Of_("normal"); _t = Rnd() * 10f; _blinkAt = _t + 1f + Rnd() * 3f; _idleAt = _t + 4f + Rnd() * 4f; Reset();
        }

        private float Rnd() { _rnd ^= _rnd << 13; _rnd ^= _rnd >> 17; _rnd ^= _rnd << 5; return (_rnd & 0xFFFFFF) / 16777216f; }

        /// <summary>Dokununca: sevinç ve karaktere özgü selam (≈1,3 sn).</summary>
        public void React() { _react = 0f; _idle = -1f; }

        /// <summary>Bekleme hareketini hemen başlat (tanıtım ve ayıklama): 0, 1, 2.</summary>
        public void Idle(int act) { _act = act; _idle = 0f; }
        public bool Reacting => _react >= 0f;

        private void Reset() { for (var i = 0; i < Bones.Length; i++) Bones[i] = new Bone { S = 1f, Sy = 1f }; }
        private void R(string b, float x, float y, float z) { var i = Index[b]; Bones[i].Rx += x; Bones[i].Ry += y; Bones[i].Rz += z; }
        /// <summary>Çift: sol verilir, sağ aynası.</summary>
        private void R2(string b, float x, float y, float z) { var p = Pairs[b]; Bones[p.l].Rx += x; Bones[p.l].Ry += y; Bones[p.l].Rz += z; Bones[p.r].Rx += x; Bones[p.r].Ry -= y; Bones[p.r].Rz -= z; }
        private static readonly Dictionary<string, (int l, int r)> Pairs = MakePairs();      // her karede ad birleştirilmesin
        private static Dictionary<string, (int l, int r)> MakePairs()
        {
            var d = new Dictionary<string, (int l, int r)>();
            foreach (var n in Names) if (n.EndsWith("_l", StringComparison.Ordinal)) { var b = n.Substring(0, n.Length - 2); if (Index.TryGetValue(b + "_r", out var r)) d[b] = (Index[n], r); }
            return d;
        }
        private static readonly string[] DalL = { "", "dal1_l", "dal2_l", "dal3_l" }, DalR = { "", "dal1_r", "dal2_r", "dal3_r" };
        private void P(string b, float x, float y, float z) { var i = Index[b]; Bones[i].Px += x; Bones[i].Py += y; Bones[i].Pz += z; }
        private void S(string b, float s, float sy = -1f) { var i = Index[b]; Bones[i].S = s; Bones[i].Sy = sy < 0f ? s : sy; }

        public void Tick(float dt, Input n)
        {
            // çok uzun karede de gerçek zamanla ilerlesin (yarım saniyeye kadar, Companion ile aynı)
            if (dt > .25f) { Tick(Math.Min(dt, .5f) - .25f, n); dt = .25f; }
            if (dt < 0f) dt = 0f;
            _t += dt; Reset();
            _f = Face.Lerp(_f, Of_(n.Mood), 1f - Exp(-7f * dt));
            _pace += dt * Math.Max(.3f, _f.Pace); _breath += dt * (1.5f + _f.Shiver * 2f);
            var air = Ease(n.Fly); _walk = Move(_walk, n.Speed > .12f && air < .5f ? Clamp01(n.Speed / 1.6f) : 0f, dt * 5f);
            var still = (1f - _walk) * (1f - air);

            // konuşma: hece hece açılıp kapanan ağız, vurguda küçük baş sallama
            _talk = Move(_talk, n.Talking ? 1f : 0f, dt * 9f);
            if ((_jawT -= dt) <= 0f) { _jawT = .07f + Rnd() * .09f; _jawTo = _jawTo > .45f ? Rnd() * .3f : .45f + Rnd() * .55f; }
            _jaw += (_jawTo - _jaw) * (1f - Exp(-26f * dt)); Open = _talk * _jaw;

            // tepki
            var re = 0f; var hop = 0f; var reW = 0f;
            if (_react >= 0f) { _react += dt / 1.3f; if (_react >= 1f) _react = -1f; else { re = Sin(Clamp01(_react) * Pi); hop = Math.Abs(Sin(_react * Pi * 2f)) * (1f - _react); reW = Sin(_react * Pi * 6f) * (1f - _react); } }

            // bekleme hareketi
            var id = 0f; var idT = 0f;
            if (_idle < 0f && still > .95f && _talk < .1f && _react < 0f && n.Waiting > 2f && _t > _idleAt) { _act = (int)(Rnd() * 2.999f); _idle = 0f; }
            if (_idle >= 0f)
            {
                _idle += dt / 2.6f; idT = _idle * 2.6f;
                if (_idle >= 1f || still < .5f || _talk > .3f) { _idle = -1f; _idleAt = _t + 5f + Rnd() * 6f; } else id = Ease(Clamp01(Math.Min(_idle, 1f - _idle) * 5f));
            }

            // bakış: önce göz, ardından baş
            if ((_wanderT -= dt) <= 0f) { _wanderT = .9f + Rnd() * 2.4f; _wanderY = (Rnd() - .5f) * 44f; _wanderP = (Rnd() - .5f) * 12f; }
            var ly = Lerp(_wanderY * still, Limit(n.LookYaw, 70f), Clamp01(n.Look)); var lp = Lerp(_wanderP * still, Limit(n.LookPitch, 32f), Clamp01(n.Look));
            _headY += (ly * .72f - _headY) * (1f - Exp(-5f * dt)); _headP += (lp * .7f - _headP) * (1f - Exp(-5f * dt));
            _lookY += (Limit(ly - _headY, 17f) - _lookY) * (1f - Exp(-18f * dt)); _lookP += (Limit(lp - _headP, 12f) - _lookP) * (1f - Exp(-18f * dt));
            R("eye_l", _lookP, _lookY, 0); R("eye_r", _lookP, _lookY, 0);

            // göz kırpma
            if (_blink < 0f && _t > _blinkAt) _blink = 0f;
            var bl = 0f;
            if (_blink >= 0f) { _blink += dt / .17f; if (_blink >= 1f) { _blink = -1f; _blinkAt = _t + (Rnd() < .18f ? .12f : (1.8f + Rnd() * 3.4f) / Math.Max(.6f, _f.Pace)); } else bl = Sin(_blink * Pi); }
            var smileEyes = Math.Max(re, 0f) * .9f; var lid = Lerp(_f.Lid, 86f, bl); lid = Limit(lid + _lookP * .5f, 88f);
            R2("lid", lid, 0, _f.LidRoll * (1f - bl)); R2("low", -(_f.Low + smileEyes * 22f) * (1f - bl) - 16f * bl, 0, 0);
            var acc = _talk * (_jaw - .4f);
            R2("brow", 0, 0, _f.BrowRoll); var up = _f.BrowUp + acc * .008f + re * .010f; P("brow_l", 0, up, 0); P("brow_r", 0, up, 0);
            Smile = Clamp01(Math.Max(_f.Smile, re) * (1f - Open * .45f)); Sad = Clamp01(_f.Sad * (1f - re)); Oh = Clamp01(_f.Oh * (1f - _talk * .6f) * (1f - re));

            // nefes, titreme, baş
            var br = Sin(_breath * 1.4f); var sh = _f.Shiver * Sin(_t * 47f);
            S("body", 1f + br * .007f, 1f - br * .009f - _f.Sink * .02f);
            P("body", sh * .004f, 0, 0); var hx = _f.Head + _headP + acc * 7f - re * 6f; var hz = _f.Tilt + reW * 5f + sh * .8f; var hy = _headY;

            switch (Who)
            {
                case "mavi": Gull(dt, n, air, still, re, reW, hop, id, idT, ref hx, ref hy, ref hz); break;
                case "kiskac": Crab(n, still, re, reW, hop, id, idT, ref hx, ref hy, ref hz); break;
                case "pus": Cloud(re, reW, id, idT, hy, hx, hz); return;
                case "pitir": case "hisir": Palm(re, reW, id, idT, ref hx, ref hy, ref hz); break;
                default: Biped(n, still, re, reW, hop, id, idT, ref hx, ref hy, ref hz); break;
            }
            R(Who == "kiskac" ? "body" : "head", hx, hy, hz);
        }

        // ------------------------------------------------------------------ Mavi
        private void Gull(float dt, Input n, float air, float still, float re, float reW, float hop, float id, float idT, ref float hx, ref float hy, ref float hz)
        {
            // yürüyüş: paytak gövde, sabit duran baş (kuşlar başını yere göre sabit tutar, sonra öne atar)
            var s = Sin(n.Step); var c = Cos(n.Step); var w = _walk;
            var ll = -s * 30f * w; var lr = s * 30f * w; var liftL = Math.Max(0f, c) * w; var liftR = Math.Max(0f, -c) * w;
            var tuck = air; R("leg_l", Lerp(ll, 74f, tuck), 0, 0); R("leg_r", Lerp(lr, 74f, tuck), 0, 0);
            P("leg_l", 0, liftL * .035f * (1f - tuck), 0); P("leg_r", 0, liftR * .035f * (1f - tuck), 0);
            var paddle = Sin(_t * 9f) * 7f * air; R("foot_l", Lerp(-ll + liftL * 34f, 48f + paddle, tuck), 0, 0); R("foot_r", Lerp(-lr + liftR * 34f, 48f - paddle, tuck), 0, 0);
            var roll = c * 7f * w; P("body", 0, Math.Abs(s) * .016f * w + hop * .11f, 0);
            var ph = n.Step * 2f; var thrust = (float)(ph / (2 * Math.PI) % 1.0); thrust = thrust < .35f ? Ease(thrust / .35f) : 1f - (thrust - .35f) / .65f; P("head", 0, 0, (thrust - .5f) * .055f * w);

            // uçuş: gövde öne yatar, baş ufka bakar; çırparken gövde kanadın tersine iner kalkar, süzülürken kanatlar sakin
            _flap += dt * (Lerp(1.1f, 3.5f, n.Flap)) * 2f * Pi; var amp = Lerp(4f, 42f, n.Flap); var beat = Sin(_flap); var tip = Sin(_flap - 1.15f);
            _pitch += (Limit(n.Climb * 7f, 22f) - _pitch) * (1f - Exp(-6f * dt)); _bank += (Limit(n.Turn * .16f, 28f) - _bank) * (1f - Exp(-5f * dt));
            var lean = Lerp(5f * w, 46f - _pitch, air); P("body", 0, -beat * .035f * air * n.Flap, 0);
            var open = Ease(Clamp01((n.Fly - .12f) / .75f)); var wing = open > .001f;
            var salute = re; var stretch = id * (_act == 1 ? 1f : 0f);
            S("wing_l", wing ? Lerp(.45f, 1f, open) : .001f); S("wing_r", wing ? Lerp(.45f, 1f, open) : .001f); S("fold_l", wing ? .001f : 1f); S("fold_r", wing ? .001f : 1f);
            var sweep = (1f - open) * 62f; R2("wing", 0, -sweep, -(9f + beat * amp)); R2("wing2", 0, -sweep * .7f - (1f - beat) * 6f * n.Flap, -(-3f + tip * amp * .75f));
            var run = w * Clamp01((n.Speed - 2f) / 1f); R2("fold", 0, 0, -(run * (16f + Math.Abs(c) * 10f) + stretch * 34f + reW * 6f)); R("fold_r", 0, 0, salute * 66f);
            R("tail", -lean * .35f * air + Sin(_t * 2.1f) * 3f * still + reW * 9f, 0, 0); S("tail", 1f + .18f * air);
            R("bag", -lean * .8f * air + s * 7f * w, 0, 0); R("hat", -2f * hop * 6f, 0, 0);
            R("beak_low", Math.Max(Open * 17f, Math.Max(_f.Oh * 17f, Math.Max(_f.Smile * 9f * still * .6f, re * 14f))), 0, 0);
            if (id > 0f && _act == 0) { var peck = Math.Max(0f, Sin(idT * 7.5f)) * id; lean += 52f * id + peck * 14f; hx += 18f * id + peck * 10f; hy *= 1f - id; }        // yerde kum gagalar
            if (id > 0f && _act == 2) { hy = Lerp(hy, 116f, id); hx += 34f * id + Sin(idT * 16f) * 6f * id; hz += 10f * id; }                                            // sırtını düzeltir
            R("body", lean, 0, roll - _bank * air); hx -= lean * (id > 0f && _act == 0 ? .2f : .92f); hz -= (roll - _bank * air) * .85f;
        }

        // ------------------------------------------------------------------ Kıskaç
        private void Crab(Input n, float still, float re, float reW, float hop, float id, float idT, ref float hx, ref float hy, ref float hz)
        {
            var w = _walk; string[] legs = Legs; for (var i = 0; i < 3; i++) for (var k = 0; k < 2; k++)
            {
                var a = n.Step + (i + k) % 2 * Pi; var sgn = k == 0 ? 1f : -1f; var b = legs[i * 2 + k];
                R(b, 0, sgn * Cos(a) * 20f * w * (k == 0 ? 1f : 1f), -sgn * Math.Max(0f, Sin(a)) * 24f * w); if (still > .5f && re <= 0f) R(b, 0, 0, -sgn * Math.Max(0f, Sin(_pace * 1.7f + i * 2f + k)) * 4f * still);
            }
            P("body", Sin(_pace * 1.3f) * .012f * still, Math.Abs(Sin(n.Step)) * .022f * w + hop * .12f, 0); hz += Sin(_pace * 1.3f) * 2.2f * still + Cos(n.Step) * 4f * w; hx *= .55f; hy *= .55f;
            var clap = id > 0f && _act == 0 ? Math.Max(0f, Sin(idT * 10f)) * id : 0f; var wave = id > 0f && _act == 1 ? id : 0f; var arms = _f.Arm + 26f * re;
            R2("arm", -Sin(n.Step) * 8f * w, 0, 14f - arms * .9f + Sin(_pace * 1.6f) * 3f); R("arm_r", 0, 0, wave * (34f + Sin(idT * 9f) * 16f)); R2("claw", 0, 0, Sin(_pace * 1.6f + .8f) * 4f + reW * 9f);
            var snap = Math.Max(clap, Math.Max(re * Math.Abs(Sin(_react * 22f)), _talk * _jaw * .5f)); R2("fing", 0, 0, 5f + snap * 24f + Math.Max(0f, Sin(_pace * .8f)) * 5f);
            R("shell", -hx * .4f + Sin(_pace * 1.3f + .6f) * 1.2f, 0, -hz * .45f); R("basket", 0, 0, -hz * .8f + Sin(_t * 2.4f) * 4f + Cos(n.Step) * 9f * w + reW * 12f);
        }
        private static readonly string[] Legs = { "leg_l", "leg_r", "mid_l", "mid_r", "back_l", "back_r" };

        // ------------------------------------------------------------------ Tosbi Dede, Bekçi Nur
        private void Biped(Input n, float still, float re, float reW, float hop, float id, float idT, ref float hx, ref float hy, ref float hz)
        {
            var old = Who == "tosbi"; var w = _walk; var s = Sin(n.Step); var c = Cos(n.Step); var k = old ? 20f : 13f;
            R("leg_l", -s * k * w, 0, 0); R("leg_r", s * k * w, 0, 0); P("leg_l", 0, Math.Max(0f, c) * .025f * w, 0); P("leg_r", 0, Math.Max(0f, -c) * .025f * w, 0);
            var roll = c * (old ? 5f : 4f) * w + Sin(_pace * .8f) * 1.2f * still; P("body", 0, Math.Abs(s) * .012f * w + hop * (old ? .035f : .05f), 0); R("body", (old ? 3f : 0f) + _f.Sink * 3f, 0, roll); hz -= roll * .8f; hx -= old ? 3f : 0f;
            var arm = _f.Arm * .9f; R("arm_l", s * 14f * w - 10f * re, 0, -arm + 8f * still * 0f - re * 52f + reW * 12f - Sin(_pace * 1.1f) * 2f); R("arm_r", -s * 9f * w, 0, (old ? arm * .25f : arm * .55f) + Sin(_pace * 1.1f) * 2f);
            R("tail", 0, Sin(_t * 2.6f) * 12f, 0); R("scarf", Sin(_t * 1.7f) * 4f - s * 7f * w - hop * 24f, 0, -roll); R("beard", Open * 9f, 0, 0); R("cane", s * 9f * w, 0, -(old ? arm * .25f : 0f));
            R("lantern", s * 12f * w + Sin(_t * 1.9f) * 3f, 0, -arm * .55f - roll + reW * 10f);
            if (!old) R("biyik", 0, 0, Sin(_t * 8f) * 1.5f * (_talk + id));
            if (id <= 0f) return;
            if (_act == 0) { if (old) { R("arm_l", -78f * id, 26f * id, -26f * id); P("glasses", 0, .012f * id * Sin(Clamp01(idT - .6f) * Pi), 0); hx += 5f * id; } else { R("arm_r", -46f * id, 0, 10f * id); R("lantern", 46f * id, 0, -10f * id); hy = Lerp(hy, 34f * Sin(idT * 2.2f), id); } }   // gözlüğünü düzeltir / feneri kaldırıp bakınır
            else if (_act == 1) { hx += Sin(idT * 5f) * 6f * id; } else { hy = Lerp(hy, Sin(idT * 2.4f) * 38f, id); }
        }

        // ------------------------------------------------------------------ Pıtır, Hışır
        private void Palm(float re, float reW, float id, float idT, ref float hx, ref float hy, ref float hz)
        {
            var shy = Who == "hisir"; var g = shy ? .6f : 1f; var wind = Sin(_t * 1.05f) + .4f * Sin(_t * 2.3f + 1f); var dance = id > 0f && _act == 0 && !shy ? id : 0f;
            R("bend", wind * .8f * g, 0, wind * 2.2f * g + Sin(idT * 5f) * 7f * dance + reW * 5f); hz += -wind * 1.2f * g + Sin(idT * 5f + 1f) * 9f * dance; hx += wind * .8f; hx = hx * .8f; hy *= .75f;
            if (shy) { hy = Lerp(hy, 30f, id * (_act == 0 ? 1f : 0f)); hx += 9f * id * (_act == 0 ? 1f : 0f) + re * 9f; }
            var lift = _f.Arm * (shy ? .6f : 1f) + (shy ? 58f : 46f) * re + 26f * dance; R2("arm", 0, shy ? -38f * re : 0f, -lift + Sin(_t * 1.9f) * 5f + reW * 14f);
            var droop = _f.Sink * 9f + (_f.Sad > .5f ? 7f : 0f) - re * 10f - _f.Smile * 4f; var d0 = Sin(_t * 1.5f); var j = _talk * _jaw * 3f + _f.Shiver * Sin(_t * 41f) * 1.6f;
            R("dal0", d0 * 3.5f + droop + j, 0, 0); R("dal4", -Sin(_t * 1.4f + 2f) * 3.5f - droop, 0, 0); for (var i = 1; i <= 3; i++) { var a = Sin(_t * 1.5f + i * 1.3f) * 4f * g + droop + j; R(DalL[i], 0, 0, a); R(DalR[i], 0, 0, -(Sin(_t * 1.5f + i * 1.3f + .9f) * 4f * g + droop + j)); }
            R("nuts", 0, 0, -wind * 2f + reW * 8f); R("cicek", 0, 0, wind * 4f + reW * 10f);
        }

        // ------------------------------------------------------------------ Pus
        private void Cloud(float re, float reW, float id, float idT, float hy, float hx, float hz)
        {
            var q = Sin(_pace * 1.7f) * .030f + (_talk * (_jaw - .4f)) * .03f; var sneeze = id > 0f && _act == 0 ? idT : -1f; var pf = 0f;
            if (sneeze >= 0f) { pf = sneeze < 1.5f ? Ease(sneeze / 1.5f) * .10f : -.13f * Exp(-(sneeze - 1.5f) * 5f) * Cos((sneeze - 1.5f) * 16f); if (sneeze > 1f && sneeze < 1.75f) { R2("lid", 60f, 0, 0); } if (sneeze > 1.45f && sneeze < 1.9f) Oh = 1f; }        // küçük hapşırık
            S("body", 1f + q + pf - _f.Sink * .04f, 1f - q + pf * .8f - _f.Sink * .05f); P("body", 0, Sin(_pace * .9f) * .02f + re * .05f, 0); R("body", hx * .5f, hy * .6f, hz + Sin(_pace * .6f) * 2.4f + reW * 7f);
            for (var i = 0; i < 2; i++) { var n = i == 0 ? "puf_l" : "puf_r"; var g = i == 0 ? -1f : 1f; P(n, g * Sin(_t * 1.1f + i) * .012f, Sin(_t * 1.3f + i * 2f) * .016f, 0); S(n, 1f + Sin(_t * 1.6f + i * 1.4f) * .035f); }
            R2("arm", 0, 0, -(_f.Arm * .7f + 30f * re) + Sin(_pace * 1.5f) * 6f + reW * 16f); R("gokkusagi", 0, 0, Sin(_t * 1.2f) * 4f + reW * 12f); S("gokkusagi", 1f - _f.Sad * .28f - _f.Shiver * .2f + re * .12f); P("damla", 0, -.012f + Sin(_t * 2.2f) * .010f, 0);
        }

        private const float Pi = (float)Math.PI;
        private static float Sin(float a) => (float)Math.Sin(a);
        private static float Cos(float a) => (float)Math.Cos(a);
        private static float Exp(float a) => (float)Math.Exp(a);
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static float Limit(float v, float m) => v > m ? m : v < -m ? -m : v;
        private static float Lerp(float a, float b, float k) => a + (b - a) * k;
        private static float Ease(float k) { k = Clamp01(k); return k * k * (3f - 2f * k); }
        private static float Move(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
    }
}
