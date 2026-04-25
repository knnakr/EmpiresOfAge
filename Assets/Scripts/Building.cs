using UnityEngine;
using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// Base building class with multiplayer support
/// MonoBehaviourPunCallbacks ile ağ senkronizasyonu
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class Building : MonoBehaviourPunCallbacks, ISelectable, IPunObservable
{
    [Header("Building Properties")]
    [SerializeField] private string buildingName = "Building";
    [SerializeField] private float maxHealth = 1000f;
    [SerializeField] private float currentHealth;
    [SerializeField] private float attackDamage = 0f;
    [SerializeField] private float attackRange = 0f;
    [SerializeField] private float attackSpeed = 0f;

    [Header("Population")]
    [Tooltip("Bu binanın sağladığı nüfus kapasitesi (Ev=10, TownCenter=10)")]
    [SerializeField] protected int populationProvide = 0;

    [Header("Actions (ScriptableObject)")]
    [Tooltip("Bu binanın aksiyonları - Inspector'da atanır")]
    [SerializeField] protected List<UnitActionSO> defaultActions = new List<UnitActionSO>();

    [Header("Construction Settings")]
    [Tooltip("İnşaat tamamlandı mı?")]
    [SerializeField] private bool isConstructed = true;
    
    [Tooltip("İnşaat ilerleme yüzdesi (0-100)")]
    [SerializeField] private float constructionProgress = 100f;
    
    [Tooltip("Toplam inşaat süresi (saniye) - 1 köylü ile")]
    [SerializeField] private float totalBuildTime = 30f;
    
    [Tooltip("İnşaat için gereken toplam iş miktarı (otomatik hesaplanır)")]
    [SerializeField] private float totalConstructionWork = 100f;
    
    [Tooltip("İnşaat sırasında gösterilecek model (opsiyonel)")]
    [SerializeField] private GameObject constructionModel;
    
    [Tooltip("Tamamlanınca gösterilecek model (opsiyonel)")]
    [SerializeField] private GameObject completedModel;
    
    [Header("Construction UI")]
    [Tooltip("İnşaat progress bar prefab'ı")]
    [SerializeField] private GameObject progressBarPrefab;
    
    [Tooltip("Progress bar'ın bina üstünden yükseklik offset'i (0.5 varsayılan)")]
    [SerializeField] private float progressBarHeightOffset = 0.5f;
    
    private GameObject progressBarInstance;
    private ConstructionProgressBar progressBarScript;

    [Header("Rally Point System")]
    [Tooltip("Toplanma noktası bayrak objesi (opsiyonel)")]
    [SerializeField] protected GameObject rallyFlagPrefab;
    
    [Tooltip("Toplanma noktası çizgisi için LineRenderer (opsiyonel)")]
    [SerializeField] protected LineRenderer rallyLineRenderer;
    
    protected Vector3 rallyPointPosition;
    protected GameObject rallyFlagInstance;
    protected bool isPlacingRallyPoint = false;
    protected bool hasRallyPoint = false;

    // Events
    public event Action<Building> OnConstructionComplete;
    public event Action<float> OnConstructionProgressChanged;

    // Properties
    public string BuildingName => buildingName;
    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public float AttackDamage => attackDamage;
    public float AttackRange => attackRange;
    public float AttackSpeed => attackSpeed;
    public int PopulationProvide => populationProvide;
    public bool IsConstructed => isConstructed;
    public float ConstructionProgress => constructionProgress;
    public float TotalConstructionWork => totalConstructionWork;
    public float TotalBuildTime => totalBuildTime;
    public float ConstructionProgressNormalized => constructionProgress / 100f;

    private bool hasAddedCapacityOnStart = false;

    protected virtual void Awake()
    {
        // İnşaat tamamlanmışsa full health, değilse progress'e göre health
        if (isConstructed)
        {
            currentHealth = maxHealth;
            constructionProgress = 100f;
            
            // MULTIPLAYER: Sadece sahip (owner) kapasite ekler
            bool isOwner = photonView == null || photonView.IsMine;
            
            // Sahne başında zaten inşa edilmiş binalar için kapasite ekle
            // AWAKE'te yapıyoruz ki Unit'lerin Start()'ından ÖNCE kapasite hazır olsun
            if (isOwner && populationProvide > 0 && PopulationManager.Instance != null)
            {
                PopulationManager.Instance.AddCapacity(populationProvide);
                hasAddedCapacityOnStart = true;
                Debug.Log($"🏠 {BuildingName} Awake'te kapasite ekledi: +{populationProvide}");
            }
        }
        else
        {
            // İnşaat sırasında health, progress'e orantılı
            currentHealth = (constructionProgress / 100f) * maxHealth * 0.5f; // Max %50 health during construction
        }
        
        UpdateConstructionVisuals();
    }

    protected virtual void Start()
    {
        // MULTIPLAYER: Sadece sahip (owner) kapasite ekler
        bool isOwner = photonView == null || photonView.IsMine;
        
        // Awake'te ekleyemediyse (PopulationManager henüz yoktuysa) burada dene
        if (isOwner && isConstructed && populationProvide > 0 && !hasAddedCapacityOnStart && PopulationManager.Instance != null)
        {
            PopulationManager.Instance.AddCapacity(populationProvide);
            hasAddedCapacityOnStart = true;
            Debug.Log($"🏠 {BuildingName} Start'ta kapasite ekledi: +{populationProvide}");
        }
    }

    // ISelectable implementation
    public string GetName() => buildingName;
    public float GetMaxHealth() => maxHealth;
    public float GetCurrentHealth() => currentHealth;
    public float GetAttackDamage() => attackDamage;
    public float GetAttackRange() => attackRange;
    public float GetAttackSpeed() => attackSpeed;
    public GameObject GetGameObject() => gameObject;
    
    /// <summary>
    /// Building'in yapabileceği aksiyonları döndürür
    /// Önce ScriptableObject bazlı aksiyonları ekler, sonra hardcoded olanları
    /// </summary>
    public virtual List<UnitAction> GetActions()
    {
        var actions = new List<UnitAction>();

        // İnşaat tamamlanmamışsa aksiyon yok
        if (!isConstructed)
        {
            return actions;
        }

        // ============================================
        // SCRIPTABLEOBJECT BAZLI AKSİYONLAR (YENİ SİSTEM)
        // ============================================
        foreach (var actionSO in defaultActions)
        {
            if (actionSO != null)
            {
                actions.Add(actionSO.ToUnitAction(this));
            }
        }

        // Eğer ScriptableObject aksiyonları varsa, hardcoded olanları ekleme
        if (defaultActions.Count > 0)
        {
            return actions;
        }

        // ============================================
        // GERİYE UYUMLULUK - HARDCODED AKSİYONLAR
        // (ScriptableObject tanımlı değilse kullanılır)
        // ============================================
        
        // Not: TownCenter sınıfı bu metodu override eder

        return actions;
    }

    /// <summary>
    /// ScriptableObject bazlı varsayılan aksiyonlar
    /// </summary>
    public List<UnitActionSO> DefaultActions => defaultActions;

    public virtual void OnSelected()
    {
        SelectableUIManager.Instance?.ShowUI(this);
        
        // Rally point görsellerini göster
        ShowRallyPointVisuals();
    }

    public virtual void OnDeselected()
    {
        // Rally point görsellerini gizle
        HideRallyPointVisuals();
    }

    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        Debug.Log($"[TakeDamage] {buildingName} took {damage} damage. Current HP: {currentHealth}");
        
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
    }

    /// <summary>
    /// Ağ üzerinden hasar gönder (RPC)
    /// </summary>
    public void NetworkTakeDamage(float damage)
    {
        Debug.Log($"[NetworkTakeDamage] Sending {damage} damage to {buildingName}");
        
        if (photonView != null)
        {
            photonView.RPC("RPC_TakeDamage", RpcTarget.All, damage);
        }
        else
        {
            TakeDamage(damage);
        }
    }

    /// <summary>
    /// RPC - Hasar al (tüm client'larda senkronize)
    /// </summary>
    [PunRPC]
    protected virtual void RPC_TakeDamage(float damage)
    {
        Debug.Log($"[RPC_TakeDamage] {buildingName} received RPC with {damage} damage");
        
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
    }

    protected virtual void Die()
    {
        // MULTIPLAYER: Sadece sahip (owner) kapasite azaltır
        bool isOwner = photonView == null || photonView.IsMine;
        
        // Nüfus kapasitesini azalt
        if (isOwner && populationProvide > 0 && PopulationManager.Instance != null)
        {
            PopulationManager.Instance.RemoveCapacity(populationProvide);
        }
        
        Debug.Log($"{buildingName} has been destroyed!");
        Destroy(gameObject);
    }

    protected virtual void OnDestroy()
    {
        // Uygulama kapanıyorsa veya sahne değişiyorsa işlem yapma
        if (!Application.isPlaying) return;
        if (PopulationManager.Instance == null) return;
        
        // MULTIPLAYER: Sadece sahip (owner) kapasite azaltır
        bool isOwner = photonView == null || photonView.IsMine;
        
        // Eğer hala sağlamsa ve kapasite eklenmişse (Die() çağrılmadıysa) kapasiteyi azalt
        if (isOwner && currentHealth > 0 && isConstructed && populationProvide > 0 && hasAddedCapacityOnStart)
        {
            PopulationManager.Instance.RemoveCapacity(populationProvide);
            Debug.Log($"🏠 {buildingName} yıkıldı (OnDestroy), kapasite azaldı: -{populationProvide}");
        }
    }

    #region Construction System

    /// <summary>
    /// Binayı inşaat modunda başlatır (yerleştirme sonrası çağrılır)
    /// </summary>
    public void StartConstruction()
    {
        Debug.Log($"🏗️ [{buildingName}] StartConstruction çağrıldı!");
        
        isConstructed = false;
        constructionProgress = 0f;
        currentHealth = maxHealth * 0.1f; // Başlangıçta %10 health
        
        // totalConstructionWork'ü totalBuildTime'a göre ayarla
        // 1 köylü saniyede 1 iş birimi yapar, toplam süre = totalBuildTime
        totalConstructionWork = totalBuildTime;
        
        Debug.Log($"🏗️ [{buildingName}] İnşaat ayarları: BuildTime={totalBuildTime}s, Work={totalConstructionWork}");
        
        UpdateConstructionVisuals();
        CreateProgressBar();
        
        Debug.Log($"🏗️ [{buildingName}] İnşaat başladı! Süre: {totalBuildTime}s");
    }

    /// <summary>
    /// Progress bar UI oluşturur
    /// </summary>
    private void CreateProgressBar()
    {
        Debug.Log($"🔧 CreateProgressBar çağrıldı: {buildingName} (GameObject: {gameObject.name})");
        
        if (progressBarInstance != null)
        {
            Debug.Log("⚠️ Progress bar zaten var, atlanıyor.");
            return;
        }

        // Prefab varsa kullan, yoksa dinamik oluştur
        if (progressBarPrefab != null)
        {
            Debug.Log($"📦 [{buildingName}] Prefab'dan progress bar oluşturuluyor...");
            progressBarInstance = Instantiate(progressBarPrefab, transform);
        }
        else
        {
            Debug.Log($"🔨 [{buildingName}] Dinamik progress bar oluşturuluyor... (heightOffset: {progressBarHeightOffset})");
            progressBarInstance = ConstructionProgressBar.CreateProgressBar(transform, progressBarHeightOffset);
        }

        if (progressBarInstance != null)
        {
            Debug.Log($"✅ [{buildingName}] Progress bar instance oluşturuldu: {progressBarInstance.name}");
            
            progressBarScript = progressBarInstance.GetComponent<ConstructionProgressBar>();
            if (progressBarScript != null)
            {
                // HeightOffset'i ayarla (prefab'dan geldiyse de geçerli olsun)
                progressBarScript.heightOffset = progressBarHeightOffset;
                progressBarScript.Initialize(this);
                Debug.Log($"✅ [{buildingName}] Progress bar başarıyla initialize edildi! Pozisyon: {progressBarInstance.transform.position}");
            }
            else
            {
                Debug.LogError($"❌ [{buildingName}] ConstructionProgressBar component bulunamadı!");
            }
        }
        else
        {
            Debug.LogError($"❌ [{buildingName}] Progress bar instance oluşturulamadı!");
        }
    }

    /// <summary>
    /// Progress bar'ı yok eder
    /// </summary>
    private void DestroyProgressBar()
    {
        if (progressBarInstance != null)
        {
            Destroy(progressBarInstance);
            progressBarInstance = null;
            progressBarScript = null;
        }
    }

    /// <summary>
    /// İnşaata katkı sağlar
    /// </summary>
    /// <param name="workAmount">Yapılan iş miktarı</param>
    /// <returns>İnşaat tamamlandı mı?</returns>
    public bool Construct(float workAmount)
    {
        if (isConstructed) return true;

        // Progress'i artır
        float progressIncrease = (workAmount / totalConstructionWork) * 100f;
        constructionProgress += progressIncrease;
        constructionProgress = Mathf.Clamp(constructionProgress, 0f, 100f);

        // Health'i progress'e göre güncelle (inşaat sırasında max %50)
        currentHealth = (constructionProgress / 100f) * maxHealth * 0.5f;

        // Event tetikle
        OnConstructionProgressChanged?.Invoke(constructionProgress);

        // İnşaat tamamlandı mı?
        if (constructionProgress >= 100f)
        {
            CompleteConstruction();
            return true;
        }

        return false;
    }

    /// <summary>
    /// İnşaatı tamamlar
    /// </summary>
    private void CompleteConstruction()
    {
        isConstructed = true;
        constructionProgress = 100f;
        currentHealth = maxHealth;
        
        // Progress bar'ı kaldır
        DestroyProgressBar();
        
        // MULTIPLAYER: Sadece sahip (owner) kapasite ekler
        bool isOwner = photonView == null || photonView.IsMine;
        
        // Nüfus kapasitesi ekle (sadece Start()'ta eklenmemişse)
        if (isOwner && !hasAddedCapacityOnStart && populationProvide > 0 && PopulationManager.Instance != null)
        {
            PopulationManager.Instance.AddCapacity(populationProvide);
            hasAddedCapacityOnStart = true; // OnDestroy'da doğru çalışması için
            Debug.Log($"🏠 {BuildingName} inşaat tamamlandı! +{populationProvide} kapasite");
        }
        
        UpdateConstructionVisuals();
        
        // Event tetikle
        OnConstructionComplete?.Invoke(this);
        
        Debug.Log($"✅ {buildingName} inşaatı tamamlandı!");
    }

    /// <summary>
    /// İnşaat görsellerini günceller
    /// </summary>
    private void UpdateConstructionVisuals()
    {
        // Construction model kontrolü
        if (constructionModel != null)
        {
            constructionModel.SetActive(!isConstructed);
        }
        
        // Completed model kontrolü
        if (completedModel != null)
        {
            completedModel.SetActive(isConstructed);
        }
        
        // Opsiyonel: İnşaat sırasında scale veya shader değişikliği yapılabilir
    }

    /// <summary>
    /// İnşaat durumunu kontrol eder - aksiyonlar için kullanılır
    /// </summary>
    public bool CanPerformActions()
    {
        return isConstructed;
    }

    /// <summary>
    /// İnşaat progress'ini yüzde olarak döndürür
    /// </summary>
    public string GetConstructionStatusText()
    {
        if (isConstructed)
        {
            return "Completed";
        }
        return $"Building... {constructionProgress:F0}%";
    }

    #endregion

    #region Rally Point System

    /// <summary>
    /// Rally point yerleştirme modunu başlatır (UI butonundan çağrılır)
    /// </summary>
    public virtual void SetRallyPoint()
    {
        if (!isConstructed)
        {
            Debug.Log("⚠️ Bina henüz tamamlanmadı, rally point ayarlanamaz!");
            return;
        }

        isPlacingRallyPoint = true;
        Debug.Log($"🚩 Rally point yerleştirme modu aktif: {buildingName}");
    }

    /// <summary>
    /// Rally point pozisyonunu ayarlar (mouse tıklaması ile)
    /// </summary>
    public void PlaceRallyPointAt(Vector3 position)
    {
        rallyPointPosition = position;
        hasRallyPoint = true;
        isPlacingRallyPoint = false;

        // Bayrak objesi oluştur veya taşı
        UpdateRallyFlagPosition();

        Debug.Log($"🚩 Rally point ayarlandı: {position}");
    }

    /// <summary>
    /// Rally point bayrağını günceller
    /// Her tıklamada eski bayrağı yok edip yenisini oluşturur
    /// </summary>
    private void UpdateRallyFlagPosition()
    {
        if (!hasRallyPoint) return;

        // Eski bayrağı yok et ve yenisini oluştur (pozisyon güncellemesi için)
        if (rallyFlagInstance != null)
        {
            Destroy(rallyFlagInstance);
            rallyFlagInstance = null;
        }

        // Yeni bayrak oluştur
        if (rallyFlagPrefab != null)
        {
            rallyFlagInstance = Instantiate(rallyFlagPrefab, rallyPointPosition, Quaternion.identity);
            rallyFlagInstance.name = $"{buildingName}_RallyFlag";
            
            // Bina seçiliyse göster
            rallyFlagInstance.SetActive(true);
        }
    }

    /// <summary>
    /// Rally point görsellerini gösterir (bina seçildiğinde)
    /// </summary>
    protected virtual void ShowRallyPointVisuals()
    {
        if (!hasRallyPoint || !isConstructed) return;

        // Bayrağı göster
        if (rallyFlagInstance != null)
        {
            rallyFlagInstance.SetActive(true);
        }
    }

    /// <summary>
    /// Rally point görsellerini gizler (bina seçimi kaldırıldığında)
    /// </summary>
    protected virtual void HideRallyPointVisuals()
    {
        // Bayrağı gizle
        if (rallyFlagInstance != null)
        {
            rallyFlagInstance.SetActive(false);
        }
    }

    /// <summary>
    /// Binadan rally point'e çizgi çizer
    /// </summary>
    protected virtual void UpdateRallyLine()
    {
        if (!hasRallyPoint || rallyLineRenderer == null) return;

        rallyLineRenderer.enabled = true;
        rallyLineRenderer.positionCount = 2;
        
        // Başlangıç: Binanın ortası (biraz yukarıda)
        Vector3 startPos = transform.position + Vector3.up * 2f;
        
        // Bitiş: Rally point (biraz yukarıda)
        Vector3 endPos = rallyPointPosition + Vector3.up * 0.5f;
        
        rallyLineRenderer.SetPosition(0, startPos);
        rallyLineRenderer.SetPosition(1, endPos);
    }

    /// <summary>
    /// Üretilen birimi rally point'e gönderir
    /// Alt sınıflar (TownCenter, Barracks) SpawnUnit sonrası bunu çağırmalı
    /// </summary>
    protected virtual void SendUnitToRallyPoint(GameObject unitObject)
    {
        if (!hasRallyPoint || unitObject == null) return;

        // Unit component'ini al
        Unit unit = unitObject.GetComponent<Unit>();
        if (unit != null)
        {
            // Rally point'e git
            unit.MoveToPosition(rallyPointPosition);
            Debug.Log($"➡️ {unit.UnitName} rally point'e gönderildi: {rallyPointPosition}");
        }
    }

    /// <summary>
    /// Rally point yerleştirme modunda mı?
    /// </summary>
    public bool IsPlacingRallyPoint => isPlacingRallyPoint;

    /// <summary>
    /// Rally point ayarlanmış mı?
    /// </summary>
    public bool HasRallyPoint => hasRallyPoint;

    /// <summary>
    /// Rally point pozisyonu
    /// </summary>
    public Vector3 RallyPointPosition => rallyPointPosition;

    #endregion

    #region Photon Network Sync

    /// <summary>
    /// Bu binanın sahibi (owner) bu client mı?
    /// </summary>
    public bool IsMine => photonView != null && photonView.IsMine;

    /// <summary>
    /// IPunObservable - Kritik değişkenleri senkronize et
    /// </summary>
    public virtual void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Sahip (Owner) verileri gönderir
            stream.SendNext(currentHealth);
            stream.SendNext(isConstructed);
            stream.SendNext(constructionProgress);
            stream.SendNext(hasRallyPoint);
            stream.SendNext(rallyPointPosition);
        }
        else
        {
            // Diğer oyuncular verileri alır
            currentHealth = (float)stream.ReceiveNext();
            isConstructed = (bool)stream.ReceiveNext();
            constructionProgress = (float)stream.ReceiveNext();
            hasRallyPoint = (bool)stream.ReceiveNext();
            rallyPointPosition = (Vector3)stream.ReceiveNext();
            
            // Görsel güncellemeler
            UpdateConstructionVisuals();
        }
    }

    /// <summary>
    /// RPC - İnşaat başlat (tüm client'larda)
    /// </summary>
    [PunRPC]
    public void RPC_StartConstruction()
    {
        StartConstruction();
    }

    /// <summary>
    /// Ağ üzerinden inşaat başlat
    /// </summary>
    public void NetworkStartConstruction()
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_StartConstruction", RpcTarget.All);
        }
    }

    /// <summary>
    /// RPC - İnşaata katkı sağla (tüm client'larda)
    /// </summary>
    [PunRPC]
    public void RPC_Construct(float workAmount)
    {
        Construct(workAmount);
    }

    /// <summary>
    /// Ağ üzerinden inşaat katkısı gönder
    /// </summary>
    public void NetworkConstruct(float workAmount)
    {
        if (photonView != null)
        {
            // Herkes görsün diye All'a gönder
            photonView.RPC("RPC_Construct", RpcTarget.All, workAmount);
        }
    }

    /// <summary>
    /// RPC - Rally point ayarla (tüm client'larda)
    /// </summary>
    [PunRPC]
    public void RPC_SetRallyPoint(Vector3 position)
    {
        PlaceRallyPointAt(position);
    }

    /// <summary>
    /// Ağ üzerinden rally point ayarla
    /// </summary>
    public void NetworkSetRallyPoint(Vector3 position)
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_SetRallyPoint", RpcTarget.All, position);
        }
    }

    #endregion
}

