using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Market (Pazar) - Age of Empires 3 tarzı ticaret ve upgrade sistemi
/// Building'den inherit eder, GetActions() ile aksiyonları UI'da gösterir
/// </summary>
public class Market : Building
{
    [Header("Market Settings")]
    [Tooltip("Kaynak toplama hız bonusu (%)")]
    [SerializeField] private float gatherBonus = 10f;
    
    [Tooltip("Ticaret için altın üretim hızı (saniyede)")]
    [SerializeField] private float goldGenerationRate = 0.5f;
    
    [Tooltip("Ticaret aktif mi?")]
    [SerializeField] private bool tradeEnabled = true;

    private float goldTimer = 0f;

    public float GatherBonus => gatherBonus;
    public float GoldGenerationRate => goldGenerationRate;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Update()
    {
        // İnşaat tamamlandıysa ve ticaret aktifse altın üret
        if (IsConstructed && tradeEnabled && goldGenerationRate > 0)
        {
            GenerateGold();
        }
    }

    private void GenerateGold()
    {
        goldTimer += Time.deltaTime;
        
        if (goldTimer >= 1f / goldGenerationRate)
        {
            goldTimer = 0f;
            
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.AddResource(ResourceType.Gold, 1);
            }
        }
    }

    /// <summary>
    /// Market'in yapabileceği aksiyonları döndürür
    /// Building.GetActions()'ı override eder - defaultActions'daki ScriptableObject'ları kullanır
    /// Inspector'da Trade ve Upgrade aksiyonlarını defaultActions listesine ekleyin
    /// </summary>
    public override List<UnitAction> GetActions()
    {
        var actions = new List<UnitAction>();

        // İnşaat tamamlanmamışsa aksiyon yok
        if (!IsConstructed)
        {
            return actions;
        }

        // Building'den gelen defaultActions'ı kullan
        // Inspector'da MarketTradeActionSO ve MarketUpgradeActionSO asset'leri eklenir
        foreach (var actionSO in DefaultActions)
        {
            if (actionSO != null)
            {
                // Upgrade ise ve zaten alınmışsa gösterme
                if (actionSO is MarketUpgradeActionSO upgradeAction)
                {
                    if (MarketManager.Instance != null && MarketManager.Instance.HasUpgrade(upgradeAction.upgradeName))
                    {
                        continue; // Bu upgrade zaten alınmış, atla
                    }
                }
                
                actions.Add(actionSO.ToUnitAction(this));
            }
        }

        return actions;
    }

    /// <summary>
    /// Ticareti aç/kapat
    /// </summary>
    public void SetTradeEnabled(bool enabled)
    {
        tradeEnabled = enabled;
    }
}

