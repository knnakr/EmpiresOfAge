using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// InfiniteResourceBuilding - Sınırsız kaynak üreten bina (Mill, Plantation vb.)
/// Age of Empires 3 tarzı: Köylüler slotlarda çalışır, kaynak tükenmez
/// 
/// Kullanım:
/// - Mill (Değirmen): ResourceType = Food
/// - Plantation (Malikane): ResourceType = Gold
/// - Lumber Camp (Oduncu Kampı): ResourceType = Wood
/// </summary>
public class InfiniteResourceBuilding : Building, ISelectable
{
    [Header("Resource Settings")]
    [Tooltip("Bu binanın ürettiği kaynak türü")]
    [SerializeField] private ResourceType resourceType = ResourceType.Food;
    
    [Header("Worker Settings")]
    [Tooltip("Maksimum köylü kapasitesi")]
    [SerializeField] private int maxWorkers = 10;
    
    [Tooltip("Çalışma noktaları (slotlar) - Inspector'da atanmalı")]
    [SerializeField] private Transform[] workingSlots;
    
    [Tooltip("Her slot için gather rate (saniyede üretilen kaynak)")]
    [SerializeField] private float gatherRatePerSlot = 0.5f;

    [Header("Slot Distance Settings")]
    [Tooltip("Slotların binaya minimum uzaklığı")]
    [SerializeField] private float slotMinDistance = 4f;
    
    [Tooltip("Slotların binaya maksimum uzaklığı")]
    [SerializeField] private float slotMaxDistance = 5f;

    [Header("Debug Info")]
    [SerializeField] private int currentWorkerCount = 0;

    // Slot durumları - her slot için çalışan köylü referansı (null = boş)
    private Villager[] slotOccupants;
    
    // Slot offset'leri (bina merkezine göre X, Z offset)
    private Vector3[] slotOffsets;

    // Properties
    public ResourceType ProducedResourceType => resourceType;
    public int MaxWorkers => maxWorkers;
    public int CurrentWorkerCount => currentWorkerCount;
    public float GatherRatePerSlot => gatherRatePerSlot;
    public float GatherRate => gatherRatePerSlot; // Alias for Villager compatibility
    public bool IsFull => currentWorkerCount >= maxWorkers;
    public bool HasAvailableSlot => currentWorkerCount < maxWorkers && GetAvailableSlotIndex() >= 0;

    /// <summary>
    /// Binadan kaynak topla - Sınırsız kaynak üretir, bu yüzden her zaman istenen miktarı döndürür
    /// </summary>
    public float Gather(float amount)
    {
        // Sınırsız kaynak üretir - daima istenen miktarı döndür
        return amount;
    }

    protected override void Awake()
    {
        base.Awake();
        InitializeSlots();
    }

    /// <summary>
    /// Slotları başlat
    /// </summary>
    private void InitializeSlots()
    {
        // Slot'ları oluştur
        CreateDefaultSlots();
        
        string resourceName = resourceType.ToString();
        Debug.Log($"🏭 {BuildingName} initialized with {maxWorkers} slots (produces {resourceName})");
    }

