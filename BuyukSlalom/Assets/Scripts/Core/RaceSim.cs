using System;

namespace BuyukSlalom.Core
{
    /// <summary>İstatistiksel manş süresi modeli. Oyundaki AI rakipler de arka planda simüle edilen sezonlar da bunu kullanır.</summary>
    public static class RaceSim
    {
        /// <summary>
        /// Bir manşın kazanan süresine oranını üretir (1.0 = kazanan seviyesi). DNF ise null.
        /// </summary>
        public static float? RunFactor(float gap, float consistency, float dnfRate, float run2Delta, int runIndex, Random rng)
        {
            if (rng.NextDouble() < dnfRate) return null;
            float factor = 1f + gap + (runIndex == 1 ? run2Delta : 0f) + Gaussian(rng) * consistency;
            return Math.Max(0.97f, factor);
        }

        public static float Gaussian(Random rng)
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }
    }
}
