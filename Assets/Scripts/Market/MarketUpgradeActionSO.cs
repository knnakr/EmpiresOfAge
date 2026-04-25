using UnityEngine;

/// <summary>
/// Market upgrade aksiyonu (Hunting Dogs, Gang Saw, Placer Mines vb.)
/// ScriptableObject - Inspector'da asset olarak oluşturulur
/// </summary>
[CreateAssetMenu(fileName = "NewMarketUpgrade", menuName = "RTS/Market/Market Upgrade")]
public class MarketUpgradeActionSO : UnitActionSO
{
    [Header("Upgrade Settings")]
    [Tooltip("Upgrade benzersiz ismi (kayıt için)")]
    public string upgradeName = "Upgrade";
    
    [Tooltip("Hangi kaynak toplama hızını etkiliyor")]
    public ResourceType targetResource = ResourceType.Food;
    
    [Tooltip("Bonus değeri (1.0 = %100 artış, 2x hız)")]
    [Range(0f, 3f)]
    public float bonusValue = 1.0f;
    
    [Tooltip("Gold maliyeti")]
    public int goldCost = 150;

    /// <summary>
    /// Aksiyonu çalıştır - Upgrade satın al
    /// </summary>
    public override void Execute(ISelectable owner)
    {
        if (MarketManager.Instance == null)
        {
            Debug.LogError("MarketManager bulunamadı!");
            return;
        }

        bool success = MarketManager.Instance.PurchaseUpgrade(upgradeName, goldCost, targetResource, bonusValue);
        
        // UI'ı güncelle
        if (success && SelectableUIManager.Instance != null)
        {
            SelectableUIManager.Instance.ShowUI(owner);
        }
    }

    /// <summary>
    /// Aksiyon çalıştırılabilir mi?
    /// </summary>
    public override bool CanExecute(ISelectable owner)
    {
        if (MarketManager.Instance == null) return false;
        
        // Zaten alınmışsa çalıştırılamaz
        if (MarketManager.Instance.HasUpgrade(upgradeName)) return false;
        
        // Gold yeterli mi?
        if (ResourceManager.Instance == null) return false;
        return ResourceManager.Instance.Gold >= goldCost;
    }

    /// <summary>
    /// Neden çalıştırılamıyor?
    /// </summary>
    public override string GetUnavailableReason(ISelectable owner)
    {
        if (MarketManager.Instance == null)
            return "Pazar mevcut değil!";

        if (MarketManager.Instance.HasUpgrade(upgradeName))
            return "Zaten araştırıldı!";

        if (ResourceManager.Instance == null || ResourceManager.Instance.Gold < goldCost)
            return $"Yetersiz Gold! ({goldCost}G gerekli)";

        return "";
    }

    /// <summary>
    /// Upgrade action için maliyet Execute'da harcanmaz, MarketManager içinde harcanır
    /// </summary>
    protected override bool ShouldSpendOnExecute => false;
}