    /// <summary>
    /// Varsayılan slotları otomatik oluştur (Inspector'da atanmamışsa)
    /// Binanın etrafında grid yerleşimi
    /// </summary>
    private void CreateDefaultSlots()
    {
        // Slot offset'lerini hesapla (Transform oluşturmadan)
        slotOffsets = new Vector3[maxWorkers];
        workingSlots = new Transform[maxWorkers]; // Boş tutacağız, sadece uyumluluk için
        
        float minDistance = slotMinDistance;
        float maxDistance = slotMaxDistance;
        
        // Grid hesaplama - slotları binanın etrafına dağıt
        int slotIndex = 0;
        int slotsPerSide = Mathf.CeilToInt((float)maxWorkers / 4f); // Her kenara kaç slot
        float range = maxDistance - minDistance;
        float spacing = slotsPerSide > 1 ? range / (slotsPerSide - 1) : 0;
        
        // 4 kenar boyunca slotları yerleştir
        for (int side = 0; side < 4 && slotIndex < maxWorkers; side++)
        {
            for (int i = 0; i < slotsPerSide && slotIndex < maxWorkers; i++)
            {
                float offset = minDistance + (slotsPerSide > 1 ? spacing * i : range / 2f);
                float xOffset = 0, zOffset = 0;
                
                switch (side)
                {
                    case 0: // +X tarafı
                        xOffset = (minDistance + maxDistance) / 2f;
                        zOffset = -range/2f + (slotsPerSide > 1 ? spacing * i : 0);
                        break;
                    case 1: // -X tarafı
                        xOffset = -(minDistance + maxDistance) / 2f;
                        zOffset = -range/2f + (slotsPerSide > 1 ? spacing * i : 0);
                        break;
                    case 2: // +Z tarafı
                        xOffset = -range/2f + (slotsPerSide > 1 ? spacing * i : 0);
                        zOffset = (minDistance + maxDistance) / 2f;
                        break;
                    case 3: // -Z tarafı
                        xOffset = -range/2f + (slotsPerSide > 1 ? spacing * i : 0);
                        zOffset = -(minDistance + maxDistance) / 2f;
                        break;
                }
                
                slotOffsets[slotIndex] = new Vector3(xOffset, 0.1f, zOffset);
                slotIndex++;
            }
        }
        
        // slotOccupants dizisini oluştur
        slotOccupants = new Villager[maxWorkers];
        
        Debug.Log($"🏭 Created {maxWorkers} slot offsets around building (distance: {minDistance}-{maxDistance} units)");
    }

    /// <summary>
    /// Boş slot indeksini bul (GetAvailableSlot alias)
    /// </summary>
    public int GetAvailableSlot()
    {
        return GetAvailableSlotIndex();
    }

    /// <summary>
    /// Boş slot indeksini bul
    /// </summary>
    public int GetAvailableSlotIndex()
    {
        for (int i = 0; i < slotOccupants.Length; i++)
        {
            if (slotOccupants[i] == null)
            {
                return i;
            }
        }
        return -1; // Boş slot yok
    }

