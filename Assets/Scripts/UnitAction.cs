using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Seçilebilir objelerin (Unit, Building) yapabileceği aksiyonlar
/// Grid UI'da buton olarak gösterilir
/// </summary>
[System.Serializable]
public class UnitAction
{
    [Tooltip("Aksiyon ismi (örn: 'Gather Wood', 'Train Unit')")]
    public string actionName;
    
    [Tooltip("Aksiyon ikonu (UI'da gösterilir)")]
    public Sprite actionIcon;
    
    [Tooltip("Aksiyon açıklaması (tooltip için)")]
    public string description;
    
    [Tooltip("Bu aksiyon aktif mi? (Kaynaklar yeterliyse true)")]
    public bool isAvailable = true;

    // Callback action (bu aksiyon çağrıldığında ne olacak)
    private System.Action callback;

    /// <summary>
    /// Constructor
    /// </summary>
    public UnitAction(string name, Sprite icon, string desc, System.Action onExecute, bool available = true)
    {
        actionName = name;
        actionIcon = icon;
        description = desc;
        callback = onExecute;
        isAvailable = available;
    }

    /// <summary>
    /// Aksiyonu çalıştır
    /// </summary>
    public void Execute()
    {
        // isAvailable kontrolü kaldırıldı - callback içinde CanExecute kontrolü var
        if (callback != null)
        {
            callback.Invoke();
        }
    }

    /// <summary>
    /// Aksiyon kullanılabilir mi?
    /// </summary>
    public bool IsAvailable()
    {
        return isAvailable;
    }
}

