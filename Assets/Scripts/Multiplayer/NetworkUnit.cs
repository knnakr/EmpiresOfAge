using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// NetworkUnit - Ek network işlevselliği için yardımcı sınıf
/// Unit'lere eklenebilir, PhotonView ayarlarını otomatik yapar
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class NetworkUnit : MonoBehaviourPunCallbacks
{
    [Header("Network Settings")]
    [Tooltip("Observed Components - PhotonView'a otomatik eklenecek")]
    [SerializeField] private bool autoSetupObservedComponents = true;
    
    [Header("Ownership Indicator")]
    [Tooltip("Sahiplik göstergesi (renk değişimi için)")]
    [SerializeField] private Renderer ownershipIndicator;
    
    [Tooltip("Sahip olduğumuzda renk")]
    [SerializeField] private Color ownedColor = Color.green;
    
    [Tooltip("Rakip rengi")]
    [SerializeField] private Color enemyColor = Color.red;

    private PhotonView pv;
    private Unit unit;

    private void Awake()
    {
        pv = GetComponent<PhotonView>();
        unit = GetComponent<Unit>();
        
        if (autoSetupObservedComponents)
        {
            SetupObservedComponents();
        }
    }

    private void Start()
    {
        UpdateOwnershipVisuals();
    }

    /// <summary>
    /// PhotonView'a gözlemlenen bileşenleri ekle
    /// </summary>
    private void SetupObservedComponents()
    {
        if (pv == null) return;
        
        // Unit component'i ekle
        if (unit != null && !pv.ObservedComponents.Contains(unit))
        {
            pv.ObservedComponents.Add(unit);
        }
        
        // UnitMovement component'i ekle
        UnitMovement movement = GetComponent<UnitMovement>();
        if (movement != null && !pv.ObservedComponents.Contains(movement))
        {
            pv.ObservedComponents.Add(movement);
        }
    }

    /// <summary>
    /// Sahiplik görsellerini güncelle
    /// </summary>
    private void UpdateOwnershipVisuals()
    {
        if (ownershipIndicator == null) return;
        
        if (pv != null)
        {
            ownershipIndicator.material.color = pv.IsMine ? ownedColor : enemyColor;
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        UpdateOwnershipVisuals();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        UpdateOwnershipVisuals();
    }

    /// <summary>
    /// Bu birimin sahibi değiştiğinde çağrılır
    /// </summary>
    public void OnOwnershipTransferred()
    {
        UpdateOwnershipVisuals();
    }

    /// <summary>
    /// Bu birimin sahibi bu client mı?
    /// </summary>
    public bool IsMine => pv != null && pv.IsMine;

    /// <summary>
    /// Bu birimin sahibinin oyuncu numarası
    /// </summary>
    public int OwnerActorNumber => pv != null ? pv.OwnerActorNr : -1;
}
