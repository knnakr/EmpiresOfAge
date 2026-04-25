using UnityEngine;

/// <summary>
/// Ünite üretme aksiyonu
/// Binalar tarafından kullanılır - üretim kuyruğuna ekler
/// TownCenter ve Barracks için queue sistemi destekler
/// </summary>
[CreateAssetMenu(fileName = "New Spawn Action", menuName = "RTS/Actions/Spawn Unit Action")]
public class SpawnUnitActionSO : UnitActionSO
{
    [Header("Spawn Settings")]
    [Tooltip("Üretilecek ünite prefab'ı")]
    public GameObject unitPrefab;
    
    [Tooltip("Üretim süresi (saniye)")]
    public float productionTime = 10f;
    
    [Tooltip("Nüfus maliyeti")]
    public int populationCost = 1;

    /// <summary>
    /// Üniteyi üretim kuyruğuna ekler
    /// </summary>
    public override void Execute(ISelectable owner)
    {
        if (unitPrefab == null)
        {
            Debug.LogWarning($"SpawnUnitActionSO '{actionName}': Unit prefab is not assigned!");
            return;
        }

        if (owner == null)
        {
            Debug.LogWarning($"SpawnUnitActionSO '{actionName}': Owner is null!");
            return;
        }

        // Owner'ın GameObject'ini al
        GameObject ownerObj = owner.GetGameObject();
        if (ownerObj == null) return;

        // TownCenter ise kuyruk sistemini kullan (Barracks gibi)
        TownCenter townCenter = ownerObj.GetComponent<TownCenter>();
        if (townCenter != null)
        {
            // Cost bilgilerini al (ResourceCost struct)
            int foodCost = cost.food;
            int woodCost = cost.wood;
            int goldCost = cost.gold;
            
            // TownCenter kuyruğuna ekle
            townCenter.AddToQueue(
                unitPrefab, 
                icon,  // UnitActionSO'dan gelen icon
                productionTime, 
                foodCost, 
                woodCost, 
                goldCost, 
                populationCost, 
                actionName
            );
            return;
        }

        // Barracks ise kuyruk sistemini kullan
        Barracks barracks = ownerObj.GetComponent<Barracks>();
        if (barracks != null)
        {
            // Cost bilgilerini al (ResourceCost struct)
            int foodCost = cost.food;
            int woodCost = cost.wood;
            int goldCost = cost.gold;
            
            // Barracks kuyruğuna ekle
            barracks.AddToQueue(
                unitPrefab, 
                icon,  // UnitActionSO'dan gelen icon
                productionTime, 
                foodCost, 
                woodCost, 
                goldCost, 
                populationCost, 
                actionName
            );
            return;
        }

        // Genel Building için (diğer binalar - direkt spawn)
        Building building = ownerObj.GetComponent<Building>();
        if (building != null)
        {
            // Basit spawn - kuyruk sistemi olmayan binalar için
            SpawnUnitDirectly(building);
            return;
        }

        Debug.LogWarning($"SpawnUnitActionSO '{actionName}': Owner is not a valid building!");
    }

    /// <summary>
    /// Üniteyi direkt olarak spawn eder (kuyruk sistemi olmayan binalar için)
    /// </summary>
    private void SpawnUnitDirectly(Building building)
    {
        // Spawn pozisyonu - binanın önü
        Vector3 spawnPos = building.transform.position + building.transform.forward * 3f;
        
        // Üniteyi oluştur
        GameObject spawnedUnit = Instantiate(unitPrefab, spawnPos, Quaternion.identity);
        spawnedUnit.name = unitPrefab.name;

        Debug.Log($"⚔️ {actionName} üretildi: {spawnedUnit.name}");
    }

    /// <summary>
    /// Ünite üretilebilir mi kontrolü
    /// </summary>
    public override bool CanExecute(ISelectable owner)
    {
        // Temel kontroller
        if (!base.CanExecute(owner)) return false;

        // Prefab kontrolü
        if (unitPrefab == null) return false;

        // Owner bir Building mi?
        if (owner != null)
        {
            GameObject ownerObj = owner.GetGameObject();
            if (ownerObj != null)
            {
                Building building = ownerObj.GetComponent<Building>();
                if (building == null)
                {
                    return false; // Bina değilse ünite üretemez
                }

                // Bina inşaat halindeyse üretim yapılamaz
                if (!building.IsConstructed)
                {
                    return false;
                }

                // TownCenter için kuyruk kontrolü
                TownCenter townCenter = ownerObj.GetComponent<TownCenter>();
                if (townCenter != null)
                {
                    // Kuyruk dolu mu?
                    if (townCenter.QueueCount >= townCenter.MaxQueueSize)
                    {
                        return false;
                    }
                }

                // Barracks için kuyruk kontrolü
                Barracks barracks = ownerObj.GetComponent<Barracks>();
                if (barracks != null)
                {
                    // Kuyruk dolu mu?
                    if (barracks.IsQueueFull)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    public override string GetUnavailableReason(ISelectable owner)
    {
        string baseReason = base.GetUnavailableReason(owner);
        if (!string.IsNullOrEmpty(baseReason)) return baseReason;

        if (unitPrefab == null)
        {
            return "Ünite prefab'ı tanımlı değil!";
        }

        if (owner != null)
        {
            GameObject ownerObj = owner.GetGameObject();
            if (ownerObj != null)
            {
                Building building = ownerObj.GetComponent<Building>();
                if (building == null)
                {
                    return "Sadece binalar ünite üretebilir!";
                }

                if (!building.IsConstructed)
                {
                    return "Bina inşaat halinde!";
                }

                TownCenter townCenter = ownerObj.GetComponent<TownCenter>();
                if (townCenter != null && townCenter.QueueCount >= townCenter.MaxQueueSize)
                {
                    return "Üretim kuyruğu dolu!";
                }

                Barracks barracks = ownerObj.GetComponent<Barracks>();
                if (barracks != null && barracks.IsQueueFull)
                {
                    return "Üretim kuyruğu dolu!";
                }
            }
        }

        return "";
    }
}

