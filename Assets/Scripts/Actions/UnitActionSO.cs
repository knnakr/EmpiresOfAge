using UnityEngine;

/// <summary>
/// Abstract base class for all unit/building actions
/// ScriptableObject bazlı - Inspector'da asset olarak oluşturulabilir
/// </summary>
public abstract class UnitActionSO : ScriptableObject
{
    [Header("Action Info")]
    [Tooltip("Aksiyon adı (UI'da gösterilir)")]
    public string actionName = "Action";
    
    [Tooltip("Aksiyon ikonu")]
    public Sprite icon;
    
    [Tooltip("Aksiyon açıklaması (tooltip)")]
    [TextArea(2, 4)]
    public string description = "";
    
    [Tooltip("Kısayol tuşu")]
    public KeyCode hotKey = KeyCode.None;

    [Header("Cost")]
    [Tooltip("Kaynak maliyeti")]
    public ResourceCost cost;

    [Header("Requirements")]
    [Tooltip("Bu aksiyonu kullanabilmek için gereken bina (opsiyonel)")]
    public string requiredBuilding = "";
    
    [Tooltip("Bu aksiyonun kullanılabilmesi için gereken teknoloji (opsiyonel)")]
    public string requiredTechnology = "";

    /// <summary>
    /// Aksiyonu çalıştır
    /// </summary>
    /// <param name="owner">Aksiyonu çalıştıran obje (Unit, Building vb.)</param>
    public abstract void Execute(ISelectable owner);

    /// <summary>
    /// Bu aksiyon maliyeti hemen (butona basıldığında) mi harcar?
    /// Örn: Bina inşası gibi bazı aksiyonlarda maliyet, yerleştirme onaylandığında harcanmalıdır.
    /// Varsayılan: true
    /// </summary>
    protected virtual bool ShouldSpendOnExecute => true;

    /// <summary>
    /// Aksiyon çalıştırılabilir mi?
    /// </summary>
    /// <param name="owner">Aksiyonu çalıştırmak isteyen obje</param>
    /// <returns>True ise çalıştırılabilir</returns>
    public virtual bool CanExecute(ISelectable owner)
    {
        // Kaynak kontrolü
        if (!cost.IsZero && !cost.CanAfford())
        {
            return false;
        }

        // Alt sınıflar ek kontroller ekleyebilir
        return true;
    }

    /// <summary>
    /// Aksiyonun neden çalıştırılamadığını döndürür (UI feedback için)
    /// </summary>
    public virtual string GetUnavailableReason(ISelectable owner)
    {
        if (!cost.IsZero && !cost.CanAfford())
        {
            return "Yetersiz kaynak!";
        }
        return "";
    }

    /// <summary>
    /// Hotkey string'i (UI için)
    /// </summary>
    public string GetHotKeyString()
    {
        if (hotKey == KeyCode.None) return "";
        return hotKey.ToString().Replace("Alpha", "");
    }

    /// <summary>
    /// Bu aksiyonu UnitAction'a çevirir (geriye uyumluluk için)
    /// </summary>
    public UnitAction ToUnitAction(ISelectable owner)
    {
        bool canExecute = CanExecute(owner);
        
        return new UnitAction(
            actionName,
            icon,
            description,
            () => {
                if (CanExecute(owner))
                {
                    // Çoğu aksiyon için maliyeti hemen harca
                    if (ShouldSpendOnExecute && !cost.IsZero)
                    {
                        // Kaynak harcama başarısız olursa aksiyonu çalıştırma
                        if (!cost.Spend())
                        {
                            return;
                        }
                    }
                    Execute(owner);
                }
            },
            canExecute
        );
    }
}

