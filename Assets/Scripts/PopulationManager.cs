using UnityEngine;
using System;

/// <summary>
/// Nüfus Yönetim Sistemi - Age of Empires 3 tarzı
/// Singleton - PopulationManager.Instance ile erişim
/// </summary>
[DefaultExecutionOrder(-100)] // Diğer scriptlerden ÖNCE çalış
public class PopulationManager : MonoBehaviour
{
    public static PopulationManager Instance { get; private set; }

    [Header("Population Settings")]
    [Tooltip("Oyun başlangıcındaki nüfus kapasitesi (Town Center'dan)")]
    [SerializeField] private int startingCapacity = 10;
    
    [Tooltip("Maksimum nüfus limiti (ne kadar ev yaparsan yap geçilemez)")]
    [SerializeField] private int maxPopulationLimit = 200;

    [Header("Current State (Read Only)")]
    [SerializeField] private int currentPopulation = 0;
    [SerializeField] private int populationCapacity = 0;

    // Events
    public event Action<int, int> OnPopulationChanged; // (current, capacity)
    public event Action OnPopulationFull;

    // Properties
    public int CurrentPopulation => currentPopulation;
    public int PopulationCapacity => populationCapacity;
    public int MaxPopulationLimit => maxPopulationLimit;
    public int AvailablePopulation => populationCapacity - currentPopulation;
    public bool IsPopulationFull => currentPopulation >= populationCapacity;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // Kapasiteyi hemen 0'dan başlat (Start'ta değil Awake'te)
            populationCapacity = 0;
            currentPopulation = 0;
            Debug.Log($"🏛️ PopulationManager Awake - Hazır!");
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // UI'ı güncelle (binalar zaten kapasite eklemiş olabilir)
        NotifyPopulationChanged();
        Debug.Log($"🏛️ PopulationManager Start - Kapasite: {populationCapacity}");
    }

    /// <summary>
    /// Birim üretimi için yer var mı kontrol et
    /// </summary>
    public bool CanAddPopulation(int amount)
    {
        return (currentPopulation + amount) <= populationCapacity;
    }

    /// <summary>
    /// Birim üretildiğinde nüfusu artır
    /// </summary>
    public bool AddPopulation(int amount)
    {
        if (!CanAddPopulation(amount))
        {
            Debug.LogWarning($"❌ Nüfus kapasitesi dolu! ({currentPopulation}/{populationCapacity})");
            OnPopulationFull?.Invoke();
            return false;
        }

        currentPopulation += amount;
        NotifyPopulationChanged();
        Debug.Log($"👥 Nüfus arttı: {currentPopulation}/{populationCapacity}");
        return true;
    }

    /// <summary>
    /// Birim öldüğünde nüfusu azalt
    /// </summary>
    public void RemovePopulation(int amount)
    {
        currentPopulation = Mathf.Max(0, currentPopulation - amount);
        NotifyPopulationChanged();
        Debug.Log($"👥 Nüfus azaldı: {currentPopulation}/{populationCapacity}");
    }

    /// <summary>
    /// Bina inşa edildiğinde kapasite ekle (Ev, Town Center vb.)
    /// </summary>
    public void AddCapacity(int amount)
    {
        int newCapacity = populationCapacity + amount;
        
        // Maksimum limiti aşma
        populationCapacity = Mathf.Min(newCapacity, maxPopulationLimit);
        
        NotifyPopulationChanged();
        Debug.Log($"🏠 Kapasite arttı: {populationCapacity}/{maxPopulationLimit}");
    }

    /// <summary>
    /// Bina yıkıldığında kapasiteyi azalt
    /// </summary>
    public void RemoveCapacity(int amount)
    {
        populationCapacity = Mathf.Max(0, populationCapacity - amount);
        NotifyPopulationChanged();
        Debug.Log($"🏠 Kapasite azaldı: {populationCapacity}/{maxPopulationLimit}");
        
        // Kapasite düştüyse ve nüfus aşıyorsa uyarı ver
        if (currentPopulation > populationCapacity)
        {
            Debug.LogWarning($"⚠️ Nüfus kapasiteyi aşıyor! ({currentPopulation}/{populationCapacity})");
        }
    }

    /// <summary>
    /// Nüfus durumunu string olarak döndür (UI için)
    /// </summary>
    public string GetPopulationString()
    {
        return $"{currentPopulation}/{populationCapacity}";
    }

    /// <summary>
    /// Event'i tetikle
    /// </summary>
    private void NotifyPopulationChanged()
    {
        OnPopulationChanged?.Invoke(currentPopulation, populationCapacity);
    }

    /// <summary>
    /// Debug için - Inspector'dan test
    /// </summary>
    [ContextMenu("Debug: Add 5 Population")]
    private void DebugAddPopulation()
    {
        AddPopulation(5);
    }

    [ContextMenu("Debug: Add 10 Capacity")]
    private void DebugAddCapacity()
    {
        AddCapacity(10);
    }
}

