using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;

/// <summary>
/// Age of Empires tarzı gelişmiş seçim sistemi
/// - Box Selection (kutu çizerek seçim)
/// - Shift+Click (seçime ekleme/çıkarma)
/// - Ctrl+Click (aynı türdeki tüm birimleri seç)
/// - Double Click (ekrandaki aynı türdeki birimleri seç)
/// - Ctrl+1-9 (grup kaydet), 1-9 (grup çağır)
/// Multiplayer: Sadece kendi (IsMine) birimlerini seçebilir
/// </summary>
public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private LayerMask selectableLayer;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private RectTransform selectionBoxUI;

    [Header("Selection Settings")]
    [SerializeField] private int maxSelectionCount = 40;
    [SerializeField] private float doubleClickTime = 0.3f;
    [SerializeField] private float minBoxSelectionSize = 10f;

    // Seçili birimler listesi
    private List<Unit> selectedUnits = new List<Unit>();
    private ISelectable selectedBuilding = null;

    // Box Selection
    private bool isBoxSelecting = false;
    private Vector2 boxStartPosition;
    private Vector2 boxEndPosition;

    // Double Click detection
    private float lastClickTime = 0f;
    private Unit lastClickedUnit = null;

    // Control Groups (Ctrl+1-9)
    private Dictionary<int, List<Unit>> controlGroups = new Dictionary<int, List<Unit>>();

    // Public properties
    public List<Unit> SelectedUnits => selectedUnits;
    public int SelectedCount => selectedUnits.Count;
    public bool HasSelection => selectedUnits.Count > 0 || selectedBuilding != null;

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

        // Initialize control groups
        for (int i = 0; i <= 9; i++)
        {
            controlGroups[i] = new List<Unit>();
        }

        // Hide selection box at start
        if (selectionBoxUI != null)
        {
            selectionBoxUI.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        HandleBoxSelection();
        HandleSingleSelection();
        HandleMovementCommand();
        HandleControlGroups();
    }

    #region Box Selection

    private void HandleBoxSelection()
    {
        if (Mouse.current == null) return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();

        // Sol tuş bırakıldığında HER ZAMAN box'ı gizle ve seçimi tamamla
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            if (isBoxSelecting)
            {
                // Box yeterince büyükse box selection yap
                if (GetBoxSize() > minBoxSelectionSize)
                {
                    PerformBoxSelection();
                }
                
                isBoxSelecting = false;
            }

            // Selection box UI'ı HER ZAMAN gizle (ne olursa olsun)
            HideSelectionBox();
            return;
        }

        // UI üzerindeyse box selection başlatma
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // Ama eğer zaten seçim yapılıyorsa devam et
            if (!isBoxSelecting)
            {
                return;
            }
        }

        // Sol tuşa basıldığında box selection başlat
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            isBoxSelecting = true;
            boxStartPosition = mousePosition;
            boxEndPosition = mousePosition;
        }

        // Sol tuş basılı tutuluyorsa box'ı güncelle
        if (Mouse.current.leftButton.isPressed && isBoxSelecting)
        {
            boxEndPosition = mousePosition;
            UpdateSelectionBoxUI();
        }
    }

    private void HideSelectionBox()
    {
        if (selectionBoxUI != null)
        {
            selectionBoxUI.gameObject.SetActive(false);
        }
    }

    private float GetBoxSize()
    {
        return Vector2.Distance(boxStartPosition, boxEndPosition);
    }

    private void UpdateSelectionBoxUI()
    {
        if (selectionBoxUI == null) return;

        // Box yeterince büyükse göster
        if (GetBoxSize() > minBoxSelectionSize)
        {
            selectionBoxUI.gameObject.SetActive(true);

            // Min ve Max pozisyonları hesapla
            float minX = Mathf.Min(boxStartPosition.x, boxEndPosition.x);
            float minY = Mathf.Min(boxStartPosition.y, boxEndPosition.y);
            float maxX = Mathf.Max(boxStartPosition.x, boxEndPosition.x);
            float maxY = Mathf.Max(boxStartPosition.y, boxEndPosition.y);

            // Box boyutu
            float width = maxX - minX;
            float height = maxY - minY;

            // Anchor ve Pivot'u sol-alt köşeye ayarla (kayma olmasın)
            selectionBoxUI.anchorMin = Vector2.zero;
            selectionBoxUI.anchorMax = Vector2.zero;
            selectionBoxUI.pivot = Vector2.zero;

            // Pozisyon (sol-alt köşe) ve boyut
            selectionBoxUI.anchoredPosition = new Vector2(minX, minY);
            selectionBoxUI.sizeDelta = new Vector2(width, height);
        }
        else
        {
            selectionBoxUI.gameObject.SetActive(false);
        }
    }

    private void PerformBoxSelection()
    {
        // Shift basılı değilse önceki seçimi temizle
        bool addToSelection = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
        
        if (!addToSelection)
        {
            ClearSelection();
        }

        // Tüm Unit'leri bul
        Unit[] allUnits = FindObjectsOfType<Unit>();

        // Box içindeki birimleri seç
        Rect selectionRect = GetSelectionRect();
        
        foreach (Unit unit in allUnits)
        {
            if (unit == null) continue;

            Vector3 screenPos = mainCamera.WorldToScreenPoint(unit.transform.position);
            
            // Kamera arkasındaki birimleri atla
            if (screenPos.z < 0) continue;

            Vector2 screenPos2D = new Vector2(screenPos.x, screenPos.y);

            if (selectionRect.Contains(screenPos2D))
            {
                AddUnitToSelection(unit);
            }
        }

        UpdateSelectionUI();
        Debug.Log($"📦 Box Selection: {selectedUnits.Count} birim seçildi");
    }

    private Rect GetSelectionRect()
    {
        Vector2 min = Vector2.Min(boxStartPosition, boxEndPosition);
        Vector2 max = Vector2.Max(boxStartPosition, boxEndPosition);
        return new Rect(min, max - min);
    }

    #endregion

    #region Single Selection

    private void HandleSingleSelection()
    {
        if (Mouse.current == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        // UI üzerindeyse tıklamayı yoksay
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        // Box selection yapılıyorsa single selection yapma
        if (GetBoxSize() > minBoxSelectionSize) return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePosition);
        RaycastHit hit;

        bool shiftPressed = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
        bool ctrlPressed = Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, selectableLayer))
        {
            // Unit seçimi
            Unit unit = hit.collider.GetComponent<Unit>();
            if (unit == null)
            {
                // Parent'ta da ara (child collider olabilir)
                unit = hit.collider.GetComponentInParent<Unit>();
            }
            
            if (unit != null)
            {
                HandleUnitClick(unit, shiftPressed, ctrlPressed);
                return;
            }

            // Building seçimi
            Building building = hit.collider.GetComponent<Building>();
            if (building != null)
            {
                HandleBuildingClick(building);
                return;
            }
        }
        else
        {
            // Boşluğa tıklandı - seçimi temizle
            if (!shiftPressed)
            {
                ClearSelection();
            }
        }
    }

    private void HandleUnitClick(Unit unit, bool shiftPressed, bool ctrlPressed)
    {
        float currentTime = Time.time;

        // Double Click kontrolü
        if (unit == lastClickedUnit && (currentTime - lastClickTime) < doubleClickTime)
        {
            // Double click - ekrandaki aynı türdeki birimleri seç
            SelectAllUnitsOfTypeOnScreen(unit);
            lastClickedUnit = null;
            return;
        }

        lastClickTime = currentTime;
        lastClickedUnit = unit;

        // Ctrl+Click - aynı türdeki TÜM birimleri seç
        if (ctrlPressed)
        {
            SelectAllUnitsOfType(unit);
            return;
        }

        // Shift+Click - seçime ekle/çıkar
        if (shiftPressed)
        {
            if (selectedUnits.Contains(unit))
            {
                RemoveUnitFromSelection(unit);
            }
            else
            {
                AddUnitToSelection(unit);
            }
        }
        else
        {
            // Normal click - sadece bu birimi seç
            ClearSelection();
            AddUnitToSelection(unit);
        }

        UpdateSelectionUI();
    }

    private void HandleBuildingClick(Building building)
    {
        // MULTIPLAYER: Sadece kendi binalarını seçebilir
        if (PhotonNetwork.IsConnected)
        {
            PhotonView pv = building.GetComponent<PhotonView>();
            if (pv != null && !pv.IsMine)
            {
                Debug.Log($"⚠️ Cannot select enemy building: {building.BuildingName}");
                return;
            }
        }
        
        // Binalar tek seçilir, birim seçimini temizle
        ClearSelection();
        
        selectedBuilding = building;
        building.OnSelected();
        
        Debug.Log($"🏠 Building selected: {building.BuildingName}");
    }

    #endregion

    #region Selection Methods

    private void AddUnitToSelection(Unit unit)
    {
        if (unit == null) return;
        if (selectedUnits.Contains(unit)) return;
        if (selectedUnits.Count >= maxSelectionCount) return;
        
        // MULTIPLAYER: Sadece kendi birimlerini seçebilir
        if (PhotonNetwork.IsConnected)
        {
            PhotonView pv = unit.GetComponent<PhotonView>();
            if (pv != null && !pv.IsMine)
            {
                Debug.Log($"⚠️ Cannot select enemy unit: {unit.UnitName}");
                return;
            }
        }

        // Bina seçiliyse temizle
        if (selectedBuilding != null)
        {
            selectedBuilding.OnDeselected();
            selectedBuilding = null;
            SelectableUIManager.Instance?.HideUI();
        }

        selectedUnits.Add(unit);
        unit.OnSelected();
    }

    private void RemoveUnitFromSelection(Unit unit)
    {
        if (unit == null) return;
        if (!selectedUnits.Contains(unit)) return;

        selectedUnits.Remove(unit);
        unit.OnDeselected();
        
        UpdateSelectionUI();
    }

    public void ClearSelection()
    {
        // Tüm birimleri deselect et
        foreach (Unit unit in selectedUnits)
        {
            if (unit != null)
            {
                unit.OnDeselected();
            }
        }
        selectedUnits.Clear();

        // Binayı deselect et
        if (selectedBuilding != null)
        {
            selectedBuilding.OnDeselected();
            selectedBuilding = null;
        }

        SelectableUIManager.Instance?.HideUI();
    }

    private void SelectAllUnitsOfType(Unit referenceUnit)
    {
        ClearSelection();

        Unit[] allUnits = FindObjectsOfType<Unit>();
        System.Type unitType = referenceUnit.GetType();

        foreach (Unit unit in allUnits)
        {
            if (unit.GetType() == unitType)
            {
                AddUnitToSelection(unit);
            }
        }

        UpdateSelectionUI();
        Debug.Log($"🎯 Ctrl+Click: {selectedUnits.Count} adet {unitType.Name} seçildi");
    }

    private void SelectAllUnitsOfTypeOnScreen(Unit referenceUnit)
    {
        ClearSelection();

        Unit[] allUnits = FindObjectsOfType<Unit>();
        System.Type unitType = referenceUnit.GetType();

        foreach (Unit unit in allUnits)
        {
            if (unit.GetType() != unitType) continue;

            // Ekranda görünüyor mu kontrol et
            Vector3 screenPos = mainCamera.WorldToScreenPoint(unit.transform.position);
            if (screenPos.z > 0 && 
                screenPos.x >= 0 && screenPos.x <= Screen.width &&
                screenPos.y >= 0 && screenPos.y <= Screen.height)
            {
                AddUnitToSelection(unit);
            }
        }

        UpdateSelectionUI();
        Debug.Log($"🎯 Double Click: Ekrandaki {selectedUnits.Count} adet {unitType.Name} seçildi");
    }

    private void UpdateSelectionUI()
    {
        if (selectedUnits.Count == 0)
        {
            SelectableUIManager.Instance?.HideUI();
            return;
        }

        // İlk seçili birimin UI'ını göster
        // TODO: Çoklu seçim UI'ı eklenebilir
        if (selectedUnits.Count == 1)
        {
            SelectableUIManager.Instance?.ShowUI(selectedUnits[0]);
        }
        else
        {
            // Çoklu seçimde ilk birimi göster (ileride özel UI eklenebilir)
            SelectableUIManager.Instance?.ShowUI(selectedUnits[0]);
        }
    }

    #endregion

    #region Control Groups (Ctrl+1-9)

    private void HandleControlGroups()
    {
        if (Keyboard.current == null) return;

        bool ctrlPressed = Keyboard.current.ctrlKey.isPressed;

        // Numara tuşlarını kontrol et (1-9 ve 0)
        for (int i = 0; i <= 9; i++)
        {
            Key key = (Key)((int)Key.Digit1 + i - 1);
            if (i == 0) key = Key.Digit0;

            if (Keyboard.current[key].wasPressedThisFrame)
            {
                if (ctrlPressed)
                {
                    // Ctrl+Numara: Grubu kaydet
                    SaveControlGroup(i);
                }
                else
                {
                    // Sadece Numara: Grubu çağır
                    RecallControlGroup(i);
                }
            }
        }
    }

    private void SaveControlGroup(int groupNumber)
    {
        controlGroups[groupNumber].Clear();
        controlGroups[groupNumber].AddRange(selectedUnits);
        
        Debug.Log($"💾 Grup {groupNumber} kaydedildi: {selectedUnits.Count} birim");
    }

    private void RecallControlGroup(int groupNumber)
    {
        List<Unit> group = controlGroups[groupNumber];
        
        // Ölen birimleri temizle
        group.RemoveAll(u => u == null);

        if (group.Count == 0)
        {
            Debug.Log($"📭 Grup {groupNumber} boş");
            return;
        }

        ClearSelection();

        foreach (Unit unit in group)
        {
            AddUnitToSelection(unit);
        }

        UpdateSelectionUI();
        Debug.Log($"📋 Grup {groupNumber} çağrıldı: {selectedUnits.Count} birim");
    }

    #endregion

    #region Movement Command

    private void HandleMovementCommand()
    {
        if (Mouse.current == null) return;
        if (!Mouse.current.rightButton.wasPressedThisFrame) return;

        // UI üzerindeyse tıklamayı yoksay
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        // Rally point yerleştirme modu aktifse
        if (selectedBuilding != null && selectedBuilding is Building rallyBuilding && rallyBuilding.IsPlacingRallyPoint)
        {
            HandleRallyPointPlacement(rallyBuilding);
            return;
        }

        // Bina seçiliyken sağ tıklama = direkt rally point ata (birim seçili olmasa bile)
        if (selectedBuilding != null && selectedBuilding is Building selectedBldg && selectedBldg.IsConstructed && selectedUnits.Count == 0)
        {
            HandleDirectRallyPointPlacement(selectedBldg);
            return;
        }

        if (selectedUnits.Count == 0)
        {
            return;
        }

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePosition);
        RaycastHit hit;

        // Önce kaynak ve inşaat halindeki bina kontrolü yap (köylüler için)
        // QueryTriggerInteraction.Collide: Trigger collider'lara da çarp
        bool hitSelectable = Physics.Raycast(ray, out hit, Mathf.Infinity, selectableLayer, QueryTriggerInteraction.Collide);
        
        // DEBUG: Raycast sonucunu logla
        Debug.Log($"[RightClick] hitSelectable: {hitSelectable}, hit: {(hit.collider != null ? hit.collider.name : "null")}");
        
        // selectableLayer'da bir şey bulamadıysak, tüm layer'lara bak (building için)
        if (!hitSelectable)
        {
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, ~0, QueryTriggerInteraction.Collide))
            {
                Debug.Log($"[RightClick] Fallback raycast hit: {hit.collider.name}");
                
                // İnşaat halindeki bina mı kontrol et
                Building buildingCheck = hit.collider.GetComponent<Building>();
                if (buildingCheck == null)
                {
                    buildingCheck = hit.collider.GetComponentInParent<Building>();
                    if (buildingCheck != null)
                    {
                        Debug.Log($"[RightClick] Building found in PARENT: {buildingCheck.BuildingName}");
                    }
                }
                else
                {
                    Debug.Log($"[RightClick] Building found directly: {buildingCheck.BuildingName}");
                }
                
                if (buildingCheck != null)
                {
                    Debug.Log($"[RightClick] Building IsConstructed: {buildingCheck.IsConstructed}");
                    
                    if (!buildingCheck.IsConstructed)
                    {
                        // Seçili köylüleri inşaata gönder
                        bool anyVillagerSentCheck = false;
                        foreach (Unit unit in selectedUnits)
                        {
                            Villager villager = unit as Villager;
                            if (villager != null)
                            {
                                Debug.Log($"🏗️ {villager.UnitName} inşaata katılıyor: {buildingCheck.BuildingName}");
                                villager.BuildTarget(buildingCheck);
                                anyVillagerSentCheck = true;
                            }
                        }
                        
                        if (anyVillagerSentCheck)
                        {
                            return;
                        }
                    }
                }
            }
        }
        
        if (hitSelectable)
        {
            Debug.Log($"[RightClick] selectableLayer hit: {hit.collider.name}");
            
            // DÜŞMAN UNIT'E SALDIRI KONTROLÜ
            Unit targetUnit = hit.collider.GetComponent<Unit>();
            if (targetUnit == null)
            {
                targetUnit = hit.collider.GetComponentInParent<Unit>();
            }
            
            if (targetUnit != null && !targetUnit.IsDead)
            {
                // Bu düşman mı kontrol et (farklı oyuncuya ait mi?)
                bool isEnemy = false;
                
                if (targetUnit.photonView != null)
                {
                    // Multiplayer: PhotonView sahibi farklıysa düşman
                    isEnemy = !targetUnit.photonView.IsMine;
                }
                
                if (isEnemy)
                {
                    Debug.Log($"⚔️ Düşman tespit edildi: {targetUnit.UnitName}");
                    
                    bool anyAttackerSent = false;
                    foreach (Unit unit in selectedUnits)
                    {
                        Soldier soldier = unit as Soldier;
                        if (soldier != null && !soldier.IsDead)
                        {
                            Debug.Log($"⚔️ {soldier.UnitName} saldırıya gönderiliyor: {targetUnit.UnitName}");
                            soldier.SetTarget(targetUnit);
                            anyAttackerSent = true;
                        }
                    }
                    
                    if (anyAttackerSent)
                    {
                        return; // Saldırı komutu verildi
                    }
                    else
                    {
                        Debug.Log("⚠️ Seçili birimler arasında savaşçı yok");
                    }
                }
            }
            
            // Kaynak mı kontrol et
            Resource resource = hit.collider.GetComponent<Resource>();
            if (resource != null)
            {
                // Seçili köylüleri kaynağa gönder
                bool anyVillagerSent = false;
                foreach (Unit unit in selectedUnits)
                {
                    Villager villager = unit as Villager;
                    if (villager != null)
                    {
                        Debug.Log($"🌲 {villager.UnitName} kaynağa gönderiliyor: {resource.ResourceName}");
                        villager.GatherResource(resource);
                        anyVillagerSent = true;
                    }
                }
                
                if (anyVillagerSent)
                {
                    return; // Kaynak komutu verildi, hareket komutuna geçme
                }
                else
                {
                    Debug.Log("⚠️ Seçili birimler arasında köylü yok, kaynak toplanamaz");
                }
            }

            // İnşaat halindeki bina mı kontrol et (parent'ta da ara - collider child'da olabilir)
            Building building = hit.collider.GetComponent<Building>();
            if (building == null)
            {
                building = hit.collider.GetComponentInParent<Building>();
                if (building != null)
                {
                    Debug.Log($"[RightClick] Building found in PARENT (selectable): {building.BuildingName}");
                }
            }
            else
            {
                Debug.Log($"[RightClick] Building found directly (selectable): {building.BuildingName}");
            }
            
            if (building != null)
            {
                Debug.Log($"[RightClick] Building IsConstructed (selectable): {building.IsConstructed}");
                
                // DÜŞMAN BİNASINA SALDIRI KONTROLÜ
                bool isEnemyBuilding = false;
                if (building.photonView != null)
                {
                    isEnemyBuilding = !building.photonView.IsMine;
                }
                
                if (isEnemyBuilding)
                {
                    Debug.Log($"⚔️ Düşman binası tespit edildi: {building.BuildingName}");
                    
                    bool anyAttackerSent = false;
                    foreach (Unit unit in selectedUnits)
                    {
                        Soldier soldier = unit as Soldier;
                        if (soldier != null && !soldier.IsDead)
                        {
                            Debug.Log($"⚔️ {soldier.UnitName} binaya saldırıya gönderiliyor: {building.BuildingName}");
                            soldier.SetBuildingTarget(building);
                            anyAttackerSent = true;
                        }
                    }
                    
                    if (anyAttackerSent)
                    {
                        return; // Saldırı komutu verildi
                    }
                    else
                    {
                        Debug.Log("⚠️ Seçili birimler arasında savaşçı yok, binaya saldırılamaz");
                    }
                }
                
                // InfiniteResourceBuilding'e sağ tıklama (Mill, Plantation vb.) - köylüleri farming'e gönder
                InfiniteResourceBuilding infiniteResourceBuilding = building as InfiniteResourceBuilding;
                if (infiniteResourceBuilding != null && building.IsConstructed)
                {
                    bool anyVillagerSent = false;
                    foreach (Unit unit in selectedUnits)
                    {
                        Villager villager = unit as Villager;
                        if (villager != null)
                        {
                            Debug.Log($"🏭 {villager.UnitName} sınırsız kaynak binasına gönderiliyor: {infiniteResourceBuilding.BuildingName}");
                            villager.WorkAtInfiniteResourceBuilding(infiniteResourceBuilding);
                            anyVillagerSent = true;
                        }
                    }
                    
                    if (anyVillagerSent)
                    {
                        return; // Farming komutu verildi
                    }
                    else
                    {
                        Debug.Log("⚠️ Seçili birimler arasında köylü yok, binada çalışılamaz");
                    }
                }
                else if (!building.IsConstructed)
                {
                    // Seçili köylüleri inşaata gönder
                    bool anyVillagerSent = false;
                    foreach (Unit unit in selectedUnits)
                    {
                        Villager villager = unit as Villager;
                        if (villager != null)
                        {
                            Debug.Log($"🏗️ {villager.UnitName} inşaata katılıyor: {building.BuildingName}");
                            villager.BuildTarget(building);
                            anyVillagerSent = true;
                        }
                    }
                    
                    if (anyVillagerSent)
                    {
                        return; // İnşaat komutu verildi, hareket komutuna geçme
                    }
                    else
                    {
                        Debug.Log("⚠️ Seçili birimler arasında köylü yok, inşaat yapılamaz");
                    }
                }
            }
        }

        // Kaynak veya inşaat değilse normal hareket komutu
        if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            Vector3 targetPosition = hit.point;

            // Köylülerin kaynak toplama işlemini durdur
            foreach (Unit unit in selectedUnits)
            {
                Villager villager = unit as Villager;
                if (villager != null)
                {
                    villager.StopGathering();
                }
            }

            // Formasyonlu hareket (basit grid formasyonu)
            MoveUnitsInFormation(targetPosition);
        }
    }

    private void MoveUnitsInFormation(Vector3 targetPosition)
    {
        int unitCount = selectedUnits.Count;
        
        if (unitCount == 1)
        {
            // Tek birim - direkt hedefe git
            selectedUnits[0].MoveToPosition(targetPosition);
            Debug.Log($"➡️ {selectedUnits[0].UnitName} hareket ediyor: {targetPosition}");
            return;
        }

        // Çoklu birim - grid formasyonu
        int columns = Mathf.CeilToInt(Mathf.Sqrt(unitCount));
        float spacing = 2f;

        for (int i = 0; i < unitCount; i++)
        {
            int row = i / columns;
            int col = i % columns;

            Vector3 offset = new Vector3(
                (col - columns / 2f) * spacing,
                0,
                (row - columns / 2f) * spacing
            );

            Vector3 unitTarget = targetPosition + offset;
            selectedUnits[i].MoveToPosition(unitTarget);
        }

        Debug.Log($"➡️ {unitCount} birim formasyonla hareket ediyor");
    }

    #endregion

    #region Public Methods

    public ISelectable GetCurrentlySelectedObject()
    {
        if (selectedBuilding != null) return selectedBuilding;
        if (selectedUnits.Count > 0) return selectedUnits[0];
        return null;
    }

    public List<Unit> GetSelectedUnits()
    {
        return new List<Unit>(selectedUnits);
    }

    public bool IsUnitSelected(Unit unit)
    {
        return selectedUnits.Contains(unit);
    }

    #endregion

    #region Rally Point

    /// <summary>
    /// Rally point yerleştirme işlemini yönetir
    /// </summary>
    private void HandleRallyPointPlacement(Building building)
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePosition);
        RaycastHit hit;

        // Zemine raycast yap
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
        {
            // Rally point'i yerleştir
            building.PlaceRallyPointAt(hit.point);
            Debug.Log($"🚩 Rally point yerleştirildi: {hit.point}");
        }
        else if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            // Herhangi bir yere raycast oldu, oraya yerleştir
            building.PlaceRallyPointAt(hit.point);
            Debug.Log($"🚩 Rally point yerleştirildi (fallback): {hit.point}");
        }
    }

    /// <summary>
    /// Bina seçiliyken direkt sağ tıklama ile rally point atar
    /// (SetRallyPoint butonuna basmadan)
    /// </summary>
    private void HandleDirectRallyPointPlacement(Building building)
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePosition);
        RaycastHit hit;

        // Zemine raycast yap
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
        {
            building.PlaceRallyPointAt(hit.point);
            Debug.Log($"🚩 Rally point direkt atandı: {hit.point}");
        }
        else if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            building.PlaceRallyPointAt(hit.point);
            Debug.Log($"🚩 Rally point direkt atandı (fallback): {hit.point}");
        }
    }

    #endregion
}
