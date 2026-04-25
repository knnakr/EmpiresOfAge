using UnityEngine;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// Base class for all units (Villager, Soldier, Archer, etc.)
/// Provides common functionality: movement, health, combat stats
/// Multiplayer: MonoBehaviourPunCallbacks ile ağ senkronizasyonu
/// </summary>
[RequireComponent(typeof(UnitMovement))]
[RequireComponent(typeof(PhotonView))]
public abstract class Unit : MonoBehaviourPunCallbacks, ISelectable, IPunObservable
{
    [Header("Unit Properties")]
    [SerializeField] protected string unitName = "Unit";
    [SerializeField] protected float maxHealth = 100f;
    [SerializeField] protected float currentHealth;
    [SerializeField] protected float attackDamage = 5f;
    [SerializeField] protected float attackRange = 1.5f;
    [SerializeField] protected float attackSpeed = 1.0f;

    [Header("Population")]
    [Tooltip("Bu birimin nüfus maliyeti")]
    [SerializeField] protected int populationCost = 1;

    [Header("Unit Type")]
    [SerializeField] protected UnitType unitType = UnitType.Civilian;

    [Header("Actions (ScriptableObject)")]
    [Tooltip("Bu ünitenin varsayılan aksiyonları - Inspector'da atanır")]
    [SerializeField] protected List<UnitActionSO> defaultActions = new List<UnitActionSO>();

    [Header("Death Settings")]
    [Tooltip("Ölümden sonra objenin yok edilme süresi")]
    [SerializeField] protected float destroyDelay = 3f;
    
    // Death State
    protected bool isDead = false;

    protected UnitMovement movement;

    public string UnitName => unitName;
    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public float AttackDamage => attackDamage;
    public float AttackRange => attackRange;
    public float AttackSpeed => attackSpeed;
    public int PopulationCost => populationCost;
    public UnitMovement Movement => movement;
    public UnitType Type => unitType;
    public bool IsDead => isDead;

    protected virtual void Awake()
    {
        currentHealth = maxHealth;
        movement = GetComponent<UnitMovement>();
        
        if (movement == null)
        {
            Debug.LogError($"UnitMovement component not found on {unitName}!");
        }
        
        // PhotonView varsa, bu script'i otomatik olarak observed list'e ekle
        if (photonView != null && !photonView.ObservedComponents.Contains(this))
        {
            photonView.ObservedComponents.Add(this);
        }
    }

    protected virtual void Start()
    {
        // MULTIPLAYER: Sadece sahip (owner) nüfus ekler
        // Diğer oyuncuların birimleri kendi PopulationManager'larını etkilememeli
        bool isOwner = photonView == null || photonView.IsMine;
        
        if (isOwner && PopulationManager.Instance != null)
        {
            bool success = PopulationManager.Instance.AddPopulation(populationCost);
            Debug.Log($"👥 {unitName} nüfus ekledi: {populationCost} (başarılı: {success})");
        }
        else if (!isOwner)
        {
            // Başka oyuncunun birimi - nüfus ekleme
            Debug.Log($"👥 {unitName} başka oyuncuya ait - nüfus eklenmedi");
        }
        else
        {
            Debug.LogWarning($"⚠️ {unitName}: PopulationManager.Instance NULL! Nüfus eklenemedi.");
        }
    }

    // ISelectable implementation
    public string GetName() => unitName;
    public float GetMaxHealth() => maxHealth;
    public float GetCurrentHealth() => currentHealth;
    public float GetAttackDamage() => attackDamage;
    public float GetAttackRange() => attackRange;
    public float GetAttackSpeed() => attackSpeed;
    public GameObject GetGameObject() => gameObject;
    
    /// <summary>
    /// Bu ünitenin yapabileceği aksiyonları döndürür.
    /// ScriptableObject bazlı aksiyonları UnitAction'a çevirir.
    /// Alt sınıflar bu metodu override ederek ek aksiyonlar ekleyebilir.
    /// </summary>
    public virtual List<UnitAction> GetActions()
    {
        var actions = new List<UnitAction>();
        
        // ScriptableObject bazlı aksiyonları UnitAction'a çevir
        foreach (var actionSO in defaultActions)
        {
            if (actionSO != null)
            {
                actions.Add(actionSO.ToUnitAction(this));
            }
        }
        
        return actions;
    }

    /// <summary>
    /// Hedeflenen objeye göre dinamik aksiyonlar döndürür.
    /// Örn: Ağaca sağ tıklandığında "Gather Wood" aksiyonu
    /// </summary>
    /// <param name="target">Hedeflenen obje (Resource, Building vb.)</param>
    public virtual List<UnitAction> GetContextActions(ISelectable target)
    {
        // Varsayılan olarak boş, alt sınıflar override edebilir
        return new List<UnitAction>();
    }

    /// <summary>
    /// ScriptableObject bazlı varsayılan aksiyonlar
    /// </summary>
    public List<UnitActionSO> DefaultActions => defaultActions;

    public virtual void OnSelected()
    {
        // Show appropriate UI based on unit type
        ShowUnitUI();
        
        if (movement != null)
        {
            movement.SetSelected(true);
        }
        
        Debug.Log($"{unitName} ({unitType}) selected");
    }

