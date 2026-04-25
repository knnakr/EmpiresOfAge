using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Market sistemi yöneticisi - Singleton
/// Age of Empires 3 tarzı dinamik ticaret ve upgrade sistemi
/// </summary>
public class MarketManager : MonoBehaviour
{
    public static MarketManager Instance { get; private set; }

    [Header("Trade Settings")]
    [Tooltip("Her işlemde alınan/satılan kaynak miktarı")]
    [SerializeField] private int tradeAmount = 100;

    [Header("Food Prices")]
    [SerializeField] private int foodBuyPrice = 110;
    [SerializeField] private int foodSellPrice = 90;

    [Header("Wood Prices")]
    [SerializeField] private int woodBuyPrice = 110;
    [SerializeField] private int woodSellPrice = 90;

    [Header("Price Limits")]
    [SerializeField] private int minPrice = 40;
    [SerializeField] private int maxPrice = 160;
    [SerializeField] private int priceChangeAmount = 1;

    [Header("Gather Rate Modifiers (from upgrades)")]
    [SerializeField] private float foodGatherRateMultiplier = 1f;
    [SerializeField] private float woodGatherRateMultiplier = 1f;
    [SerializeField] private float goldGatherRateMultiplier = 1f;

    [Header("Purchased Upgrades")]
    [SerializeField] private List<string> purchasedUpgradeNames = new List<string>();

    // Events
    public event Action<ResourceType, int, int> OnPriceChanged; // resourceType, buyPrice, sellPrice
    public event Action<string> OnUpgradePurchased; // upgradeName
    public event Action<ResourceType, float> OnGatherRateChanged; // resourceType, multiplier

    // Properties
    public int TradeAmount => tradeAmount;
    public int FoodBuyPrice => foodBuyPrice;
    public int FoodSellPrice => foodSellPrice;
    public int WoodBuyPrice => woodBuyPrice;
    public int WoodSellPrice => woodSellPrice;
    public float FoodGatherRateMultiplier => foodGatherRateMultiplier;
    public float WoodGatherRateMultiplier => woodGatherRateMultiplier;
    public float GoldGatherRateMultiplier => goldGatherRateMultiplier;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    #region Trading System

    /// <summary>
    /// Kaynak satın al (Gold ile)
    /// </summary>
    public bool BuyResource(ResourceType type)
    {
        if (type == ResourceType.Gold)
        {
            Debug.LogWarning("Gold ile Gold alınamaz!");
            return false;
        }

        int goldCost = GetBuyPrice(type);

        if (ResourceManager.Instance == null)
        {
            Debug.LogError("ResourceManager bulunamadı!");
            return false;
        }

        if (ResourceManager.Instance.Gold < goldCost)
        {
            Debug.LogWarning($"Yetersiz Gold! Gerekli: {goldCost}, Mevcut: {ResourceManager.Instance.Gold}");
            return false;
        }

        // Gold harca
        ResourceManager.Instance.SpendResource(ResourceType.Gold, goldCost);

        // Kaynak ekle
        ResourceManager.Instance.AddResource(type, tradeAmount);

        // Fiyatı güncelle (alım yapıldı → fiyat artar)
        UpdatePriceOnBuy(type);

        Debug.Log($"💰 ALIŞ: {tradeAmount} {type} alındı, {goldCost} Gold harcandı.");

        return true;
    }

