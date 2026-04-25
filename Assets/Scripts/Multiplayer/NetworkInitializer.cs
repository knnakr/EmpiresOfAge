using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// Network Initializer - Sahneye yerleştirilmiş objelerin PhotonView ayarlarını yapar
/// Scene'deki prefab olmayan objelerin ağ senkronizasyonu için kullanılır
/// </summary>
public class NetworkInitializer : MonoBehaviourPunCallbacks
{
    [Header("Scene Objects")]
    [Tooltip("Sahnedeki başlangıç Town Center'ları (oyuncu başına bir tane)")]
    [SerializeField] private Building[] sceneTownCenters;
    
    [Tooltip("Sahnedeki başlangıç köylüleri")]
    [SerializeField] private Unit[] sceneVillagers;
    
    [Header("Ownership Settings")]
    [Tooltip("Oyuncu numarasına göre sahiplik ata")]
    [SerializeField] private bool assignOwnershipByPlayerNumber = true;

    private void Start()
    {
        if (PhotonNetwork.IsConnected)
        {
            AssignSceneObjectOwnership();
        }
    }

    /// <summary>
    /// Sahnedeki objelere PhotonView sahipliği ata
    /// Her oyuncu kendi bölgesindeki objelerin sahibi olur
    /// </summary>
    private void AssignSceneObjectOwnership()
    {
        if (!assignOwnershipByPlayerNumber) return;
        
        int playerIndex = PhotonNetwork.LocalPlayer.ActorNumber - 1;
        
        // Town Center sahipliği
        if (sceneTownCenters != null && playerIndex < sceneTownCenters.Length)
        {
            Building tc = sceneTownCenters[playerIndex];
            if (tc != null)
            {
                PhotonView pv = tc.GetComponent<PhotonView>();
                if (pv != null)
                {
                    // Sahipliği transfer et (sadece Master Client yapabilir)
                    if (PhotonNetwork.IsMasterClient)
                    {
                        pv.TransferOwnership(PhotonNetwork.LocalPlayer.ActorNumber);
                    }
                    Debug.Log($"🏰 Town Center {playerIndex} assigned to Player {PhotonNetwork.LocalPlayer.NickName}");
                }
            }
        }
        
        // Köylü sahipliği (her oyuncuya 3'er köylü)
        if (sceneVillagers != null)
        {
            int villagersPerPlayer = 3;
            int startIndex = playerIndex * villagersPerPlayer;
            int endIndex = Mathf.Min(startIndex + villagersPerPlayer, sceneVillagers.Length);
            
            for (int i = startIndex; i < endIndex; i++)
            {
                if (sceneVillagers[i] != null)
                {
                    PhotonView pv = sceneVillagers[i].GetComponent<PhotonView>();
                    if (pv != null && PhotonNetwork.IsMasterClient)
                    {
                        pv.TransferOwnership(PhotonNetwork.LocalPlayer.ActorNumber);
                        Debug.Log($"👷 Villager {i} assigned to Player {PhotonNetwork.LocalPlayer.NickName}");
                    }
                }
            }
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        // Yeni oyuncu geldiğinde sahiplik güncelle
        if (PhotonNetwork.IsMasterClient)
        {
            AssignOwnershipToPlayer(newPlayer);
        }
    }

    /// <summary>
    /// Belirli bir oyuncuya sahiplik ata
    /// </summary>
    private void AssignOwnershipToPlayer(Player player)
    {
        int playerIndex = player.ActorNumber - 1;
        
        // Town Center
        if (sceneTownCenters != null && playerIndex < sceneTownCenters.Length)
        {
            Building tc = sceneTownCenters[playerIndex];
            if (tc != null)
            {
                PhotonView pv = tc.GetComponent<PhotonView>();
                if (pv != null)
                {
                    pv.TransferOwnership(player.ActorNumber);
                }
            }
        }
        
        // Köylüler
        if (sceneVillagers != null)
        {
            int villagersPerPlayer = 3;
            int startIndex = playerIndex * villagersPerPlayer;
            int endIndex = Mathf.Min(startIndex + villagersPerPlayer, sceneVillagers.Length);
            
            for (int i = startIndex; i < endIndex; i++)
            {
                if (sceneVillagers[i] != null)
                {
                    PhotonView pv = sceneVillagers[i].GetComponent<PhotonView>();
                    if (pv != null)
                    {
                        pv.TransferOwnership(player.ActorNumber);
                    }
                }
            }
        }
    }
}
