using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;

/// <summary>
/// Photon PUN 2 Network Manager
/// Oyuncu bağlantısı, lobby, oda sistemi ve oyuncu spawn işlemlerini yönetir
/// </summary>
public class NetworkManager : MonoBehaviourPunCallbacks
{
    public static NetworkManager Instance { get; private set; }

    [Header("Connection Settings")]
    [Tooltip("Photon App ID - Photon Dashboard'dan alınır")]
    [SerializeField] private string gameVersion = "1.0";
    
    [Header("Room Settings")]
    [SerializeField] private int maxPlayersPerRoom = 4;
    [SerializeField] private string defaultRoomName = "DefaultRoom";
    
    [Header("Spawn Settings")]
    [Tooltip("Town Center prefab (Resources klasöründe olmalı)")]
    [SerializeField] private string townCenterPrefabName = "TownCenter";
    
    [Tooltip("Villager prefab (Resources klasöründe olmalı)")]
    [SerializeField] private string villagerPrefabName = "Villager";
    
    [Tooltip("Başlangıçta spawn edilecek köylü sayısı")]
    [SerializeField] private int startingVillagerCount = 3;
    
    [Tooltip("Oyuncu spawn noktaları")]
    [SerializeField] private Transform[] playerSpawnPoints;
    
    [Header("UI References")]
    [SerializeField] private GameObject connectingPanel;
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private GameObject roomPanel;
    
    [Header("Debug")]
    [SerializeField] private bool autoConnect = true;
    [SerializeField] private bool autoJoinRoom = true;

    // Events
    public System.Action OnConnectedToMaster_Event;
    public System.Action OnJoinedRoom_Event;
    public System.Action OnLeftRoom_Event;
    public System.Action<Player> OnPlayerJoined_Event;
    public System.Action<Player> OnPlayerLeft_Event;

    // State
    private bool isConnecting = false;
    private bool hasSpawnedInitialUnits = false;

