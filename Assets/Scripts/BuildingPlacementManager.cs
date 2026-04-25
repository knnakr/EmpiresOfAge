using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using Photon.Pun;

/// <summary>
/// Building Placement System - Age of Empires tarzı bina yerleştirme sistemi
/// Ghost önizleme, grid snapping ve uygunluk kontrolü içerir
/// Multiplayer: PhotonNetwork.Instantiate ile bina yerleştirir
/// </summary>
public class BuildingPlacementManager : MonoBehaviour
{
    public static BuildingPlacementManager Instance { get; private set; }

    [Header("Placement Settings")]
    [Tooltip("Zemin katmanı - Raycast için")]
    [SerializeField] private LayerMask groundLayer;
    
    [Tooltip("Engel katmanları - Binalar, ağaçlar, üniteler vb.")]
    [SerializeField] private LayerMask obstacleLayer;
    
    [Tooltip("Grid boyutu (1 = 1 birimlik kareler)")]
    [SerializeField] private float gridSize = 1f;
    
    [Tooltip("Ghost objenin yerden yüksekliği")]
    [SerializeField] private float placementHeight = 0.1f;

    [Header("Validation Settings")]
    [Tooltip("Yerleştirme kontrolü için ekstra boşluk")]
    [SerializeField] private float placementPadding = 0.1f;
    
    [Tooltip("Zemin kontrolü için raycast mesafesi")]
    [SerializeField] private float groundCheckDistance = 100f;

    [Header("Network Settings")]
    [Tooltip("Bina prefab ismi (Resources klasöründe - Photon için)")]
    [SerializeField] private string currentBuildingPrefabName;

    [Header("Visual Feedback")]
    [Tooltip("Yerleştirme uygun - Yeşil materyal")]
    [SerializeField] private Material validPlacementMaterial;
    
    [Tooltip("Yerleştirme uygun değil - Kırmızı materyal")]
    [SerializeField] private Material invalidPlacementMaterial;
    
    [Tooltip("Ghost obje şeffaflığı (0-1)")]
    [SerializeField] [Range(0f, 1f)] private float ghostTransparency = 0.5f;

    [Header("References")]
    [SerializeField] private Camera mainCamera;

    // Private state
    private GameObject currentBuildingPrefab;
    private ResourceCost currentBuildingCost;
    private GameObject ghostObject;
    private Renderer[] ghostRenderers;
    private Material[] originalMaterials;
    private bool isPlacing = false;
    private bool isValidPlacement = false;
    private Vector3 currentPlacementPosition;
    private Bounds buildingBounds;

    // Events
    public System.Action<GameObject> OnBuildingPlaced;
    public System.Action OnPlacementCancelled;