    /// <summary>
    /// Kaynak sat (Gold karşılığı)
    /// </summary>
    public bool SellResource(ResourceType type)
    {
        if (type == ResourceType.Gold)
        {
            Debug.LogWarning("Gold satılamaz!");
            return false;
        }

        int goldEarned = GetSellPrice(type);

        if (ResourceManager.Instance == null)
        {
            Debug.LogError("ResourceManager bulunamadı!");
            return false;
        }

        if (ResourceManager.Instance.GetResource(type) < tradeAmount)
        {
            Debug.LogWarning($"Yetersiz {type}! Gerekli: {tradeAmount}");
            return false;
        }

        // Kaynak harca
        ResourceManager.Instance.SpendResource(type, tradeAmount);

        // Gold ekle
        ResourceManager.Instance.AddResource(ResourceType.Gold, goldEarned);

        // Fiyatı güncelle (satım yapıldı → fiyat düşer)
        UpdatePriceOnSell(type);

        Debug.Log($"💰 SATIŞ: {tradeAmount} {type} satıldı, {goldEarned} Gold kazanıldı.");

        return true;
    }

    /// <summary>
    /// Alım fiyatını getir
    /// </summary>
    public int GetBuyPrice(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Food: return foodBuyPrice;
            case ResourceType.Wood: return woodBuyPrice;
            default: return 100;
        }
    }

    /// <summary>
    /// Satış fiyatını getir
    /// </summary>
    public int GetSellPrice(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Food: return foodSellPrice;
            case ResourceType.Wood: return woodSellPrice;
            default: return 100;
        }
    }

    private void UpdatePriceOnBuy(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Food:
                foodBuyPrice = Mathf.Clamp(foodBuyPrice + priceChangeAmount, minPrice, maxPrice);
                foodSellPrice = Mathf.Clamp(foodSellPrice + priceChangeAmount, minPrice, maxPrice);
                OnPriceChanged?.Invoke(ResourceType.Food, foodBuyPrice, foodSellPrice);
                break;
            case ResourceType.Wood:
                woodBuyPrice = Mathf.Clamp(woodBuyPrice + priceChangeAmount, minPrice, maxPrice);
                woodSellPrice = Mathf.Clamp(woodSellPrice + priceChangeAmount, minPrice, maxPrice);
                OnPriceChanged?.Invoke(ResourceType.Wood, woodBuyPrice, woodSellPrice);
                break;
        }
    }

    private void UpdatePriceOnSell(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Food:
                foodBuyPrice = Mathf.Clamp(foodBuyPrice - priceChangeAmount, minPrice, maxPrice);
                foodSellPrice = Mathf.Clamp(foodSellPrice - priceChangeAmount, minPrice, maxPrice);
                OnPriceChanged?.Invoke(ResourceType.Food, foodBuyPrice, foodSellPrice);
                break;
            case ResourceType.Wood:
                woodBuyPrice = Mathf.Clamp(woodBuyPrice - priceChangeAmount, minPrice, maxPrice);
                woodSellPrice = Mathf.Clamp(woodSellPrice - priceChangeAmount, minPrice, maxPrice);
                OnPriceChanged?.Invoke(ResourceType.Wood, woodBuyPrice, woodSellPrice);
                break;
        }
    }

    /// <summary>
    /// Belirli bir kaynak için satın alma yapılabilir mi?
    /// </summary>
    public bool CanBuyResource(ResourceType type)
    {
        if (type == ResourceType.Gold) return false;
        return ResourceManager.Instance != null && 
               ResourceManager.Instance.Gold >= GetBuyPrice(type);
    }

    /// <summary>
    /// Belirli bir kaynak için satış yapılabilir mi?
    /// </summary>
    public bool CanSellResource(ResourceType type)
    {
        if (type == ResourceType.Gold) return false;
        return ResourceManager.Instance != null && 
               ResourceManager.Instance.GetResource(type) >= tradeAmount;
    }

    #endregion

    #region Upgrade System

    /// <summary>
    /// Upgrade satın al
    /// </summary>
    public bool PurchaseUpgrade(string upgradeName, int goldCost, ResourceType targetResource, float bonusValue)
    {
        // Zaten alınmış mı?
        if (HasUpgrade(upgradeName))
        {
            Debug.LogWarning($"{upgradeName} zaten araştırıldı!");
            return false;
        }

        // Maliyet kontrolü
        if (ResourceManager.Instance == null || ResourceManager.Instance.Gold < goldCost)
        {
            Debug.LogWarning($"Yetersiz Gold! Gerekli: {goldCost}");
            return false;
        }

        // Maliyeti harca
        ResourceManager.Instance.SpendResource(ResourceType.Gold, goldCost);

        // Upgrade'i kaydet
        purchasedUpgradeNames.Add(upgradeName);

        // Efekti uygula
        ApplyGatherRateBonus(targetResource, bonusValue);

        // Event tetikle
        OnUpgradePurchased?.Invoke(upgradeName);

        Debug.Log($"🔬 UPGRADE: {upgradeName} araştırıldı! {targetResource} gather rate +%{bonusValue * 100:F0}");

        return true;
    }

    /// <summary>
    /// Toplama hızı bonusu uygula
    /// </summary>
    private void ApplyGatherRateBonus(ResourceType targetResource, float bonus)
    {
        switch (targetResource)
        {
            case ResourceType.Food:
                foodGatherRateMultiplier += bonus;
                Debug.Log($"📈 Food Gather Rate Multiplier: {foodGatherRateMultiplier}");
                OnGatherRateChanged?.Invoke(ResourceType.Food, foodGatherRateMultiplier);
                break;
            case ResourceType.Wood:
                woodGatherRateMultiplier += bonus;
                Debug.Log($"📈 Wood Gather Rate Multiplier: {woodGatherRateMultiplier}");
                OnGatherRateChanged?.Invoke(ResourceType.Wood, woodGatherRateMultiplier);
                break;
            case ResourceType.Gold:
                goldGatherRateMultiplier += bonus;
                Debug.Log($"📈 Gold Gather Rate Multiplier: {goldGatherRateMultiplier}");
                OnGatherRateChanged?.Invoke(ResourceType.Gold, goldGatherRateMultiplier);
                break;
        }
    }

    /// <summary>
    /// Belirli kaynak için gather rate çarpanını al
    /// </summary>
    public float GetGatherRateMultiplier(ResourceType type)
    {
        float multiplier;
        switch (type)
        {
            case ResourceType.Food: 
                multiplier = foodGatherRateMultiplier;
                break;
            case ResourceType.Wood: 
                multiplier = woodGatherRateMultiplier;
                break;
            case ResourceType.Gold: 
                multiplier = goldGatherRateMultiplier;
                break;
            default: 
                multiplier = 1f;
                break;
        }
        Debug.Log($"🔍 GetGatherRateMultiplier({type}) = {multiplier}");
        return multiplier;
    }

    /// <summary>
    /// Upgrade zaten alınmış mı?
    /// </summary>
    public bool HasUpgrade(string upgradeName)
    {
        return purchasedUpgradeNames.Contains(upgradeName);
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Tüm fiyatları sıfırla (başlangıç değerlerine)
    /// </summary>
    public void ResetAllPrices()
    {
        foodBuyPrice = 110;
        foodSellPrice = 90;
        woodBuyPrice = 110;
        woodSellPrice = 90;

        OnPriceChanged?.Invoke(ResourceType.Food, foodBuyPrice, foodSellPrice);
        OnPriceChanged?.Invoke(ResourceType.Wood, woodBuyPrice, woodSellPrice);
    }

    /// <summary>
    /// Tüm upgrade'leri sıfırla
    /// </summary>
    public void ResetAllUpgrades()
    {
        purchasedUpgradeNames.Clear();
        foodGatherRateMultiplier = 1f;
        woodGatherRateMultiplier = 1f;
        goldGatherRateMultiplier = 1f;

        OnGatherRateChanged?.Invoke(ResourceType.Food, foodGatherRateMultiplier);
        OnGatherRateChanged?.Invoke(ResourceType.Wood, woodGatherRateMultiplier);
        OnGatherRateChanged?.Invoke(ResourceType.Gold, goldGatherRateMultiplier);
    }

    #endregion
}
