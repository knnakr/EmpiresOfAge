using UnityEngine;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// Barracks (Kışla) - Askeri birimler üretir
/// Age of Empires tarzı production queue sistemi
/// Tüm birim bilgileri (prefab, icon, cost, time) SpawnUnitActionSO'dan gelir
/// Multiplayer: PhotonNetwork.Instantiate ile birim spawn eder
/// </summary>
public class Barracks : Building
{
    [Header("Barracks Settings")]
    [Tooltip("Spawn noktası")]
    [SerializeField] private Transform spawnPoint;
    
    [Tooltip("Maksimum kuyruk boyutu")]
    [SerializeField] private int maxQueueSize = 5;
    
    [Header("Unit Visual")]
    [Tooltip("Selection Circle prefab'ı (Köylüdeki ile aynı olmalı)")]
    [SerializeField] private GameObject selectionCirclePrefab;

    // Kuyruk item yapısı - SpawnUnitActionSO'dan gelen bilgileri tutar
    [System.Serializable]
    public class QueueItem
    {
        public string unitName;
        public GameObject prefab;
        public Sprite icon;
        public float productionTime;
        public int foodCost;
        public int woodCost;
        public int goldCost;
        public int populationCost;
    }

    // Üretim kuyruğu
    private Queue<QueueItem> productionQueue = new Queue<QueueItem>();
    private float productionTimer = 0f;
    private bool isProducing = false;
    private QueueItem currentProduction;

    // Properties
    public int QueueCount => productionQueue.Count;
    public int MaxQueueSize => maxQueueSize;
    public bool IsProducing => isProducing;
    public bool IsQueueFull => productionQueue.Count >= maxQueueSize;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Update()
    {
        // MULTIPLAYER: Sadece sahip (owner) üretim işlemini yönetir
        if (photonView != null && !photonView.IsMine) return;
        
        if (IsConstructed)
        {
            ProcessProductionQueue();
        }
    }

    /// <summary>
    /// Üretim kuyruğunu işle
    /// </summary>
    private void ProcessProductionQueue()
    {
        if (!isProducing && productionQueue.Count > 0)
        {
            isProducing = true;
            productionTimer = 0f;
            currentProduction = productionQueue.Peek();
            Debug.Log($"⚔️ Üretim başladı: {currentProduction.unitName} ({currentProduction.productionTime}s)");
        }

        if (isProducing && currentProduction != null)
        {
            productionTimer += Time.deltaTime;
            
            if (productionTimer >= currentProduction.productionTime)
            {
                // Üretim tamamlandı
                if (productionQueue.Count > 0)
                {
                    QueueItem item = productionQueue.Dequeue();
                    SpawnUnit(item);
                }

                productionTimer = 0f;
                currentProduction = null;
                
                if (productionQueue.Count == 0)
                {
                    isProducing = false;
                }
                else
                {
                    // Sıradaki üretime hemen başla
                    currentProduction = productionQueue.Peek();
                    Debug.Log($"⚔️ Sıradaki üretim: {currentProduction.unitName}");
                }
            }
        }
    }

    /// <summary>
    /// SpawnUnitActionSO tarafından çağrılır - birimi kuyruğa ekler
    /// </summary>
    public bool AddToQueue(GameObject prefab, Sprite icon, float productionTime, 
                           int foodCost, int woodCost, int goldCost, int populationCost, string unitName)
    {
        if (productionQueue.Count >= maxQueueSize)
        {
            Debug.Log("❌ Üretim kuyruğu dolu!");
            return false;
        }

        if (prefab == null)
        {
            Debug.LogWarning("❌ Prefab null!");
            return false;
        }

        // Nüfus kontrolü
        int pendingPopulation = GetPendingPopulation();
        
        if (PopulationManager.Instance != null)
        {
            int currentPop = PopulationManager.Instance.CurrentPopulation;
            int capacity = PopulationManager.Instance.PopulationCapacity;
            
            if (currentPop + pendingPopulation + populationCost > capacity)
            {
                Debug.Log($"❌ Nüfus kapasitesi yetersiz! ({currentPop + pendingPopulation}/{capacity})");
                return false;
            }
        }

        // QueueItem oluştur
        QueueItem item = new QueueItem
        {
            unitName = unitName,
            prefab = prefab,
            icon = icon,
            productionTime = productionTime,
            foodCost = foodCost,
            woodCost = woodCost,
            goldCost = goldCost,
            populationCost = populationCost
        };
        
        productionQueue.Enqueue(item);
        Debug.Log($"⚔️ {unitName} kuyruğa eklendi ({productionQueue.Count}/{maxQueueSize})");
        return true;
    }

