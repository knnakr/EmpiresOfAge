using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// NetworkBuilding - Ek network işlevselliği için yardımcı sınıf
/// Building'lere eklenebilir, PhotonView ayarlarını otomatik yapar
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class NetworkBuilding : MonoBehaviourPunCallbacks
{
    [Header("Network Settings")]
    [Tooltip("Observed Components - PhotonView'a otomatik eklenecek")]
    [SerializeField] private bool autoSetupObservedComponents = true;
    
    [Header("Ownership Indicator")]
    [Tooltip("Sahiplik göstergesi (renk değişimi için)")]
    [SerializeField] private Renderer ownershipIndicator;
    
    [Tooltip("Sahip olduğumuzda renk")]
    [SerializeField] private Color ownedColor = new Color(0.2f, 0.5f, 1f); // Mavi
    
    [Tooltip("Rakip rengi")]
    [SerializeField] private Color enemyColor = new Color(1f, 0.3f, 0.3f); // Kırmızı
    
    [Tooltip("Nötr rengi (sahipsiz)")]
    [SerializeField] private Color neutralColor = Color.gray;

    private PhotonView pv;
    private Building building;

    private void Awake()
    {
        pv = GetComponent<PhotonView>();
        building = GetComponent<Building>();
        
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
        
        // Building component'i ekle
        if (building != null && !pv.ObservedComponents.Contains(building))
        {
            pv.ObservedComponents.Add(building);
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
            if (pv.Owner == null)
            {
                ownershipIndicator.material.color = neutralColor;
            }
            else
            {
                ownershipIndicator.material.color = pv.IsMine ? ownedColor : enemyColor;
            }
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
    /// Bu binanın sahibi değiştiğinde çağrılır
    /// </summary>
    public void OnOwnershipTransferred()
    {
        UpdateOwnershipVisuals();
    }

    /// <summary>
    /// Bu binanın sahibi bu client mı?
    /// </summary>
    public bool IsMine => pv != null && pv.IsMine;

    /// <summary>
    /// Bu binanın sahibinin oyuncu numarası
    /// </summary>
    public int OwnerActorNumber => pv != null ? pv.OwnerActorNr : -1;
}