    #region Unity Lifecycle

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Photon ayarları
        PhotonNetwork.AutomaticallySyncScene = true;
    }

    private void Start()
    {
        if (autoConnect)
        {
            ConnectToPhoton();
        }
    }

    #endregion

    #region Connection Methods

    /// <summary>
    /// Photon sunucularına bağlan
    /// </summary>
    public void ConnectToPhoton()
    {
        if (PhotonNetwork.IsConnected)
        {
            Debug.Log("🌐 Already connected to Photon!");
            return;
        }

        isConnecting = true;
        ShowPanel(connectingPanel);
        
        PhotonNetwork.GameVersion = gameVersion;
        PhotonNetwork.ConnectUsingSettings();
        
        Debug.Log("🌐 Connecting to Photon...");
    }

    /// <summary>
    /// Bağlantıyı kes
    /// </summary>
    public void Disconnect()
    {
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
        }
    }

    #endregion

    #region Room Methods

    /// <summary>
    /// Varsayılan odaya katıl veya oluştur
    /// </summary>
    public void JoinOrCreateRoom()
    {
        JoinOrCreateRoom(defaultRoomName);
    }

    /// <summary>
    /// Belirli bir odaya katıl veya oluştur
    /// </summary>
    public void JoinOrCreateRoom(string roomName)
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("⚠️ Not connected to Photon!");
            return;
        }

        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = (byte)maxPlayersPerRoom,
            IsVisible = true,
            IsOpen = true
        };

        PhotonNetwork.JoinOrCreateRoom(roomName, roomOptions, TypedLobby.Default);
        Debug.Log($"🚪 Joining or creating room: {roomName}");
    }

    /// <summary>
    /// Rastgele odaya katıl
    /// </summary>
    public void JoinRandomRoom()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("⚠️ Not connected to Photon!");
            return;
        }

        PhotonNetwork.JoinRandomRoom();
        Debug.Log("🎲 Joining random room...");
    }

    /// <summary>
    /// Yeni oda oluştur
    /// </summary>
    public void CreateRoom(string roomName)
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("⚠️ Not connected to Photon!");
            return;
        }

        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = (byte)maxPlayersPerRoom,
            IsVisible = true,
            IsOpen = true
        };

        PhotonNetwork.CreateRoom(roomName, roomOptions, TypedLobby.Default);
        Debug.Log($"🏠 Creating room: {roomName}");
    }

    /// <summary>
    /// Odadan ayrıl
    /// </summary>
    public void LeaveRoom()
    {
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
    }

    /// <summary>
    /// Oyunu başlat (Master Client tarafından çağrılır)
    /// </summary>
    public void StartGame()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning("⚠️ Only Master Client can start the game!");
            return;
        }

        // Odayı kapat (yeni oyuncu girişini engelle)
        PhotonNetwork.CurrentRoom.IsOpen = false;
        
        // Oyun sahnesini yükle
        // PhotonNetwork.LoadLevel("GameScene");
        
        Debug.Log("🎮 Game starting...");
    }

    #endregion

    #region Spawn Methods

    /// <summary>
    /// Oyuncunun başlangıç birimlerini spawn et (Town Center + Köylüler)
    /// </summary>
    public void SpawnPlayerUnits()
    {
        if (hasSpawnedInitialUnits)
        {
            Debug.Log("⚠️ Initial units already spawned!");
            return;
        }

        // Oyuncu spawn noktasını belirle
        Vector3 spawnPosition = GetPlayerSpawnPosition();
        
        // Town Center spawn et
        SpawnTownCenter(spawnPosition);
        
        // Köylüleri spawn et
        SpawnStartingVillagers(spawnPosition);
        
        hasSpawnedInitialUnits = true;
        Debug.Log($"✅ Player {PhotonNetwork.LocalPlayer.NickName} units spawned at {spawnPosition}");
    }

    /// <summary>
    /// Town Center spawn et
    /// </summary>
    private void SpawnTownCenter(Vector3 basePosition)
    {
        if (string.IsNullOrEmpty(townCenterPrefabName))
        {
            Debug.LogWarning("⚠️ Town Center prefab name not set!");
            return;
        }

        Vector3 tcPosition = basePosition;
        GameObject townCenter = PhotonNetwork.Instantiate(
            townCenterPrefabName, 
            tcPosition, 
            Quaternion.identity
        );
        
        Debug.Log($"🏰 Town Center spawned at {tcPosition}");
    }

    /// <summary>
    /// Başlangıç köylülerini spawn et
    /// </summary>
    private void SpawnStartingVillagers(Vector3 basePosition)
    {
        if (string.IsNullOrEmpty(villagerPrefabName))
        {
            Debug.LogWarning("⚠️ Villager prefab name not set!");
            return;
        }

        for (int i = 0; i < startingVillagerCount; i++)
        {
            // Köylüleri Town Center'ın etrafına yerleştir
            Vector3 offset = new Vector3(
                (i % 3 - 1) * 2f, // X: -2, 0, 2
                0,
                -3f - (i / 3) * 2f // Z: TC'nin önünde
            );
            
            Vector3 villagerPosition = basePosition + offset;
            
            GameObject villager = PhotonNetwork.Instantiate(
                villagerPrefabName, 
                villagerPosition, 
                Quaternion.identity
            );
            
            Debug.Log($"👷 Villager {i + 1} spawned at {villagerPosition}");
        }
    }

    /// <summary>
    /// Oyuncu spawn noktasını belirle
    /// </summary>
    private Vector3 GetPlayerSpawnPosition()
    {
        int playerIndex = PhotonNetwork.LocalPlayer.ActorNumber - 1;
        
        if (playerSpawnPoints != null && playerSpawnPoints.Length > 0)
        {
            int spawnIndex = playerIndex % playerSpawnPoints.Length;
            return playerSpawnPoints[spawnIndex].position;
        }
        
        // Spawn noktası yoksa varsayılan pozisyonlar
        Vector3[] defaultPositions = new Vector3[]
        {
            new Vector3(-60.8f, 0.5f, 98.8f),      // Player 1 - Ana spawn
            new Vector3(62f, 0.5f, -92f),        // Player 2
            new Vector3(50f, 0.5f, 150f),         // Player 3
            new Vector3(150f, 0.5f, 50f)          // Player 4
        };
        
        return defaultPositions[playerIndex % defaultPositions.Length];
    }

    #endregion

    #region Photon Callbacks

    public override void OnConnectedToMaster()
    {
        Debug.Log("✅ Connected to Photon Master Server!");
        isConnecting = false;
        
        ShowPanel(lobbyPanel);
        OnConnectedToMaster_Event?.Invoke();
        
        if (autoJoinRoom)
        {
            JoinOrCreateRoom();
        }
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning($"❌ Disconnected from Photon: {cause}");
        isConnecting = false;
        hasSpawnedInitialUnits = false;
        
        ShowPanel(connectingPanel);
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("🏛️ Joined Lobby!");
        ShowPanel(lobbyPanel);
    }

    public override void OnJoinedRoom()
    {
        Debug.Log($"🚪 Joined Room: {PhotonNetwork.CurrentRoom.Name} ({PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers})");
        
        ShowPanel(roomPanel);
        OnJoinedRoom_Event?.Invoke();
        
        // Oyuncu birimlerini spawn et
        SpawnPlayerUnits();
    }

    public override void OnLeftRoom()
    {
        Debug.Log("🚪 Left Room");
        hasSpawnedInitialUnits = false;
        
        ShowPanel(lobbyPanel);
        OnLeftRoom_Event?.Invoke();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"👤 Player joined: {newPlayer.NickName} (Actor: {newPlayer.ActorNumber})");
        OnPlayerJoined_Event?.Invoke(newPlayer);
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log($"👤 Player left: {otherPlayer.NickName}");
        OnPlayerLeft_Event?.Invoke(otherPlayer);
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"❌ Failed to join room: {message}");
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        Debug.Log($"⚠️ No random room available, creating new room...");
        CreateRoom(defaultRoomName + "_" + Random.Range(1000, 9999));
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"❌ Failed to create room: {message}");
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// UI panellerini göster/gizle
    /// </summary>
    private void ShowPanel(GameObject panel)
    {
        if (connectingPanel != null) connectingPanel.SetActive(panel == connectingPanel);
        if (lobbyPanel != null) lobbyPanel.SetActive(panel == lobbyPanel);
        if (roomPanel != null) roomPanel.SetActive(panel == roomPanel);
    }

    /// <summary>
    /// Oyuncu adını ayarla
    /// </summary>
    public void SetPlayerName(string playerName)
    {
        if (!string.IsNullOrEmpty(playerName))
        {
            PhotonNetwork.NickName = playerName;
        }
    }

    /// <summary>
    /// Odadaki oyuncu listesini al
    /// </summary>
    public List<Player> GetPlayersInRoom()
    {
        List<Player> players = new List<Player>();
        
        if (PhotonNetwork.InRoom)
        {
            foreach (var player in PhotonNetwork.PlayerList)
            {
                players.Add(player);
            }
        }
        
        return players;
    }

    /// <summary>
    /// Bu client Master Client mı?
    /// </summary>
    public bool IsMasterClient => PhotonNetwork.IsMasterClient;

    /// <summary>
    /// Odada mıyız?
    /// </summary>
    public bool IsInRoom => PhotonNetwork.InRoom;

    /// <summary>
    /// Bağlı mıyız?
    /// </summary>
    public bool IsConnected => PhotonNetwork.IsConnected;

    #endregion
}