    /// <summary>
    /// Kuyrukta bekleyen toplam nüfus maliyetini hesapla
    /// </summary>
    public int GetPendingPopulation()
    {
        int pending = 0;
        foreach (var item in productionQueue)
        {
            pending += item.populationCost;
        }
        return pending;
    }

    /// <summary>
    /// Birimi spawn et ve rally point'e gönder
    /// </summary>
    private void SpawnUnit(QueueItem item)
    {
        if (item.prefab == null) return;

        // Spawn pozisyonunu hesapla
        Vector3 spawnPosition;
        
        if (spawnPoint != null)
        {
            // Inspector'da atanmış spawn point varsa onu kullan
            spawnPosition = spawnPoint.position;
        }
        else
        {
            // Otomatik spawn point: Barracks'ın pozisyonu + Z ekseninde -4
            spawnPosition = new Vector3(
                transform.position.x,
                transform.position.y,
                transform.position.z - 4f
            );
        }
        
        GameObject spawnedUnit;
        
        // MULTIPLAYER: PhotonNetwork.Instantiate kullan
        if (PhotonNetwork.IsConnected && photonView != null && photonView.IsMine)
        {
            // Photon ile spawn - prefab Resources klasöründe olmalı
            string prefabName = item.prefab.name;
            spawnedUnit = PhotonNetwork.Instantiate(prefabName, spawnPosition, Quaternion.identity);
            Debug.Log($"🌐 {item.unitName} spawned via PhotonNetwork: {prefabName}");
        }
        else
        {
            // Singleplayer veya bağlı değilse normal Instantiate
            spawnedUnit = Instantiate(item.prefab, spawnPosition, Quaternion.identity);
        }
        
        spawnedUnit.name = item.unitName;
        
        // Selection Circle ekle (prefab varsa)
        SetupSelectionCircle(spawnedUnit);
        
        Debug.Log($"✅ {item.unitName} üretildi! Spawn: {spawnPosition}");
        
        // Rally point varsa birimi oraya gönder
        SendUnitToRallyPoint(spawnedUnit);
    }

    /// <summary>
    /// Spawn edilen birime SelectionCircle ekle
    /// </summary>
    private void SetupSelectionCircle(GameObject unit)
    {
        UnitMovement movement = unit.GetComponent<UnitMovement>();
        if (movement == null) return;
        
        // Prefab varsa onu kullan (köylüdeki gibi yeşil olacak)
        if (selectionCirclePrefab != null)
        {
            GameObject circle = Instantiate(selectionCirclePrefab, unit.transform);
            circle.name = "SelectionCircle";
            circle.transform.localPosition = new Vector3(0, 0.05f, 0);
            circle.transform.localRotation = Quaternion.identity;
            circle.SetActive(false);
            
            // UnitMovement'a ata (reflection ile)
            var field = typeof(UnitMovement).GetField("selectionCircle", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(movement, circle);
            }
        }
        else
        {
            // Prefab yoksa SelectionCircleHelper ekle (fallback)
            if (unit.GetComponent<SelectionCircleHelper>() == null)
            {
                unit.AddComponent<SelectionCircleHelper>();
            }
        }
    }