    /// <summary>
    /// Belirli bir köylüye en yakın boş slotu bul
    /// </summary>
    public int GetNearestAvailableSlot(Vector3 villagerPosition)
    {
        int nearestSlot = -1;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < slotOccupants.Length; i++)
        {
            if (slotOccupants[i] == null)
            {
                Vector3 slotPos = GetSlotPosition(i);
                float distance = Vector3.Distance(villagerPosition, slotPos);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestSlot = i;
                }
            }
        }

        return nearestSlot;
    }

    /// <summary>
    /// Slot pozisyonunu al (world space)
    /// </summary>
    public Vector3 GetSlotPosition(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < slotOffsets.Length)
        {
            Vector3 offset = slotOffsets[slotIndex];
            // Binanın world pozisyonu + offset
            return new Vector3(
                transform.position.x + offset.x,
                transform.position.y + 0.1f,
                transform.position.z + offset.z
            );
        }
        return transform.position;
    }

    /// <summary>
    /// Slot Transform'unu al
    /// </summary>
    public Transform GetSlotTransform(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < workingSlots.Length)
        {
            return workingSlots[slotIndex];
        }
        return null;
    }

    /// <summary>
    /// Köylüyü slota ata (slotIndex, villager sırası)
    /// </summary>
    public bool AssignVillagerToSlot(int slotIndex, Villager villager)
    {
        return AssignVillagerToSlotInternal(villager, slotIndex);
    }

    /// <summary>
    /// Köylüyü slota ata (villager, slotIndex sırası)
    /// </summary>
    public bool AssignVillagerToSlot(Villager villager, int slotIndex)
    {
        return AssignVillagerToSlotInternal(villager, slotIndex);
    }

    /// <summary>
    /// Köylüyü slota ata (internal)
    /// </summary>
    private bool AssignVillagerToSlotInternal(Villager villager, int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slotOccupants.Length)
        {
            Debug.LogWarning($"Invalid slot index: {slotIndex}");
            return false;
        }

        if (slotOccupants[slotIndex] != null)
        {
            Debug.LogWarning($"Slot {slotIndex} is already occupied!");
            return false;
        }

        slotOccupants[slotIndex] = villager;
        currentWorkerCount++;
        
        Debug.Log($"🏭 Villager assigned to {BuildingName} slot {slotIndex} ({currentWorkerCount}/{maxWorkers})");
        return true;
    }

    /// <summary>
    /// Slot index ile slotu serbest bırak
    /// </summary>
    public void ReleaseSlot(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < slotOccupants.Length && slotOccupants[slotIndex] != null)
        {
            slotOccupants[slotIndex] = null;
            currentWorkerCount = Mathf.Max(0, currentWorkerCount - 1);
            Debug.Log($"🏭 Slot {slotIndex} released ({currentWorkerCount}/{maxWorkers})");
        }
    }

    /// <summary>
    /// Köylüyü slottan çıkar
    /// </summary>
    public void ReleaseSlot(Villager villager)
    {
        for (int i = 0; i < slotOccupants.Length; i++)
        {
            if (slotOccupants[i] == villager)
            {
                slotOccupants[i] = null;
                currentWorkerCount = Mathf.Max(0, currentWorkerCount - 1);
                Debug.Log($"🏭 Villager released from {BuildingName} slot {i} ({currentWorkerCount}/{maxWorkers})");
                return;
            }
        }
    }

    /// <summary>
    /// Köylünün hangi slotta olduğunu bul
    /// </summary>
    public int GetVillagerSlotIndex(Villager villager)
    {
        for (int i = 0; i < slotOccupants.Length; i++)
        {
            if (slotOccupants[i] == villager)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Bu köylü bu binada çalışıyor mu?
    /// </summary>
    public bool IsVillagerWorking(Villager villager)
    {
        return GetVillagerSlotIndex(villager) >= 0;
    }

    /// <summary>
    /// UI'da gösterilecek durum metni
    /// </summary>
    public string GetWorkerStatusText()
    {
        return $"Workers: {currentWorkerCount}/{maxWorkers}";
    }

    /// <summary>
    /// Kaynak türü bilgisi (UI için)
    /// </summary>
    public string GetResourceTypeText()
    {
        return resourceType.ToString();
    }

    /// <summary>
    /// Tüm slotları serbest bırak (bina yıkıldığında)
    /// </summary>
    protected override void Die()
    {
        // Tüm çalışan köylüleri serbest bırak
        for (int i = 0; i < slotOccupants.Length; i++)
        {
            if (slotOccupants[i] != null)
            {
                Villager villager = slotOccupants[i];
                slotOccupants[i] = null;
                
                // Köylüye binadan ayrıldığını bildir
                villager.StopFarming();
            }
        }
        currentWorkerCount = 0;

        base.Die();
    }

    /// <summary>
    /// Editor'da slotları görselleştir
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        // Kaynak türüne göre renk
        Color slotColor = resourceType switch
        {
            ResourceType.Food => Color.green,
            ResourceType.Gold => Color.yellow,
            ResourceType.Wood => new Color(0.6f, 0.3f, 0f), // Kahverengi
            _ => Color.white
        };

        // Runtime'da slotOffsets kullan
        if (slotOffsets != null && slotOffsets.Length > 0)
        {
            for (int i = 0; i < slotOffsets.Length; i++)
            {
                Vector3 slotPos = GetSlotPosition(i);
                
                // Boş slot = kaynak rengi, dolu slot = kırmızı
                bool isOccupied = slotOccupants != null && i < slotOccupants.Length && slotOccupants[i] != null;
                Gizmos.color = isOccupied ? Color.red : slotColor;
                
                Gizmos.DrawWireSphere(slotPos, 0.5f);
                Gizmos.DrawLine(transform.position, slotPos);
            }
        }
        else
        {
            // Editor'da preview için (runtime öncesi)
            float avgDist = (slotMinDistance + slotMaxDistance) / 2f;
            
            Gizmos.color = slotColor;
            // 4 köşeye birer slot çiz
            Vector3[] corners = new Vector3[]
            {
                new Vector3(avgDist, 0.1f, avgDist),
                new Vector3(-avgDist, 0.1f, avgDist),
                new Vector3(avgDist, 0.1f, -avgDist),
                new Vector3(-avgDist, 0.1f, -avgDist)
            };
            
            foreach (var corner in corners)
            {
                Vector3 slotPos = transform.position + corner;
                Gizmos.DrawWireSphere(slotPos, 0.5f);
                Gizmos.DrawLine(transform.position, slotPos);
            }
        }
    }
}
