using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using BuyukSlalom;
using BuyukSlalom.EditorTools;
using UnityEngine;

/// <summary>
/// Parkurların bot sürelerini Unity açmadan, bütün çekirdeklerde ölçer (oyunun kendi fizik ve arama koduyla).
/// Kullanım: dotnet run -c Release -- [klasik|gercekci] [parkur kimliğinden bir parça]
/// Çıkan "referans" değerleri TrackCatalog.cs'ye ve Assets/Tracks dosyalarına yazılır.
/// </summary>
static class Program
{
    static TrackLayout Track(string id)
    {
        var t = new TrackLayout { name = id };
        if (id == "Track_Test") t.CreateDefault();
        else TrackCatalog.Apply(TrackCatalog.Find(id), t);
        return t;
    }

    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var model = args.Length > 0 && args[0].StartsWith("g") ? PhysicsModel.Gercekci : PhysicsModel.Klasik;
        string only = args.Length > 1 ? args[1] : "";
        TrackCatalog.Find("");
        var ids = new[] { "Track_Test" }.Concat(TrackCatalog.All.Select(d => d.id)).Where(i => i.Contains(only)).ToArray();
        var longestFirst = ids.OrderByDescending(i => Track(i).finishZ).ToArray();
        Parallel.ForEach(Partitioner.Create(0, ids.Length, 1), range =>
        {
            var t = Track(longestFirst[range.Item1]);
            Physics.ground = new Ground(t.GetHeight, t.length + 80f);
            var sk = new GameObject("Kayakci").AddComponent<SkierController>();
            sk.trackHalfWidth = t.trackWidth * 0.5f - 1f;
            sk.physicsModel = model;
            bool ok = ReferenceTimeBot.Measure(t, sk, out var b, false);
            bool classic = model == PhysicsModel.Klasik;
            float scaled = b.time * (classic ? ReferenceTimeBot.ClassicScale : ReferenceTimeBot.RealisticScale);
            Console.WriteLine(ok
                ? $"{t.name,-24} bot {b.time:0.00} s (iki arama farkı %{b.spread * 100f:0.0}, {b.strategy})  referans {scaled:0.0}  kayıtlı {(classic ? t.referenceTime : t.referenceTimeRealistic):0.0}" +
                  (classic ? $"  Kolay {t.EasyTime:0.0}" : "")
                : $"{t.name,-24} bitiremedi, en çok {b.gatesPassed} kapı");
        });
    }
}