    /// <summary>
    /// Üretim ilerleme yüzdesi (0-1)
    /// </summary>
    public float GetProductionProgress()
    {
        if (!isProducing || currentProduction == null) return 0f;
        return productionTimer / currentProduction.productionTime;
    }

    /// <summary>
    /// Kalan üretim süresi (saniye)
    /// </summary>
    public float GetRemainingTime()
    {
        if (!isProducing || currentProduction == null) return 0f;
        return currentProduction.productionTime - productionTimer;
    }

    /// <summary>
    /// Kuyruk bilgisi string olarak (UI için)
    /// </summary>
    public string GetQueueStatus()
    {
        if (productionQueue.Count == 0)
            return "Boş";
        
        return $"{productionQueue.Count}/{maxQueueSize} - {GetRemainingTime():F1}s";
    }

    /// <summary>
    /// Belirli indeksteki kuyruk itemini al (UI için)
    /// </summary>
    public QueueItem GetQueueItem(int index)
    {
        if (index < 0 || index >= productionQueue.Count) return null;
        
        int i = 0;
        foreach (var item in productionQueue)
        {
            if (i == index) return item;
            i++;
        }
        return null;
    }

    /// <summary>
    /// Kuyruktan son eklenen birimi iptal et (kaynak iadesi yapar)
    /// </summary>
    public void CancelLastInQueue()
    {
        if (productionQueue.Count == 0) return;
        
        // Queue'dan direkt çıkaramayız, yeni queue oluşturmalıyız
        var tempList = new List<QueueItem>(productionQueue);
        QueueItem cancelledItem = tempList[tempList.Count - 1];
        tempList.RemoveAt(tempList.Count - 1);
        
        productionQueue.Clear();
        foreach (var item in tempList)
        {
            productionQueue.Enqueue(item);
        }
        
        // Kaynak iadesi
        if (ResourceManager.Instance != null)
        {
            if (cancelledItem.foodCost > 0)
                ResourceManager.Instance.AddResource(ResourceType.Food, cancelledItem.foodCost);
            if (cancelledItem.woodCost > 0)
                ResourceManager.Instance.AddResource(ResourceType.Wood, cancelledItem.woodCost);
            if (cancelledItem.goldCost > 0)
                ResourceManager.Instance.AddResource(ResourceType.Gold, cancelledItem.goldCost);
            
            Debug.Log($"💰 Kaynak iade edildi: {cancelledItem.unitName}");
        }
        
        // Eğer kuyruk boşaldıysa üretimi durdur
        if (productionQueue.Count == 0)
        {
            isProducing = false;
            productionTimer = 0f;
            currentProduction = null;
        }
        else
        {
            // Mevcut üretimi güncelle
            currentProduction = productionQueue.Peek();
        }
    }

    /// <summary>
    /// Mevcut üretimin ikonunu al
    /// </summary>
    public Sprite GetCurrentProductionIcon()
    {
        return currentProduction?.icon;
    }

    #region Photon Network Sync

    /// <summary>
    /// Override OnPhotonSerializeView for Barracks-specific sync
    /// </summary>
    public override void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        base.OnPhotonSerializeView(stream, info);
        
        if (stream.IsWriting)
        {
            // Üretim durumlarını gönder
            stream.SendNext(isProducing);
            stream.SendNext(productionTimer);
            stream.SendNext(productionQueue.Count);
        }
        else
        {
            // Üretim durumlarını al
            isProducing = (bool)stream.ReceiveNext();
            productionTimer = (float)stream.ReceiveNext();
            int queueCount = (int)stream.ReceiveNext();
        }
    }

    /// <summary>
    /// RPC - Kuyruktaki son üretimi iptal et
    /// </summary>
    [PunRPC]
    public void RPC_CancelLastInQueue()
    {
        CancelLastInQueue();
    }

    /// <summary>
    /// Ağ üzerinden üretimi iptal et
    /// </summary>
    public void NetworkCancelLastInQueue()
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_CancelLastInQueue", RpcTarget.All);
        }
    }

    #endregion
}

