using System;

namespace BuyukSlalom.Core
{
    /// <summary>
    /// Bitiş alanındaki hoparlörlerden açık havada duyulan müzik. Giren şarkıyı şu sırayla işler:
    /// - seviye dengesi: şarkıların ses düzeyi çok farklı olabilir, hepsi aynı düzeye çekilir,
    /// - boru hoparlör tınısı: bas kesilir, orta tizler öne çıkar, hafif doygunluk,
    /// - hava: uzaktayken tizler kaybolur, ses rüzgârla dalgalanır,
    /// - yankı: karşı tribün ve vadinin iki yamacından geç gelen, boğuk tekrarlar; altında kısa bir yayılma.
    /// Uzakta yankı payı yüksektir (ses vadiden gelir gibi), yaklaştıkça doğrudan ses öne çıkar.
    /// Unity'den bağımsızdır; ses iş parçacığında çalışır, bellek ayırmaz. Hedefler ana iş parçacığından yazılır.
    /// </summary>
    public sealed class OutdoorSpeaker
    {
        /// <summary>Bu mesafeden (m) uzakta müzik hiç duyulmaz.</summary>
        public const float Range = 460f;
        const float FadeWidth = 140f;    // menzil sınırındaki yumuşak açılış
        const float RefDistance = 70f;   // bu mesafede ses, hoparlör dibindekinin yarısı
        const float LevelTarget = 0.16f; // dengelenen rms

        /// <summary>Dinleyicinin hoparlörlere uzaklığı (m).</summary>
        public volatile float Distance = 10000f;
        /// <summary>Genel kazanç (0 kapalı).</summary>
        public volatile float Gain = 1f;
        /// <summary>Hoparlörlerin yönü: -1 sol, 0 karşı, +1 sağ.</summary>
        public volatile float Pan;

        readonly float sr;
        float dist = 10000f, gain, pan;
        float level = LevelTarget;       // şarkının izlenen ses düzeyi
        float hpA, hp1, hp2, hpX1, hpX2; // iki kademe bas kesme
        float midZ1, midZ2, mb0, mb1, mb2, ma1, ma2; // orta tiz tepesi
        float air1, air2;                // iki kademe hava süzgeci
        uint rng = 0x2545F491u;
        float windV, windT, windU;       // rüzgâr dalgalanması (-1..1)
        int windLeft;

        // Yankılar: tek gecikme hattı, dört yansıma.
        readonly float[] echo;
        int echoPos;
        static readonly float[] TapMs = { 95f, 210f, 430f, 690f };
        static readonly float[] TapGain = { 0.34f, 0.30f, 0.26f, 0.18f };
        static readonly float[] TapSide = { -0.6f, 0.7f, -0.85f, 0.8f };
        readonly int[] tap = new int[4];
        readonly float[] tapLp = new float[4];

        // Yayılma: dört hatlı geri beslemeli ağ.
        static readonly float[] LineMs = { 47.3f, 61.1f, 73.9f, 89.7f };
        readonly float[][] line = new float[4][];
        readonly int[] linePos = new int[4];
        readonly float[] lineLp = new float[4], lineGain = new float[4], lineOut = new float[4];

        public OutdoorSpeaker(int sampleRate)
        {
            sr = Math.Max(8000, sampleRate);
            hpA = (float)Math.Exp(-2.0 * Math.PI * 150.0 / sr);
            // RBJ tepe süzgeci: 1,7 kHz çevresinde +5 dB (boru hoparlörün "bağıran" bölgesi).
            double w = 2.0 * Math.PI * 1700.0 / sr, A = Math.Pow(10.0, 5.0 / 40.0), al = Math.Sin(w) / (2.0 * 0.8), a0 = 1.0 + al / A;
            mb0 = (float)((1.0 + al * A) / a0); mb1 = (float)(-2.0 * Math.Cos(w) / a0); mb2 = (float)((1.0 - al * A) / a0);
            ma1 = mb1; ma2 = (float)((1.0 - al / A) / a0);
            echo = new float[(int)(sr * 0.75f) + 1];
            for (int i = 0; i < 4; i++)
            {
                tap[i] = (int)(sr * TapMs[i] / 1000f);
                line[i] = new float[Math.Max(1, (int)(sr * LineMs[i] / 1000f))];
                lineGain[i] = (float)Math.Pow(10.0, -3.0 * LineMs[i] / 1000.0 / 1.5); // 60 dB sönüm ~1,5 s
            }
        }

        /// <summary>Uzaklığa göre doğrudan sesin kazancı (0..1).</summary>
        public static float Loudness(float distance)
        {
            if (distance >= Range) return 0f;
            float f = Math.Min(1f, (Range - distance) / FadeWidth);
            return f * f * (3f - 2f * f) * RefDistance / (RefDistance + Math.Max(0f, distance));
        }

        float Noise()
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 8388608f - 1f;
        }

