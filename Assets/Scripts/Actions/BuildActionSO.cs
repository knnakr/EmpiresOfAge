using UnityEngine;

/// <summary>
/// Bina yerleştirme aksiyonu
/// Köylü tarafından kullanılır - BuildingPlacementManager'ı tetikler
/// </summary>
[CreateAssetMenu(fileName = "New Build Action", menuName = "RTS/Actions/Build Action")]
public class BuildActionSO : UnitActionSO
{
    [Header("Build Settings")]
    [Tooltip("İnşa edilecek bina prefab'ı")]
    public GameObject buildingPrefab;

    /// <summary>
    /// Build aksiyonlarında maliyet, butona basıldığında değil
    /// bina gerçekten yere yerleştirildiğinde harcanmalıdır.
    /// Bu yüzden temel davranışı override ediyoruz.
    /// </summary>
    protected override bool ShouldSpendOnExecute => false;

    /// <summary>
    /// Bina yerleştirme modunu başlatır
    /// </summary>
    public override void Execute(ISelectable owner)
    {
        if (buildingPrefab == null)
        {
            Debug.LogWarning($"BuildActionSO '{actionName}': Building prefab is not assigned!");
            return;
        }

        // BuildingPlacementManager'ı kullanarak yerleştirme modunu başlat
        if (BuildingPlacementManager.Instance != null)
        {
            // Maliyeti hemen harcamıyoruz, sadece bilgiyi gönderiyoruz.
            // Gerçek harcama, bina yere yerleştirildiğinde yapılacak.
            BuildingPlacementManager.Instance.SelectBuilding(buildingPrefab, cost);
            Debug.Log($"🏗️ Build mode started: {actionName}");
        }
        else
        {
            Debug.LogError("BuildingPlacementManager.Instance is null! Make sure it exists in the scene.");
        }
    }

    /// <summary>
    /// Bina inşa edilebilir mi kontrolü
    /// </summary>
    public override bool CanExecute(ISelectable owner)
    {
        // Temel kontroller (kaynak kontrolü)
        if (!base.CanExecute(owner)) return false;

        // Prefab kontrolü
        if (buildingPrefab == null) return false;

        // Owner bir Villager mı? (Sadece köylüler inşaat yapabilir)
        if (owner != null)
        {
            GameObject ownerObj = owner.GetGameObject();
            if (ownerObj != null)
            {
                Villager villager = ownerObj.GetComponent<Villager>();
                if (villager == null)
                {
                    return false;
                }
            }
        }

        // Population kapasitesi kontrolü (Ev gibi kapasite sağlayan binalar için)
        if (!CanBuildPopulationBuilding())
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Nüfus kapasitesi sağlayan bina inşa edilebilir mi?
    /// Maksimum limite ulaşıldıysa ev yapılamaz
    /// </summary>
    private bool CanBuildPopulationBuilding()
    {
        if (buildingPrefab == null) return true;
        if (PopulationManager.Instance == null) return true;

        // Prefab'daki Building component'ini kontrol et
        Building building = buildingPrefab.GetComponent<Building>();
        if (building == null) return true;

        // Bu bina kapasite sağlıyor mu?
        if (building.PopulationProvide > 0)
        {
            // Mevcut kapasite + bu binanın sağlayacağı kapasite > max limit mi?
            int currentCapacity = PopulationManager.Instance.PopulationCapacity;
            int maxLimit = PopulationManager.Instance.MaxPopulationLimit;

            if (currentCapacity >= maxLimit)
            {
                return false; // Zaten maksimum kapasitede, daha fazla ev yapılamaz
            }
        }

        return true;
    }

    public override string GetUnavailableReason(ISelectable owner)
    {
        string baseReason = base.GetUnavailableReason(owner);
        if (!string.IsNullOrEmpty(baseReason)) return baseReason;

        if (buildingPrefab == null)
        {
            return "Bina prefab'ı tanımlı değil!";
        }

        // Owner kontrolü
        if (owner != null)
        {
            GameObject ownerObj = owner.GetGameObject();
            if (ownerObj != null && ownerObj.GetComponent<Villager>() == null)
            {
                return "Sadece köylüler inşaat yapabilir!";
            }
        }

        // Population kontrolü
        if (!CanBuildPopulationBuilding())
        {
            return "Maksimum nüfus kapasitesine ulaşıldı!";
        }

        return "";
    }
}

