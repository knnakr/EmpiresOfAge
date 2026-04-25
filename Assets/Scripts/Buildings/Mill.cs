using UnityEngine;

/// <summary>
/// Mill (Değirmen/Çiftlik) - InfiniteResourceBuilding'in Food üreten versiyonu
/// Geriye uyumluluk için tutulmuştur - Yeni projelerde InfiniteResourceBuilding kullanın
/// </summary>
public class Mill : InfiniteResourceBuilding
{
    // Mill, InfiniteResourceBuilding'in tüm özelliklerini devralır
    // Inspector'da ResourceType = Food olarak ayarlanmalıdır
    
    // Geriye uyumluluk için eski property isimleri
    // InfiniteResourceBuilding'den gelen:
    // - MaxWorkers
    // - CurrentWorkerCount
    // - GatherRate / GatherRatePerSlot
    // - IsFull
    // - HasAvailableSlot
    // - GetAvailableSlot()
    // - GetSlotPosition()
    // - AssignVillagerToSlot()
    // - ReleaseSlot()
    // - Gather()
}
