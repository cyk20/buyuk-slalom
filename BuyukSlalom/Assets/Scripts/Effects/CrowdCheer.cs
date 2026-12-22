using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Seyirci grubunun coşkusu: kayakçı bitişe yaklaştıkça grup zıplamaya başlar, bitişten sonra birkaç saniye en
    /// coşkulu hâlde kalır, sonra sakinleşir. Kalabalık pist kurucuda birkaç gruba bölünür; her grubun ritmi ve fazı
    /// farklı olduğu için yan yana duranlar aynı anda zıplamaz. Bitişteki coşku sonuca bağlıdır (<see cref="FinishMood"/>):
    /// liderlik büyük sevinç, sıradan bir derece kısa bir alkış.
    /// </summary>
    public class CrowdCheer : MonoBehaviour
    {
        /// <summary>Bitiş coşkusu çarpanı (0,5 sıradan derece … 1,5 lider). Yarış yöneticisi her bitişte ayarlar.</summary>
        public static float FinishMood = 1f;

        /// <summary>Oyuncunun o anki sırasından bitiş coşkusu.</summary>
        public static float MoodForRank(int rank) =>
            rank <= 1 ? 1.5f : rank <= 3 ? 1.2f : rank <= 10 ? 0.9f : 0.55f;

        public float finishZ = 880f;
        [Tooltip("En coşkulu anda zıplama yüksekliği (m)")] public float amplitude = 0.08f;
        [Tooltip("Zıplama sıklığı (Hz)")] public float frequency = 1.9f;
        public float phase;

        SkierController skier;
        Vector3 basePos;
        float excite, finishedAt = -1f;
        SkierState last;

        void Start()
        {
            basePos = transform.localPosition;
            skier = FindAnyObjectByType<SkierController>();
        }

        void Update()
        {
            float target = 0.1f;
            if (skier != null)
            {
                var st = skier.State;
                if (st == SkierState.Finished && last != SkierState.Finished) finishedAt = Time.time;
                last = st;
                if (st == SkierState.Racing)
                    target = Mathf.Lerp(0.1f, 1f, Mathf.InverseLerp(220f, 15f, finishZ - skier.transform.position.z));
                else if (st == SkierState.Finished)
                    target = Time.time - finishedAt < 2.5f + 2f * FinishMood ? FinishMood : 0.25f;
            }
            excite = Mathf.MoveTowards(excite, target, Time.deltaTime * (target > excite ? 1.5f : 0.4f));
            // Zıplama: |sin| ile yere değip kalkan hareket; düşük coşkuda yalnız hafif sallanma.
            float s = Mathf.Abs(Mathf.Sin(Time.time * frequency * Mathf.PI + phase));
            transform.localPosition = basePos + Vector3.up * (s * amplitude * excite);
        }
    }
}