        /// <summary>Araya karışan (interleaved) örnekleri yerinde işler.</summary>
        public void Process(float[] data, int channels)
        {
            if (channels < 1) return;
            int frames = data.Length / channels;
            float inv = 1f / Math.Max(1, frames);
            float d0 = dist, d1 = Distance, g0 = gain, g1 = Math.Max(0f, Gain), p0 = pan, p1 = Math.Max(-1f, Math.Min(1f, Pan));
            // Uzaktan bitişe ışınlanma (yeniden başlatma, tekrar kamerası): uzaklık kademeli değil anında alınır, kazanç yumuşatır.
            float l0 = Loudness(d0) * g0, l1 = Loudness(d1) * g1;
            dist = d1; gain = g1; pan = p1;
            bool silent = l0 <= 0f && l1 <= 0f;

            float near = (float)Math.Exp(-Math.Min(d1, 2000f) / 150f); // 1 dibinde … 0 uzakta
            float dryMix = 0.45f + 0.55f * near;
            float echoMix = 0.95f - 0.35f * near;
            float diffMix = 0.30f - 0.12f * near;
            float cutoff = (950f + 5600f * near) * (1f + windV * (0.28f - 0.16f * near));
            float airA = 1f - (float)Math.Exp(-2.0 * Math.PI * cutoff / sr);
            float echoA = 1f - (float)Math.Exp(-2.0 * Math.PI * Math.Min(cutoff, 2100f) / sr);
            float dampA = 1f - (float)Math.Exp(-2.0 * Math.PI * 2600f / sr);
            float levelA = 1f - (float)Math.Exp(-1.0 / (1.2 * sr));
            float windA = 1f - (float)Math.Exp(-1.0 / (0.7 * sr));
            float windDepth = 0.34f - 0.22f * near;

            for (int i = 0; i < frames; i++)
            {
                int o = i * channels;
                float x = channels > 1 ? 0.5f * (data[o] + data[o + 1]) : data[o];

                // Seviye dengesi: yavaş izleyen rms; sessiz giriş yükseltilmez.
                level += (Math.Abs(x) * 1.25f - level) * levelA;
                float makeup = level < 0.004f ? 1f : Math.Max(0.25f, Math.Min(4f, LevelTarget / level));
                x *= makeup;

                // Boru hoparlör.
                hp1 = hpA * (hp1 + x - hpX1); hpX1 = x;
                hp2 = hpA * (hp2 + hp1 - hpX2); hpX2 = hp1;
                float m = mb0 * hp2 + midZ1;
                midZ1 = mb1 * hp2 - ma1 * m + midZ2;
                midZ2 = mb2 * hp2 - ma2 * m;
                m = m * 1.6f;
                m = m / (1f + 0.55f * Math.Abs(m));

                // Hava ve rüzgâr.
                if (--windLeft <= 0) { windLeft = (int)(sr * (0.5f + 0.4f * Noise())); windT = Noise(); }
                windU += (windT - windU) * windA; windV += (windU - windV) * windA;
                air1 += (m - air1) * airA; air2 += (air1 - air2) * airA;
                float dry = air2 * (1f + windV * windDepth);

                // Yankılar.
                echo[echoPos] = dry + 1e-20f;
                float eL = 0f, eR = 0f, eSum = 0f;
                for (int k = 0; k < 4; k++)
                {
                    int q = echoPos - tap[k]; if (q < 0) q += echo.Length;
                    tapLp[k] += (echo[q] - tapLp[k]) * echoA;
                    float e = tapLp[k] * TapGain[k];
                    eL += e * (1f - TapSide[k]) * 0.5f; eR += e * (1f + TapSide[k]) * 0.5f; eSum += e;
                }
                if (++echoPos >= echo.Length) echoPos = 0;

                // Yayılma (Householder karışımı: enerji korunur, sönüm hat kazancından gelir).
                float sum = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float v = line[k][linePos[k]];
                    lineLp[k] += (v - lineLp[k]) * dampA;
                    lineOut[k] = lineLp[k] * lineGain[k];
                    sum += lineOut[k];
                }
                float feed = (dry * 0.6f + eSum * 0.5f) * 0.5f;
                for (int k = 0; k < 4; k++)
                {
                    line[k][linePos[k]] = lineOut[k] - 0.5f * sum + ((k & 1) == 0 ? feed : -feed) + 1e-20f;
                    if (++linePos[k] >= line[k].Length) linePos[k] = 0;
                }
                float dL = lineOut[0] + lineOut[1], dR = lineOut[2] + lineOut[3];

                float t = i * inv;
                float g = l0 + (l1 - l0) * t, pn = (p0 + (p1 - p0) * t) * 0.6f;
                float L = (dry * dryMix * (1f - Math.Max(0f, pn)) + eL * echoMix * 2f + dL * diffMix * 2f) * g;
                float R = (dry * dryMix * (1f + Math.Min(0f, pn)) + eR * echoMix * 2f + dR * diffMix * 2f) * g;
                if (silent) L = R = 0f;
                L = L / (1f + 0.35f * Math.Abs(L)); R = R / (1f + 0.35f * Math.Abs(R));

                if (channels == 1) { data[o] = 0.5f * (L + R); continue; }
                data[o] = L; data[o + 1] = R;
                for (int c = 2; c < channels; c++) data[o + c] = 0f;
            }
        }
    }
}
