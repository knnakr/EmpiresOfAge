using UnityEngine;

/// <summary>
/// Plantation (Malikane) - InfiniteResourceBuilding'in Gold üreten versiyonu
/// Age of Empires 3 tarzı: Köylüler slotlarda çalışır, sınırsız Gold üretir
/// 
/// Kullanım:
/// - Bu scripti bir binaya ekle
/// - Inspector'da ResourceType = Gold olarak ayarla (varsayılan)
/// </summary>
public class Plantation : InfiniteResourceBuilding
{
    // Plantation, InfiniteResourceBuilding'in tüm özelliklerini devralır
    // Inspector'da ResourceType = Gold olarak ayarlanmalıdır
    
    // InfiniteResourceBuilding'den gelen:
    // - ProducedResourceType (Gold olarak ayarla)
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
