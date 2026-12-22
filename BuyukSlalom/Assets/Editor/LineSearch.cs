using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Bir parkurda oyunun kendi fiziğiyle en hızlı inişi arar. Bir iniş, her kapı için birkaç sayıdan oluşan bir plandır:
    /// iç direğe mesafe, bir sonraki kapıya dönmeye ne kadar erken başlanacağı, dönüş sertliği ve en dar dönüş sınırı.
    ///
    /// 1. Işın araması: start'tan bitişe kapı kapı ilerler, her kapıda farklı konum, yön ve hızlardaki en iyi inişleri birlikte
    ///    taşır. Zor kapılarda çıkmaza giren hatlar elenir, bitirebilenler kalır.
    /// 2. Sabit ayarlı adaylar: kapıların dışından geçen yumuşak bir hattı izleme ve doğrudan kapıya yönelme.
    /// 3. Cila: en iyi adaylarda kapıların sayıları küçük rastgele adımlarla değiştirilir, süreyi düşüren değişiklik kalır.
    ///
    /// Önceki bot tüm kapılarda aynı ayarı kullanıyordu: tek bir zor kapı bütün inişi yavaş bir ayara zorluyor, ölçüm
    /// pistten piste %10'a varan oranda şansa kalıyordu.
    /// </summary>
    public sealed class LineSearch
    {
        const float Step = 1f / 120f, MaxTime = 200f;
        // Kapı teması: GateFlex ile aynı mesafeler ve hız kaybı. Bot direğin kendisine çarpan geçişi kabul etmez.
        const float PoleRange = 0.15f, ContactRange = 0.9f, ContactLoss = 0.008f;
        const int Width = 200, Tries = 6, Polish = 400;

        public sealed class Plan
        {
            /// <summary>true: kapılardan geçen yumuşak hattı izler (gain = bakış süresi, s). false: sıradaki kapıya yönelir.</summary>
            public bool pursuit;
            public float finishX;
            /// <summary>Kapı başına: iç direğe mesafe (m), erken dönüş (m), dönüş sertliği, dönüş sınırı (carving kapasitesinin oranı).</summary>
            public float[] margin, lead, gain, cap;
            public float time = float.PositiveInfinity, maxSpeed, skid, miss;
            public float[] splits;
            public int gates, contacts;

            public Plan(int n) { margin = new float[n]; lead = new float[n]; gain = new float[n + 1]; cap = new float[n + 1]; splits = new float[n]; }

            public static Plan Constant(int n, bool pursuit, float margin, float gain, float lead, float cap)
            {
                var p = new Plan(n) { pursuit = pursuit };
                for (int i = 0; i < n; i++) { p.margin[i] = margin; p.lead[i] = lead; }
                for (int i = 0; i <= n; i++) { p.gain[i] = gain; p.cap[i] = cap; }
                return p;
            }

            public Plan Clone()
            {
                var p = (Plan)MemberwiseClone();
                p.margin = (float[])margin.Clone(); p.lead = (float[])lead.Clone(); p.gain = (float[])gain.Clone();
                p.cap = (float[])cap.Clone(); p.splits = (float[])splits.Clone();
                return p;
            }

            public bool Finished => !float.IsInfinity(time);

            /// <summary>Bitiren bitiremeyenden, sonra hızlı olan iyidir; bitiremeyenlerde daha çok kapı geçen, sonra kapıyı az farkla kaçıran.</summary>
            public bool Better(Plan o) => Finished || o.Finished ? time < o.time : gates != o.gates ? gates > o.gates : miss < o.miss;
        }

        /// <summary>İlerleme (0–1) bildirilir; true dönerse arama durur ve Run null verir.</summary>
        public System.Func<float, bool> Cancelled = _ => false;

        readonly SkierController sk;
        readonly TrackLayout t;
        readonly System.Random rng;
        readonly int n;
        readonly List<Vector2> path = new List<Vector2>();

        public LineSearch(SkierController skier, TrackLayout track, int seed)
        {
            sk = skier; t = track; rng = new System.Random(seed); n = track.gates.Count;
        }

        // ------------------------------------------------------------------ Arama

        /// <summary>Işın aramasında adayları sıralama ağırlıkları. Tek bir ayar her piste uymuyor, bu yüzden hepsi denenir.</summary>
        struct Weights
        {
            public float speed, reach, angle, room;
            public Weights(float speed, float reach, float angle, float room) { this.speed = speed; this.reach = reach; this.angle = angle; this.room = room; }
        }

        static readonly Weights[] Portfolio =
        {
            new Weights(0.04f, 6f, 0.4f, 1.5f), new Weights(0.08f, 6f, 0.4f, 1.5f), new Weights(0.02f, 3f, 0.15f, 1.15f), new Weights(0.08f, 3f, 0.4f, 1.15f),
            new Weights(0.02f, 3f, 0.8f, 1.5f), new Weights(0.04f, 3f, 0.4f, 2f), new Weights(0.04f, 3f, 0.8f, 1.15f), new Weights(0f, 6f, 0.4f, 1.5f)
        };

        public Plan Run()
        {
            var beams = new List<Plan>();
            for (int i = 0; i < Portfolio.Length; i++)
            {
                if (Cancelled(0.2f * i / Portfolio.Length)) return null;
                var p = Beam(Portfolio[i]);
                if (p == null) continue;
                Drive(p, null);
                if (p.Finished) beams.Add(p);
            }
            Sort(beams);
            var c = beams.GetRange(0, Mathf.Min(3, beams.Count));
            int fromBeam = c.Count;

            if (Cancelled(0.2f)) return null;
            var plain = Constants();
            Take(plain, c, 3, p => p.pursuit && p.cap[0] <= 1f);
            Take(plain, c, 3, p => p.pursuit && p.cap[0] > 1f);
            Take(plain, c, 1, p => !p.pursuit && p.cap[0] <= 1f);

            for (int i = 0; i < c.Count; i++)
            {
                if (Cancelled(0.3f + 0.25f * i / c.Count)) return null;
                c[i] = Climb(c[i], Polish, i < fromBeam ? 0.6f : 1f, 0.25f);
            }
            Sort(c);
            if (c.Count > 3) c.RemoveRange(3, c.Count - 3);
            for (int i = 0; i < c.Count; i++)
            {
                if (Cancelled(0.55f + 0.45f * i / c.Count)) return null;
                c[i] = Climb(c[i], Polish * 6, 0.7f, 0.08f);
            }
            Sort(c);
            return c[0];
        }

        static void Sort(List<Plan> l) => l.Sort((a, b) => a.Better(b) ? -1 : b.Better(a) ? 1 : 0);

        static void Take(List<Plan> from, List<Plan> to, int count, System.Predicate<Plan> which)
        {
            foreach (var p in from)
            {
                if (count == 0) return;
                if (which(p)) { to.Add(p); count--; }
            }
        }

        /// <summary>Tüm kapılarda aynı ayarı kullanan adaylar, iyiden kötüye.</summary>
        List<Plan> Constants()
        {
            var l = new List<Plan>();
            foreach (float cap in new[] { 1f, 1.8f })
            {
                foreach (float m in new[] { 0.2f, 0.4f, 0.6f, 0.8f, 1f, 1.3f, 1.6f })
                foreach (float look in new[] { 0.2f, 0.25f, 0.3f, 0.35f, 0.4f, 0.45f, 0.5f, 0.6f })
                for (float lead = 0f; lead <= 6f; lead += 1f)
                    l.Add(Plan.Constant(n, true, m, look, lead, cap));
                foreach (float m in new[] { 0.4f, 0.8f, 1.2f, 1.8f })
                foreach (float g in new[] { 4f, 8f, 18f })
                foreach (float lead in new[] { 2f, 4f, 5f, 6f, 8f, 12f })
                    l.Add(Plan.Constant(n, false, m, g, lead, cap));
            }
            foreach (var p in l) Drive(p, null);
            Sort(l);
            return l;
        }

        Plan Climb(Plan start, int evals, float from, float to)
        {
            var cur = start;
            for (int e = 0; e < evals; e++)
            {
                var q = cur.Clone();
                Mutate(q, Mathf.Lerp(from, to, (float)e / evals));
                Drive(q, cur.Finished ? cur : null);
                if (q.Better(cur)) cur = q;
            }
            return cur;
        }

        void Mutate(Plan p, float s)
        {
            if (rng.Next(20) == 0) { p.finishX = Mathf.Clamp(p.finishX + Gauss() * 2f * s, -6f, 6f); return; }
            // Bitiremeyen planda yalnız takıldığı kapının öncesi değişir.
            int lo = p.Finished ? 0 : Mathf.Max(0, p.gates - 3), hi = p.Finished ? n : Mathf.Min(n, p.gates + 1);
            int i = rng.Next(lo, hi), count = rng.Next(3) == 0 ? 2 : 1, kind = rng.Next(6);
            for (int k = i; k < Mathf.Min(n, i + count); k++)
            {
                if (kind == 0 || kind == 3 || kind == 4) p.margin[k] = Mathf.Clamp(p.margin[k] + Gauss() * 0.4f * s, 0.15f, 5f);
                if (kind == 1 || kind == 3 || kind == 4) p.lead[k] = Mathf.Clamp(p.lead[k] + Gauss() * 2f * s, -5f, 20f);
                if (kind == 5) p.cap[k] = Mathf.Clamp(p.cap[k] + Gauss() * 0.2f * s, 0.15f, 1.8f);
                if (kind == 2 || kind == 4)
                    p.gain[k] = Mathf.Clamp(p.gain[k] * Mathf.Exp(Gauss() * 0.3f * s), p.pursuit ? 0.12f : 1f, p.pursuit ? 1.3f : 40f);
            }
        }

        float Gauss() => (float)(System.Math.Sqrt(-2.0 * System.Math.Log(1.0 - rng.NextDouble())) * System.Math.Cos(2.0 * System.Math.PI * rng.NextDouble()));

        // ------------------------------------------------------------------ Bir planı baştan sona inmek

        /// <summary>Planı iner, süreyi ve kapı geçişlerini plana yazar. limit verilirse ondan 0,6 s geride kalan iniş yarıda kesilir.</summary>
        void Drive(Plan pl, Plan limit)
        {
            pl.time = float.PositiveInfinity;
            pl.maxSpeed = pl.skid = 0f;
            pl.gates = pl.contacts = 0;
            pl.miss = 99f;
            if (pl.pursuit) BuildPath(pl);
            sk.ResetTo(new Vector3(0f, t.GetHeight(2f), 2f), Vector3.forward);
            sk.Launch(4f);
            int near = 0, ti = 0;
            float time = 0f;
            while (time < MaxTime)
            {
                Vector3 p = sk.transform.position;
                if (p.z >= t.finishZ) { pl.time = time; return; }
                if (pl.pursuit) Follow(p, ref near, pl.gain[pl.gates], pl.cap[pl.gates]);
                else
                {
                    while (ti < n && p.z > t.gates[ti].z - pl.lead[ti]) ti++;
                    ti = Mathf.Max(ti, pl.gates);
                    Aim(p, ti, ti < n ? pl.margin[ti] : pl.finishX, pl.gain[ti], pl.cap[ti]);
                }
                time += Step;
                if (sk.IsSkidding) pl.skid += Step;
                pl.maxSpeed = Mathf.Max(pl.maxSpeed, sk.Speed);
                if (sk.State != SkierState.Racing) return;
                int before = pl.gates;
                if (!Cross(p, sk.transform.position, ref pl.gates, ref pl.contacts, out pl.miss)) return;
                for (int k = before; k < pl.gates; k++)
                {
                    pl.splits[k] = time;
                    if (limit != null && time > limit.splits[k] + 0.6f) return;
                }
            }
        }

        /// <summary>Sıradaki kapının iç direğinin margin kadar dışına yönelir (i == n: bitişte margin = x konumu) ve bir adım ilerler.</summary>
        void Aim(Vector3 p, int i, float margin, float gain, float cap)
        {
            float tx = margin, tz = t.finishZ + 10f;
            if (i < n) { var g = t.gates[i]; tx = g.innerX + Side(g) * margin; tz = g.z; }
            Vector3 h = sk.Heading;
            float err = Mathf.Atan2(tx - p.x, tz - p.z) - Mathf.Atan2(h.x, h.z);
            if (i < n && p.z > tz - 0.5f) err = 0f; // kapı çizgisinde hedefin yönü anlamsızlaşır
            bool tuck = Mathf.Abs(err) < 0.03f;
            sk.GetTurnLimits(sk.Speed, tuck, out float carveMax, out float turnMax);
            Steer(gain * err, carveMax, turnMax, cap, tuck);
        }

        /// <summary>Kurulmuş hattı hız × look kadar ileriye bakarak izler (pure pursuit) ve bir adım ilerler.</summary>
        void Follow(Vector3 p, ref int near, float look, float cap)
        {
            var p2 = new Vector2(p.x, p.z);
            while (near < path.Count - 1 && (path[near + 1] - p2).sqrMagnitude <= (path[near] - p2).sqrMagnitude) near++;
            float speed = sk.Speed, ld = Mathf.Max(4f, speed * look);
            int k = near;
            while (k < path.Count - 1 && (path[k] - p2).sqrMagnitude < ld * ld) k++;
            Vector2 tgt = path[k];
            Vector3 h = sk.Heading;
            float a = Mathf.Atan2(tgt.x - p.x, tgt.y - p.z) - Mathf.Atan2(h.x, h.z);
            a = Mathf.Repeat(a + Mathf.PI, 2f * Mathf.PI) - Mathf.PI;
            bool tuck = Mathf.Abs(a) < 0.03f;
            sk.GetTurnLimits(speed, tuck, out float carveMax, out float turnMax);
            Steer(2f * Mathf.Sin(a) / Mathf.Max(1f, (tgt - p2).magnitude) * Mathf.Max(speed, 1f), carveMax, turnMax, cap, tuck);
        }

        void Steer(float want, float carveMax, float turnMax, float cap, bool tuck)
        {
            float lim = Mathf.Min(turnMax, carveMax * cap);
            sk.StepExternal(Step, turnMax > 0f ? Mathf.Clamp(Mathf.Clamp(want, -lim, lim) / turnMax, -1f, 1f) : 0f, tuck, false);
        }

        /// <summary>Son adımda geçilen kapıları denetler; panele değen geçişte oyundaki gibi hız kaybettirir. Kaçırılan kapıda false.</summary>
        bool Cross(Vector3 prev, Vector3 now, ref int gate, ref int contacts, out float miss)
        {
            miss = 0f;
            while (gate < n && now.z >= t.gates[gate].z)
            {
                var g = t.gates[gate];
                float x = Mathf.Lerp(prev.x, now.x, now.z - prev.z > 1e-5f ? Mathf.InverseLerp(prev.z, now.z, g.z) : 1f);
                float dx = (x - g.innerX) * Side(g);
                if (dx < PoleRange || dx > g.width) { miss = dx < PoleRange ? PoleRange - dx : dx - g.width; return false; }
                if (dx < ContactRange)
                {
                    float c = 1f - dx / ContactRange;
                    sk.GateImpact(ContactLoss * (0.25f + 0.75f * c * c));
                    contacts++;
                }
                gate++;
            }
            return true;
        }

        static float Side(GateData g) => g.innerX >= 0f ? 1f : -1f;

        /// <summary>Kapıların dışından ve biraz öncesinden geçen Catmull-Rom hattı (1 m aralıkla noktalar).</summary>
        void BuildPath(Plan pl)
        {
            Vector2 C(int i)
            {
                if (i < 0) return new Vector2(0f, i == -1 ? 2f : -10f);
                if (i >= n) return new Vector2(pl.finishX, t.finishZ + (i == n ? 20f : 60f));
                return new Vector2(t.gates[i].innerX + Side(t.gates[i]) * pl.margin[i], t.gates[i].z - pl.lead[i]);
            }
            path.Clear();
            for (int i = -1; i < n; i++)
            {
                Vector2 p0 = C(i - 1), p1 = C(i), p2 = C(i + 1), p3 = C(i + 2);
                int k = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(p1, p2)));
                for (int j = 0; j < k; j++)
                {
                    float u = (float)j / k, u2 = u * u, u3 = u2 * u;
                    path.Add(0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (3f * p1 - p0 - 3f * p2 + p3) * u3));
                }
            }
            path.Add(C(n));
        }

        // ------------------------------------------------------------------ Işın araması

        /// <summary>Kapıya giderken bir sonraki dönüşün başlayabileceği nokta: kayakçının durumu ve oraya nasıl gelindiği.</summary>
        struct Node
        {
            public SkierController.Motion motion;
            public float time, score, margin, lead, gain, cap;
            public int gate, parent, contacts;
        }

        static readonly float[] Leads = { 16f, 14f, 12f, 10f, 9f, 8f, 7f, 6f, 5f, 4f, 3f, 2f, 1f, 0f, -2f };

        Plan Beam(Weights w)
        {
            sk.ResetTo(new Vector3(0f, t.GetHeight(2f), 2f), Vector3.forward);
            sk.Launch(4f);
            var stages = new List<Node[]> { new[] { new Node { motion = sk.SaveMotion() } } };
            var next = new List<Node>();
            var used = new Dictionary<int, int>();
            for (int i = 0; i <= n; i++)
            {
                next.Clear();
                var cur = stages[i];
                int per = Mathf.Max(Tries, Tries * Width / (4 * cur.Length));
                for (int k = 0; k < cur.Length; k++)
                for (int q = 0; q < per; q++)
                {
                    float u = (float)rng.NextDouble();
                    float margin = i < n ? 0.15f + 3f * u * u : (2f * u - 1f) * 6f;
                    float gain = q % 3 == 0 ? 25f : 3f * Mathf.Pow(35f / 3f, (float)rng.NextDouble());
                    float cap = q % 2 == 0 ? 1f : 0.25f + (float)rng.NextDouble() * 1.1f;
                    Expand(cur[k], k, i, margin, gain, cap, w, next);
                }
                if (next.Count == 0) return null;
                next.Sort((a, b) => a.score.CompareTo(b.score));
                if (i == n) { stages.Add(new[] { next[0] }); break; }

                // Yalnız en hızlılar tutulursa hepsi aynı hatta toplanır ve ilk zor kapıda birlikte elenir: yön, konum ve dönüş noktası
                // birbirine yakın olanlardan en çok ikisi kalır.
                used.Clear();
                var keep = new List<Node>();
                foreach (var c in next)
                {
                    int key = (Mathf.FloorToInt(Direction(c.motion.velocity) * Mathf.Rad2Deg / 5f) + 40) * 10000
                              + (Mathf.FloorToInt(c.motion.position.x / 0.6f) + 60) * 40 + Mathf.FloorToInt((c.lead + 3f) / 2f);
                    used.TryGetValue(key, out int same);
                    if (same >= 2) continue;
                    used[key] = same + 1;
                    keep.Add(c);
                    if (keep.Count >= Width) break;
                }
                stages.Add(keep.ToArray());
            }

            var pl = new Plan(n);
            int at = 0;
            for (int i = n; i >= 0; i--)
            {
                var c = stages[i + 1][at];
                pl.gain[i] = c.gain;
                pl.cap[i] = c.cap;
                if (i < n) { pl.margin[i] = c.margin; pl.lead[i] = c.lead; }
                else pl.finishX = c.margin;
                at = c.parent;
            }
            return pl;
        }

        /// <summary>Bir noktadan kapı i'ye iner ve geçtiği her erken dönüş mesafesinde yeni bir nokta bırakır. i == n: bitişe iner.</summary>
        void Expand(in Node from, int parent, int i, float margin, float gain, float cap, in Weights w, List<Node> to)
        {
            var c = from;
            c.parent = parent; c.margin = margin; c.gain = gain; c.cap = cap;
            int li = 0;
            float end = from.time + 30f;
            sk.LoadMotion(from.motion);
            while (c.time < end)
            {
                Vector3 p = sk.transform.position;
                if (i >= n)
                {
                    if (p.z >= t.finishZ) { c.score = c.time; to.Add(c); return; }
                }
                else
                {
                    var g = t.gates[i];
                    bool drop = false;
                    while (li < Leads.Length && p.z > g.z - Leads[li]) { drop = true; c.lead = Leads[li++]; }
                    if (drop)
                    {
                        c.motion = sk.SaveMotion();
                        float vz = Mathf.Max(3f, c.motion.velocity.z);
                        c.score = c.time + (g.z - p.z) / vz - w.speed * sk.Speed + ReachCost(i + 1, c.motion, w);
                        // Sonraki dönüş ters yöne: düz gidişle bile iç direğin içinden geçecekse bu nokta çıkmazdır.
                        float dx = (p.x + c.motion.velocity.x * (g.z - p.z) / vz - g.innerX) * Side(g);
                        if (p.z >= g.z || (dx >= PoleRange && dx <= g.width + 3f)) to.Add(c);
                        if (li >= Leads.Length) return;
                    }
                }
                Aim(p, i, margin, gain, cap);
                c.time += Step;
                if (sk.State != SkierState.Racing || !Cross(p, sk.transform.position, ref c.gate, ref c.contacts, out _)) return;
            }
        }

        static float Direction(Vector3 v) => Mathf.Atan2(v.x, v.z);

        /// <summary>Kapı i'ye yetişme bedeli (s): en dar carving yayıyla dönmek için gereken yol, kalan mesafeden uzunsa büyür.</summary>
        float ReachCost(int i, in SkierController.Motion m, in Weights w)
        {
            if (i >= n) return 0f;
            var g = t.gates[i];
            float dx = g.innerX + Side(g) * 0.5f - m.position.x, dz = g.z - m.position.z, speed = sk.Speed, dist = Mathf.Sqrt(dx * dx + dz * dz);
            float turn = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(dx, dz) - Direction(m.velocity) + Mathf.PI, 2f * Mathf.PI) - Mathf.PI);
            sk.GetTurnLimits(speed, false, out float carveMax, out _);
            float need = 2f * speed / Mathf.Max(0.1f, carveMax) * Mathf.Sin(Mathf.Min(1.5f, turn)) * w.room;
            return (need > dist ? w.reach * (need - dist) / dist : 0f) + w.angle * turn;
        }
    }
}
