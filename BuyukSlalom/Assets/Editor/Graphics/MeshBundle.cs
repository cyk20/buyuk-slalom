using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Bir parkurun bütün üretilmiş örgülerini taşıyan tek dosya. Projede varlıklar metin olarak saklanır; bu işaret yalnız
    /// bu dosyayı ikili yazdırır (metin hâli iki kat yer tutuyor ve yavaş açılıyordu).
    /// </summary>
    [PreferBinarySerialization]
    public sealed class MeshBundle : ScriptableObject { }
}