    /// <summary>
    /// Override this in child classes to show custom UI
    /// </summary>
    protected virtual void ShowUnitUI()
    {
        // Default: show basic stats UI
        SelectableUIManager.Instance?.ShowUI(this);
    }

    public virtual void OnDeselected()
    {
        // This will be called when the unit is deselected
        if (movement != null)
        {
            movement.SetSelected(false);
        }
        
        Debug.Log($"{unitName} deselected");
    }

    public void MoveToPosition(Vector3 position)
    {
        if (movement != null)
        {
            movement.MoveTo(position);
        }
    }

    public void Stop()
    {
        if (movement != null)
        {
            movement.StopMoving();
        }
    }

    public void TakeDamage(float damage)
    {
        // Ölü birime hasar verilemez
        if (isDead) return;
        
        Debug.Log($"[TakeDamage] {unitName} taking {damage} damage. Current HP: {currentHealth}");
        
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
        
        Debug.Log($"[TakeDamage] {unitName} new HP: {currentHealth}");
    }

    protected virtual void Die()
    {
        // Zaten ölüyse tekrar çalıştırma
        if (isDead) return;
        
        isDead = true;
        
        // MULTIPLAYER: Sadece sahip (owner) nüfus azaltır
        bool isOwner = photonView == null || photonView.IsMine;
        
        if (isOwner && PopulationManager.Instance != null)
        {
            PopulationManager.Instance.RemovePopulation(populationCost);
        }
        
        // Collider'ı devre dışı bırak (yolu tıkamasın)
        DisableColliders();
        
        // Hareketi durdur
        if (movement != null)
        {
            movement.StopMoving();
        }
        
        Debug.Log($"{unitName} has died!");
        
        // Belirli süre sonra objeyi yok et
        Destroy(gameObject, destroyDelay);
    }
    
    /// <summary>
    /// Disable all colliders on this unit
    /// </summary>
    protected virtual void DisableColliders()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }
    }

    /// <summary>
    /// Birim yok edildiğinde (Die() çağrılmadan) nüfusu azalt
    /// </summary>
    protected virtual void OnDestroy()
    {
        // MULTIPLAYER: Sadece sahip (owner) nüfus azaltır
        bool isOwner = photonView == null || photonView.IsMine;
        
        // Eğer hala yaşıyorsa (Die() çağrılmadıysa) nüfusu azalt
        if (isOwner && !isDead && currentHealth > 0 && PopulationManager.Instance != null)
        {
            PopulationManager.Instance.RemovePopulation(populationCost);
        }
    }

    #region Photon Network Sync

    /// <summary>
    /// IPunObservable - Kritik değişkenleri senkronize et
    /// Health gibi değerler sürekli senkronize edilir
    /// </summary>
    public virtual void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Sahip (Owner) verileri gönderir
            stream.SendNext(currentHealth);
            stream.SendNext(isDead);
        }
        else
        {
            // Diğer oyuncular verileri alır
            currentHealth = (float)stream.ReceiveNext();
            isDead = (bool)stream.ReceiveNext();
        }
    }

    /// <summary>
    /// Bu birimin sahibi (owner) bu client mı?
    /// Multiplayer'da sadece sahip girdi işleyebilir
    /// </summary>
    public bool IsMine => photonView != null && photonView.IsMine;

    /// <summary>
    /// RPC - Hareket komutunu tüm client'lara gönder
    /// </summary>
    [PunRPC]
    protected virtual void RPC_MoveToPosition(Vector3 position)
    {
        if (movement != null)
        {
            movement.MoveTo(position);
        }
    }

    /// <summary>
    /// Ağ üzerinden hareket komutu gönder
    /// </summary>
    public void NetworkMoveToPosition(Vector3 position)
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_MoveToPosition", RpcTarget.All, position);
        }
    }

    /// <summary>
    /// RPC - Hasar al (tüm client'larda senkronize)
    /// </summary>
    [PunRPC]
    protected virtual void RPC_TakeDamage(float damage)
    {
        Debug.Log($"[RPC_TakeDamage] {unitName} received RPC with {damage} damage. IsMine: {(photonView != null ? photonView.IsMine.ToString() : "no photonView")}");
        
        if (isDead) return;
        
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
        
        Debug.Log($"[RPC_TakeDamage] {unitName} new HP: {currentHealth}");
    }

    /// <summary>
    /// Ağ üzerinden hasar gönder
    /// </summary>
    public void NetworkTakeDamage(float damage)
    {
        Debug.Log($"[NetworkTakeDamage] Sending {damage} damage to {unitName}. PhotonView: {(photonView != null ? "exists" : "NULL")}");
        
        if (photonView != null)
        {
            photonView.RPC("RPC_TakeDamage", RpcTarget.All, damage);
        }
        else
        {
            // PhotonView yoksa direkt hasar ver
            Debug.LogWarning($"[NetworkTakeDamage] No PhotonView on {unitName}, applying direct damage");
            TakeDamage(damage);
        }
    }

    /// <summary>
    /// RPC - Ölüm (tüm client'larda senkronize)
    /// </summary>
    [PunRPC]
    protected virtual void RPC_Die()
    {
        if (!isDead)
        {
            Die();
        }
    }

    /// <summary>
    /// Ağ üzerinden ölüm bildirimi gönder
    /// </summary>
    public void NetworkDie()
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_Die", RpcTarget.All);
        }
    }

    #endregion
}

