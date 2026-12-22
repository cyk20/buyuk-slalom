using System;
using System.Collections.Generic;
using System.Linq;

namespace BuyukSlalom.Core
{
    /// <summary>Yarışın sporcu sayısından ve arayüzden bağımsız kuralları.</summary>
    public static class RaceRules
    {
        public const int SecondRunSize = 30;

        /// <summary>
        /// 2. manş start listesi: 1. manşın en hızlı 30'u, ters sırayla (30. ilk, lider son start alır).
        /// Süresi 0'dan küçük olanlar (DNF) listeye girmez.
        /// </summary>
        public static List<T> SecondRunOrder<T>(IEnumerable<T> field, Func<T, float> firstRunTime, int size = SecondRunSize)
        {
            var list = field.Where(e => firstRunTime(e) >= 0f).OrderBy(firstRunTime).Take(size).ToList();
            list.Reverse();
            return list;
        }
    }
}
