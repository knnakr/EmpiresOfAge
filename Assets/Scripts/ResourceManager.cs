using UnityEngine;
using System;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// Manages player's resources (Wood, Food, Gold)
/// Multiplayer: Her oyuncunun kendi ResourceManager'ı olacak
/// Local player'ın kaynaklarını yönetir, senkronizasyon IPunObservable ile
/// </summary>
public class ResourceManager : MonoBehaviourPunCallbacks, IPunObservable
{
    public static ResourceManager Instance { get; private set; }

    [Header("Starting Resources")]
    [SerializeField] private int startingWood = 200;
    [SerializeField] private int startingFood = 200;
    [SerializeField] private int startingGold = 100;

    [Header("Current Resources")]
    [SerializeField] private int wood;
    [SerializeField] private int food;
    [SerializeField] private int gold;

    // Properties
    public int Wood => wood;
    public int Food => food;
    public int Gold => gold;

    // Events for UI updates
    public event Action<ResourceType, int> OnResourceChanged;

    private void Awake()
    {
        // MULTIPLAYER: Her oyuncunun kendi ResourceManager'ı var
        // Sadece local player için Instance'ı set et
        if (PhotonNetwork.IsConnected)
        {
            PhotonView pv = GetComponent<PhotonView>();
            if (pv != null && pv.IsMine)
            {
                Instance = this;
            }
        }
        else
        {
            // Singleplayer mod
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

        // Initialize with starting resources
        wood = startingWood;
        food = startingFood;
        gold = startingGold;
    }

    private void Start()
    {
        // Notify UI of initial values
        OnResourceChanged?.Invoke(ResourceType.Wood, wood);
        OnResourceChanged?.Invoke(ResourceType.Food, food);
        OnResourceChanged?.Invoke(ResourceType.Gold, gold);
    }

    /// <summary>
    /// Add resources to player's stockpile
    /// </summary>
    public void AddResource(ResourceType type, int amount)
    {
        switch (type)
        {
            case ResourceType.Wood:
                wood += amount;
                OnResourceChanged?.Invoke(ResourceType.Wood, wood);
                break;
            case ResourceType.Food:
                food += amount;
                OnResourceChanged?.Invoke(ResourceType.Food, food);
                break;
            case ResourceType.Gold:
                gold += amount;
                OnResourceChanged?.Invoke(ResourceType.Gold, gold);
                break;
        }
    }

    /// <summary>
    /// Try to spend resources
    /// </summary>
    /// <returns>True if successful, false if not enough resources</returns>
    public bool TrySpendResources(int woodCost, int foodCost, int goldCost)
    {
        if (wood >= woodCost && food >= foodCost && gold >= goldCost)
        {
            wood -= woodCost;
            food -= foodCost;
            gold -= goldCost;

            OnResourceChanged?.Invoke(ResourceType.Wood, wood);
            OnResourceChanged?.Invoke(ResourceType.Food, food);
            OnResourceChanged?.Invoke(ResourceType.Gold, gold);

            Debug.Log($"Spent resources - Wood: {woodCost}, Food: {foodCost}, Gold: {goldCost}");
            return true;
        }

        Debug.LogWarning("Not enough resources!");
        return false;
    }

    /// <summary>
    /// Check if player has enough resources
    /// </summary>
    public bool HasEnoughResources(int woodCost, int foodCost, int goldCost)
    {
        return wood >= woodCost && food >= foodCost && gold >= goldCost;
    }

    /// <summary>
    /// Get amount of specific resource
    /// </summary>
    public int GetResource(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Wood: return wood;
            case ResourceType.Food: return food;
            case ResourceType.Gold: return gold;
            default: return 0;
        }
    }

