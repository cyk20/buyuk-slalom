using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>Paketlenmiş oyunun açılış ayarları. Unity editöründe hiçbir şeye dokunmaz.</summary>
    static class GameBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (Application.isEditor) return;
            // Kare hızı ekranın yenileme hızına bağlanır: yırtılma olmaz, ekran kartı boşuna çalışıp ısınmaz.
            QualitySettings.vSyncCount = 1;
        }
    }
}
