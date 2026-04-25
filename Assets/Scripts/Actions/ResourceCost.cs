using UnityEngine;

/// <summary>
/// Kaynak maliyeti yapısı - aksiyonlar için kullanılır
/// </summary>
[System.Serializable]
public struct ResourceCost
{
    [Tooltip("Odun maliyeti")]
    public int wood;
    
    [Tooltip("Yiyecek maliyeti")]
    public int food;
    
    [Tooltip("Altın maliyeti")]
    public int gold;

    public ResourceCost(int wood = 0, int food = 0, int gold = 0)
    {
        this.wood = wood;
        this.food = food;
        this.gold = gold;
    }

    /// <summary>
    /// Toplam maliyet
    /// </summary>
    public int Total => wood + food + gold;

    /// <summary>
    /// Maliyeti karşılayabilir miyiz?
    /// </summary>
    public bool CanAfford()
    {
        if (ResourceManager.Instance == null) return false;
        
        return ResourceManager.Instance.Wood >= wood &&
               ResourceManager.Instance.Food >= food &&
               ResourceManager.Instance.Gold >= gold;
    }

    /// <summary>
    /// Maliyeti harca
    /// </summary>
    public bool Spend()
    {
        if (!CanAfford()) return false;
        
        return ResourceManager.Instance.TrySpendResources(wood, food, gold);
    }

    /// <summary>
    /// Maliyet string'i (UI için)
    /// </summary>
    public override string ToString()
    {
        var parts = new System.Collections.Generic.List<string>();
        if (wood > 0) parts.Add($"Wood: {wood}");
        if (food > 0) parts.Add($"Food: {food}");
        if (gold > 0) parts.Add($"Gold: {gold}");
        return string.Join(", ", parts);
    }

    /// <summary>
    /// Boş maliyet mi?
    /// </summary>
    public bool IsZero => wood == 0 && food == 0 && gold == 0;
}