    /// <summary>
    /// Try to spend a single resource type
    /// </summary>
    public bool SpendResource(ResourceType type, int amount)
    {
        int current = GetResource(type);
        if (current >= amount)
        {
            switch (type)
            {
                case ResourceType.Wood:
                    wood -= amount;
                    OnResourceChanged?.Invoke(ResourceType.Wood, wood);
                    break;
                case ResourceType.Food:
                    food -= amount;
                    OnResourceChanged?.Invoke(ResourceType.Food, food);
                    break;
                case ResourceType.Gold:
                    gold -= amount;
                    OnResourceChanged?.Invoke(ResourceType.Gold, gold);
                    break;
            }
            Debug.Log($"Spent {amount} {type}");
            return true;
        }
        Debug.LogWarning($"Not enough {type}! Need {amount}, have {current}");
        return false;
    }

    /// <summary>
    /// Try to spend multiple resource types at once
    /// </summary>
    public bool SpendMultipleResources(System.Collections.Generic.Dictionary<ResourceType, int> costs)
    {
        // First check if we have enough of all resources
        foreach (var cost in costs)
        {
            if (GetResource(cost.Key) < cost.Value)
            {
                Debug.LogWarning($"Not enough {cost.Key}! Need {cost.Value}, have {GetResource(cost.Key)}");
                return false;
            }
        }

        // Spend all resources
        foreach (var cost in costs)
        {
            switch (cost.Key)
            {
                case ResourceType.Wood:
                    wood -= cost.Value;
                    OnResourceChanged?.Invoke(ResourceType.Wood, wood);
                    break;
                case ResourceType.Food:
                    food -= cost.Value;
                    OnResourceChanged?.Invoke(ResourceType.Food, food);
                    break;
                case ResourceType.Gold:
                    gold -= cost.Value;
                    OnResourceChanged?.Invoke(ResourceType.Gold, gold);
                    break;
            }
        }
        return true;
    }

    #region Photon Network Sync

    /// <summary>
    /// IPunObservable - Kaynakları senkronize et
    /// Her oyuncunun kendi kaynakları olduğu için sadece UI güncellemesi için kullanılır
    /// </summary>
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Kaynak değerlerini gönder
            stream.SendNext(wood);
            stream.SendNext(food);
            stream.SendNext(gold);
        }
        else
        {
            // Kaynak değerlerini al (diğer oyuncuların kaynaklarını görmek istiyorsak)
            wood = (int)stream.ReceiveNext();
            food = (int)stream.ReceiveNext();
            gold = (int)stream.ReceiveNext();
            
            // UI'ı güncelle
            OnResourceChanged?.Invoke(ResourceType.Wood, wood);
            OnResourceChanged?.Invoke(ResourceType.Food, food);
            OnResourceChanged?.Invoke(ResourceType.Gold, gold);
        }
    }

    /// <summary>
    /// RPC - Kaynak ekle (tüm client'larda - dikkatli kullan!)
    /// </summary>
    [PunRPC]
    public void RPC_AddResource(int resourceType, int amount)
    {
        AddResource((ResourceType)resourceType, amount);
    }

    /// <summary>
    /// Ağ üzerinden kaynak ekle
    /// </summary>
    public void NetworkAddResource(ResourceType type, int amount)
    {
        PhotonView pv = GetComponent<PhotonView>();
        if (pv != null && pv.IsMine)
        {
            pv.RPC("RPC_AddResource", RpcTarget.All, (int)type, amount);
        }
    }

    /// <summary>
    /// RPC - Kaynak harca (tüm client'larda senkronize)
    /// </summary>
    [PunRPC]
    public void RPC_SpendResource(int resourceType, int amount)
    {
        SpendResource((ResourceType)resourceType, amount);
    }

    /// <summary>
    /// Ağ üzerinden kaynak harca
    /// </summary>
    public void NetworkSpendResource(ResourceType type, int amount)
    {
        PhotonView pv = GetComponent<PhotonView>();
        if (pv != null && pv.IsMine)
        {
            pv.RPC("RPC_SpendResource", RpcTarget.All, (int)type, amount);
        }
    }

    #endregion
}