    #region Unity Lifecycle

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

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
    }

    private void Update()
    {
        if (!isPlacing || ghostObject == null) return;

        UpdateGhostPosition();
        UpdatePlacementValidation();
        HandleInput();
    }

    private void OnDestroy()
    {
        CancelPlacement();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Bina yerleştirme modunu başlatır
    /// </summary>
    /// <param name="buildingPrefab">Yerleştirilecek bina prefab'ı</param>
    /// <param name="cost">Bu bina için kaynak maliyeti (yerleştirme onaylandığında harcanır)</param>
    public void SelectBuilding(GameObject buildingPrefab, ResourceCost cost)
    {
        Debug.Log($"[PLACEMENT] SelectBuilding called with: {(buildingPrefab != null ? buildingPrefab.name : "NULL")}");
        Debug.Log($"[PLACEMENT] groundLayer value: {groundLayer.value}");
        Debug.Log($"[PLACEMENT] mainCamera: {(mainCamera != null ? mainCamera.name : "NULL")}");
        
        if (buildingPrefab == null)
        {
            Debug.LogWarning("BuildingPlacementManager: Building prefab is null!");
            return;
        }

        // Eğer zaten yerleştirme modundaysak önce iptal et
        if (isPlacing)
        {
            CancelPlacement();
        }

        currentBuildingPrefab = buildingPrefab;
        currentBuildingPrefabName = buildingPrefab.name; // Photon için prefab ismini kaydet
        currentBuildingCost = cost;
        CreateGhostObject();
        isPlacing = true;

        Debug.Log($"[PLACEMENT] ✅ Placement mode ACTIVE, ghost created: {(ghostObject != null ? ghostObject.name : "NULL")}");
    }

    /// <summary>
    /// Yerleştirme modunu iptal eder
    /// </summary>
    public void CancelPlacement()
    {
        if (ghostObject != null)
        {
            Destroy(ghostObject);
            ghostObject = null;
        }

        currentBuildingPrefab = null;
        currentBuildingCost = new ResourceCost(0, 0, 0);
        ghostRenderers = null;
        originalMaterials = null;
        isPlacing = false;
        isValidPlacement = false;

        OnPlacementCancelled?.Invoke();
        Debug.Log("🚫 Building placement cancelled");
    }

    /// <summary>
    /// Yerleştirme modu aktif mi?
    /// </summary>
    public bool IsPlacing => isPlacing;

    /// <summary>
    /// Mevcut yerleştirme geçerli mi?
    /// </summary>
    public bool IsValidPlacement => isValidPlacement;

    #endregion

    #region Ghost Object Management

    /// <summary>
    /// Ghost (önizleme) objesini oluşturur
    /// </summary>
    private void CreateGhostObject()
    {
        // Ghost objeyi oluştur
        ghostObject = Instantiate(currentBuildingPrefab);
        ghostObject.name = currentBuildingPrefab.name + "_Ghost";

        // Tüm collider'ları trigger yap veya devre dışı bırak
        ConfigureGhostColliders();

        // Tüm script'leri devre dışı bırak (Building, NavMeshObstacle vb.)
        DisableGhostScripts();

        // Renderer'ları kaydet ve materyalleri ayarla
        CacheRenderers();

        // Bounds hesapla
        CalculateBuildingBounds();

        // Ghost'u başlangıç pozisyonuna koy
        ghostObject.transform.position = Vector3.down * 1000f; // Görünmez başlangıç
    }

    /// <summary>
    /// Ghost objenin collider'larını ayarlar
    /// </summary>
    private void ConfigureGhostColliders()
    {
        Collider[] colliders = ghostObject.GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            // Collider'ı trigger yap ki fiziksel çarpışma yapmasın
            col.isTrigger = true;
        }
    }

    /// <summary>
    /// Ghost objedeki script'leri devre dışı bırakır
    /// </summary>
    private void DisableGhostScripts()
    {
        // Building script'ini devre dışı bırak
        Building buildingScript = ghostObject.GetComponent<Building>();
        if (buildingScript != null)
        {
            buildingScript.enabled = false;
        }

        // NavMeshObstacle varsa devre dışı bırak
        UnityEngine.AI.NavMeshObstacle navObstacle = ghostObject.GetComponent<UnityEngine.AI.NavMeshObstacle>();
        if (navObstacle != null)
        {
            navObstacle.enabled = false;
        }

        // Diğer potansiyel script'leri de devre dışı bırak
        MonoBehaviour[] scripts = ghostObject.GetComponentsInChildren<MonoBehaviour>();
        foreach (MonoBehaviour script in scripts)
        {
            // BuildingPlacementManager hariç tüm script'leri devre dışı bırak
            if (script != null && !(script is Transform))
            {
                script.enabled = false;
            }
        }
    }

    /// <summary>
    /// Ghost objenin renderer'larını cache'ler
    /// </summary>
    private void CacheRenderers()
    {
        ghostRenderers = ghostObject.GetComponentsInChildren<Renderer>();
        originalMaterials = new Material[ghostRenderers.Length];

        for (int i = 0; i < ghostRenderers.Length; i++)
        {
            // Orijinal materyalleri sakla (ileride gerekebilir)
            if (ghostRenderers[i].material != null)
            {
                originalMaterials[i] = ghostRenderers[i].material;
            }
        }
    }

    /// <summary>
    /// Bina sınırlarını (bounds) hesaplar
    /// </summary>
    private void CalculateBuildingBounds()
    {
        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            // Renderer yoksa varsayılan bounds kullan
            buildingBounds = new Bounds(Vector3.zero, Vector3.one);
            return;
        }

        // Tüm renderer'ların bounds'larını birleştir
        buildingBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            buildingBounds.Encapsulate(renderers[i].bounds);
        }

        // Bounds'u local space'e çevir
        buildingBounds.center -= ghostObject.transform.position;
    }

    #endregion

    #region Position & Validation

    /// <summary>
    /// Ghost objenin pozisyonunu mouse'a göre günceller
    /// </summary>
    private void UpdateGhostPosition()
    {
        if (Mouse.current == null) return;
        if (mainCamera == null) 
        {
            Debug.LogError("[PLACEMENT] mainCamera is NULL!");
            return;
        }

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePosition);
        RaycastHit hit;

        // groundLayer 0 ise her şeye çarp
        LayerMask effectiveLayer = groundLayer.value != 0 ? groundLayer : ~0;

        if (Physics.Raycast(ray, out hit, groundCheckDistance, effectiveLayer))
        {
            // Grid snapping uygula
            Vector3 snappedPosition = SnapToGrid(hit.point);
            snappedPosition.y = hit.point.y + placementHeight;

            currentPlacementPosition = snappedPosition;
            ghostObject.transform.position = snappedPosition;
        }
    }

    /// <summary>
    /// Pozisyonu grid'e yaslar
    /// </summary>
    private Vector3 SnapToGrid(Vector3 position)
    {
        float x = Mathf.Round(position.x / gridSize) * gridSize;
        float z = Mathf.Round(position.z / gridSize) * gridSize;
        return new Vector3(x, position.y, z);
    }

    /// <summary>
    /// Yerleştirme geçerliliğini kontrol eder ve görsel geri bildirim verir
    /// </summary>
    private void UpdatePlacementValidation()
    {
        isValidPlacement = CheckPlacementValidity();
        UpdateGhostMaterial(isValidPlacement);
    }

    /// <summary>
    /// Yerleştirme alanının uygun olup olmadığını kontrol eder
    /// </summary>
    private bool CheckPlacementValidity()
    {
        if (ghostObject == null) return false;

        // Bounds boyutunu al ve padding ekle
        Vector3 halfExtents = buildingBounds.extents + Vector3.one * placementPadding;
        halfExtents.y = 2f; // Y ekseni için sabit yükseklik

        // CheckBox merkez pozisyonu
        Vector3 checkCenter = currentPlacementPosition + buildingBounds.center;
        checkCenter.y += halfExtents.y; // Biraz yukarı kaldır

        // Engel kontrolü - Physics.CheckBox kullan
        // QueryTriggerInteraction.Ignore: Trigger collider'ları yoksay (ghost objenin kendisi dahil)
        bool hasObstacle = Physics.CheckBox(
            checkCenter,
            halfExtents,
            ghostObject.transform.rotation,
            obstacleLayer,
            QueryTriggerInteraction.Ignore  // ← ÖNEMLI: Trigger'ları yoksay!
        );

        return !hasObstacle;
    }

    /// <summary>
    /// Ghost materyalini geçerlilik durumuna göre günceller
    /// </summary>
    private void UpdateGhostMaterial(bool isValid)
    {
        if (ghostRenderers == null) return;

        Material targetMaterial = isValid ? validPlacementMaterial : invalidPlacementMaterial;
        
        if (targetMaterial == null)
        {
            // Materyal atanmamışsa renk değiştir
            Color targetColor = isValid ? new Color(0f, 1f, 0f, ghostTransparency) : new Color(1f, 0f, 0f, ghostTransparency);
            
            foreach (Renderer renderer in ghostRenderers)
            {
                if (renderer != null && renderer.material != null)
                {
                    // Şeffaf materyal ayarla
                    SetMaterialTransparent(renderer.material);
                    renderer.material.color = targetColor;
                }
            }
        }
        else
        {
            // Atanmış materyali kullan
            foreach (Renderer renderer in ghostRenderers)
            {
                if (renderer != null)
                {
                    renderer.material = targetMaterial;
                }
            }
        }
    }

    /// <summary>
    /// Materyali şeffaf moda geçirir
    /// </summary>
    private void SetMaterialTransparent(Material material)
    {
        material.SetFloat("_Mode", 3); // Transparent mode
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = 3000;
    }

    #endregion

    #region Input Handling

    /// <summary>
    /// Kullanıcı girdilerini işler
    /// </summary>
    private void HandleInput()
    {
        if (Mouse.current == null) return;

        // UI üzerindeyse girdi işleme
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        // Sol tık - Yerleştir
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (isValidPlacement)
            {
                PlaceBuilding();
            }
            else
            {
                Debug.Log("⚠️ Cannot place building here - invalid location!");
                // Opsiyonel: Hata sesi çal veya UI feedback göster
            }
        }

        // Sağ tık - İptal
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            CancelPlacement();
        }

        // ESC tuşu - İptal
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelPlacement();
        }

        // R tuşu - Döndür (opsiyonel)
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            RotateGhost(90f);
        }
    }

    /// <summary>
    /// Ghost objeyi döndürür
    /// </summary>
    private void RotateGhost(float angle)
    {
        if (ghostObject != null)
        {
            ghostObject.transform.Rotate(Vector3.up, angle);
            Debug.Log($"🔄 Building rotated by {angle} degrees");
        }
    }

    #endregion

    #region Building Placement

    /// <summary>
    /// Binayı yerleştirir ve inşaat sürecini başlatır
    /// </summary>
    private void PlaceBuilding()
    {
        if (currentBuildingPrefab == null || !isValidPlacement) return;

        // Kaynak maliyetini burada kontrol et ve harca.
        // Böylece oyuncu binayı seçip yerleştirmeden iptal ederse kaynak kaybı olmaz.
        if (!currentBuildingCost.IsZero)
        {
            if (!currentBuildingCost.Spend())
            {
                Debug.LogWarning("❌ Yeterli kaynak yok, bina yerleştirilemedi!");
                CancelPlacement();
                return;
            }
        }

        GameObject placedBuildingObject;
        
        // MULTIPLAYER: PhotonNetwork.Instantiate kullan
        if (PhotonNetwork.IsConnected)
        {
            // Photon ile spawn - prefab Resources klasöründe olmalı
            string prefabName = !string.IsNullOrEmpty(currentBuildingPrefabName) 
                ? currentBuildingPrefabName 
                : currentBuildingPrefab.name;
            
            placedBuildingObject = PhotonNetwork.Instantiate(
                prefabName,
                currentPlacementPosition,
                ghostObject.transform.rotation
            );
            
            Debug.Log($"🌐 Building spawned via PhotonNetwork: {prefabName}");
        }
        else
        {
            // Singleplayer veya bağlı değilse normal Instantiate
            placedBuildingObject = Instantiate(
                currentBuildingPrefab,
                currentPlacementPosition,
                ghostObject.transform.rotation
            );
        }

        // İsim ayarla
        placedBuildingObject.name = currentBuildingPrefab.name;

        // Collider'ları düzelt - trigger'ı kapat, obstacle kontrolü için
        FixPlacedBuildingColliders(placedBuildingObject);

        // Building componentini al ve inşaat modunda başlat
        Building placedBuilding = placedBuildingObject.GetComponent<Building>();
        if (placedBuilding != null)
        {
            // İnşaat modunda başlat
            placedBuilding.StartConstruction();
            
            // Seçili köylüleri inşaata gönder
            SendSelectedVillagersToConstruction(placedBuilding);
        }

        Debug.Log($"🏗️ Building foundation placed: {placedBuildingObject.name} at {currentPlacementPosition}");

        // Event tetikle
        OnBuildingPlaced?.Invoke(placedBuildingObject);

        // Yerleştirme modunu kapat
        CancelPlacement();
    }

    /// <summary>
    /// Yerleştirilen binanın collider'larını düzeltir
    /// Ghost'ta trigger olan collider'lar gerçek binada normal collider olmalı
    /// </summary>
    private void FixPlacedBuildingColliders(GameObject placedBuilding)
    {
        Collider[] colliders = placedBuilding.GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            // Collider'ı normal (non-trigger) yap
            // Böylece obstacle layer kontrolü çalışır ve evin içine ev yerleştirilemez
            col.isTrigger = false;
            
            Debug.Log($"🔧 Collider düzeltildi: {col.gameObject.name} - isTrigger: false");
        }
    }

    /// <summary>
    /// Seçili köylüleri inşaata gönderir
    /// </summary>
    private void SendSelectedVillagersToConstruction(Building building)
    {
        if (SelectionManager.Instance == null) return;

        var selectedUnits = SelectionManager.Instance.SelectedUnits;
        if (selectedUnits == null || selectedUnits.Count == 0) return;

        bool anyVillagerSent = false;
        
        foreach (Unit unit in selectedUnits)
        {
            Villager villager = unit as Villager;
            if (villager != null)
            {
                villager.BuildTarget(building);
                anyVillagerSent = true;
            }
        }

        if (anyVillagerSent)
        {
            Debug.Log($"👷 Seçili köylüler {building.BuildingName} inşaatına gönderildi!");
        }
    }

    #endregion

    #region Debug Visualization

    /// <summary>
    /// Editor'da CheckBox alanını görselleştirir
    /// </summary>
    private void OnDrawGizmos()
    {
        if (!isPlacing || ghostObject == null) return;

        // Bounds boyutunu al ve padding ekle
        Vector3 halfExtents = buildingBounds.extents + Vector3.one * placementPadding;
        halfExtents.y = 2f;

        // CheckBox merkez pozisyonu
        Vector3 checkCenter = currentPlacementPosition + buildingBounds.center;
        checkCenter.y += halfExtents.y;

        // Geçerlilik durumuna göre renk
        Gizmos.color = isValidPlacement ? new Color(0f, 1f, 0f, 0.3f) : new Color(1f, 0f, 0f, 0.3f);
        Gizmos.matrix = Matrix4x4.TRS(checkCenter, ghostObject.transform.rotation, Vector3.one);
        Gizmos.DrawCube(Vector3.zero, halfExtents * 2f);
        
        // Wireframe
        Gizmos.color = isValidPlacement ? Color.green : Color.red;
        Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);
    }

    #endregion
}

