using UnityEngine;
using Photon.Pun;

/// <summary>
/// Oyun başlangıcında Town Center ve köylüleri spawn eder
/// Hem Singleplayer hem Multiplayer modda çalışır
/// </summary>
public class GameInitializer : MonoBehaviour
{
    public static GameInitializer Instance { get; private set; }

    [Header("Spawn Settings")]
    [Tooltip("Town Center prefab (Singleplayer için)")]
    [SerializeField] private GameObject townCenterPrefab;
    
    [Tooltip("Villager prefab (Singleplayer için)")]
    [SerializeField] private GameObject villagerPrefab;
    
    [Tooltip("Başlangıçta spawn edilecek köylü sayısı")]
    [SerializeField] private int startingVillagerCount = 3;

    [Header("Player 1 Spawn Position")]
    [SerializeField] private Vector3 player1SpawnPosition = new Vector3(94.8f, 0.5f, 79.8f);

    [Header("Options")]
    [Tooltip("Oyun başladığında otomatik spawn et")]
    [SerializeField] private bool autoSpawnOnStart = true;
    
    [Tooltip("Singleplayer modda mı? (TRUE = Photon kullanma, FALSE = Photon kullan)")]
    [SerializeField] private bool singleplayerMode = true;

    private bool hasSpawned = false;

    private void Awake()
    {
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

    private void Start()
    {
        // Singleplayer modda otomatik spawn
        if (autoSpawnOnStart && singleplayerMode)
        {
            Invoke(nameof(SpawnInitialUnits), 0.5f);
        }
        // Multiplayer modda NetworkManager spawn yapacak - burada bir şey yapma!
    }

    /// <summary>
    /// Başlangıç birimlerini spawn et (SADECE Singleplayer için)
    /// </summary>
    public void SpawnInitialUnits()
    {
        if (hasSpawned)
        {
            Debug.Log("⚠️ Birimler zaten spawn edildi!");
            return;
        }

        // Multiplayer modda bu fonksiyon ÇAĞRILMAMALI
        // NetworkManager.OnJoinedRoom() spawn işlemini yapar
        if (!singleplayerMode)
        {
            Debug.Log("🌐 Multiplayer mod - NetworkManager spawn yapacak, GameInitializer spawn yapmıyor");
            return;
        }

        // Singleplayer mod - normal Instantiate kullan
        SpawnTownCenter();
        SpawnStartingVillagers();
        
        hasSpawned = true;
        Debug.Log($"✅ Başlangıç birimleri spawn edildi: {player1SpawnPosition}");
    }

    /// <summary>
    /// Town Center spawn et (Singleplayer)
    /// </summary>
    private void SpawnTownCenter()
    {
        if (townCenterPrefab == null)
        {
            Debug.LogWarning("⚠️ Town Center prefab atanmamış!");
            return;
        }

        // Singleplayer - Normal Instantiate
        GameObject townCenter = Instantiate(townCenterPrefab, player1SpawnPosition, Quaternion.identity);
        townCenter.name = "TownCenter_Player1";
        
        Debug.Log($"🏰 Town Center spawned at {player1SpawnPosition}");
    }

    /// <summary>
    /// Başlangıç köylülerini spawn et (Singleplayer)
    /// </summary>
    private void SpawnStartingVillagers()
    {
        if (villagerPrefab == null)
        {
            Debug.LogWarning("⚠️ Villager prefab atanmamış!");
            return;
        }

        for (int i = 0; i < startingVillagerCount; i++)
        {
            // Köylüleri Town Center'ın etrafına yerleştir
            Vector3 offset = new Vector3(
                (i % 3 - 1) * 2f,  // X: -2, 0, 2
                0,
                -4f - (i / 3) * 2f // Z: TC'nin önünde
            );
            
            Vector3 villagerPosition = player1SpawnPosition + offset;
            
            // Singleplayer - Normal Instantiate
            GameObject villager = Instantiate(villagerPrefab, villagerPosition, Quaternion.identity);
            villager.name = $"Villager_{i + 1}";
            
            Debug.Log($"👷 Villager {i + 1} spawned at {villagerPosition}");
        }
    }

    /// <summary>
    /// Manuel spawn tetikle (Inspector button veya kod ile)
    /// </summary>
    [ContextMenu("Spawn Initial Units")]
    public void ManualSpawn()
    {
        hasSpawned = false;
        SpawnInitialUnits();
    }
}
