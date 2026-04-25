using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class SelectableUIManager : MonoBehaviour
{
    public static SelectableUIManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject buildingUIPanel;
    [SerializeField] private GameObject propertiesPanel;
    [SerializeField] private GameObject gridPanel;

    [Header("Properties Panel")]
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI attackText;
    [SerializeField] private TextMeshProUGUI rangeText;
    [SerializeField] private TextMeshProUGUI attackSpeedText;

    [Header("Grid Settings")]
    [SerializeField] private GameObject gridSlotPrefab;
    [SerializeField] private Transform gridContainer;
    private GameObject[,] gridSlots = new GameObject[3, 6];
    private BuildingUISlot[,] slotScripts = new BuildingUISlot[3, 6];

    [Header("Production Queue")]
    [SerializeField] private GameObject queuePanel;
    [SerializeField] private Transform queueContainer;
    [SerializeField] private GameObject queueSlotPrefab;
    [SerializeField] private int maxQueueSlots = 5;
    private List<ProductionQueueSlot> queueSlots = new List<ProductionQueueSlot>();

    private ISelectable currentSelectedObject;
    private TownCenter currentTownCenter;
    private Barracks currentBarracks;
    private List<UnitAction> currentActions = new List<UnitAction>();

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

        InitializeUI();
    }

    private void InitializeUI()
    {
        // Hide UI at start
        if (buildingUIPanel != null)
        {
            buildingUIPanel.SetActive(false);
        }

        // Hide queue panel at start and make it transparent
        if (queuePanel != null)
        {
            queuePanel.SetActive(false);
            
            // Remove background color from queue panel
            Image queuePanelImage = queuePanel.GetComponent<Image>();
            if (queuePanelImage != null)
            {
                queuePanelImage.color = new Color(0, 0, 0, 0); // Fully transparent
            }
        }

        // Create grid slots
        CreateGridSlots();

        // Create queue slots
        CreateQueueSlots();
    }

    private void CreateQueueSlots()
    {
        if (queueContainer == null) return;

        // Clear existing slots
        foreach (Transform child in queueContainer)
        {
            Destroy(child.gameObject);
        }
        queueSlots.Clear();

        // Create queue slots dynamically if no prefab
        for (int i = 0; i < maxQueueSlots; i++)
        {
            GameObject slotObj;
            
            if (queueSlotPrefab != null)
            {
                slotObj = Instantiate(queueSlotPrefab, queueContainer);
            }
            else
            {
                // Create default slot
                slotObj = CreateDefaultQueueSlot();
                slotObj.transform.SetParent(queueContainer, false);
            }

            slotObj.name = $"QueueSlot_{i}";
            slotObj.SetActive(true);

            ProductionQueueSlot slot = slotObj.GetComponent<ProductionQueueSlot>();
            if (slot == null)
            {
                slot = slotObj.AddComponent<ProductionQueueSlot>();
            }

            slot.Initialize(i);
            slot.SetEmpty();
            queueSlots.Add(slot);
        }
    }

    private GameObject CreateDefaultQueueSlot()
    {
        float slotSize = 45f;

        GameObject slotObj = new GameObject("QueueSlot");
        RectTransform rect = slotObj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(slotSize, slotSize);

        // Background
        Image bg = slotObj.AddComponent<Image>();
        bg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);

        // Icon child
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(slotObj.transform, false);
        RectTransform iconRect = iconObj.AddComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(3, 3);
        iconRect.offsetMax = new Vector2(-3, -3);
        Image iconImage = iconObj.AddComponent<Image>();
        iconImage.color = Color.white;
        iconImage.preserveAspect = true;
        iconImage.enabled = false;

        // Timer Text (kalan süre - icon üstünde ortalanmış)
        GameObject timerObj = new GameObject("TimerText");
        timerObj.transform.SetParent(slotObj.transform, false);
        RectTransform timerRect = timerObj.AddComponent<RectTransform>();
        timerRect.anchorMin = Vector2.zero;
        timerRect.anchorMax = Vector2.one;
        timerRect.offsetMin = Vector2.zero;
        timerRect.offsetMax = Vector2.zero;
        
        TMPro.TextMeshProUGUI timerText = timerObj.AddComponent<TMPro.TextMeshProUGUI>();
        timerText.text = "";
        timerText.fontSize = 18;
        timerText.fontStyle = TMPro.FontStyles.Bold;
        timerText.color = Color.white;
        timerText.alignment = TMPro.TextAlignmentOptions.Center;
        timerText.enableWordWrapping = false;
        timerText.raycastTarget = false;
        timerText.enabled = false;
        
        // Outline efekti için
        timerText.outlineWidth = 0.2f;
        timerText.outlineColor = Color.black;

        return slotObj;
    }

    private void CreateGridSlots()
    {
        if (gridContainer == null || gridSlotPrefab == null)
        {
            return;
        }

        // Clear existing slots
        foreach (Transform child in gridContainer)
        {
            Destroy(child.gameObject);
        }

        // Create 3x6 grid (3 rows, 6 columns)
        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 6; col++)
            {
                GameObject slot = Instantiate(gridSlotPrefab, gridContainer);
                slot.name = $"GridSlot_{row}_{col}";
                gridSlots[row, col] = slot;

                // Get or add BuildingUISlot component
                BuildingUISlot slotScript = slot.GetComponent<BuildingUISlot>();
                if (slotScript == null)
                {
                    slotScript = slot.AddComponent<BuildingUISlot>();
                }
                slotScripts[row, col] = slotScript;

                // Clear slot by default
                slotScript.ClearSlot();
            }
        }
    }

    /// <summary>
    /// Show UI for any selectable (Building, Unit, Resource)
    /// Dynamically populates action grid based on GetActions()
    /// </summary>
    public void ShowUI(ISelectable selectable)
    {
        currentSelectedObject = selectable;

        if (buildingUIPanel != null)
        {
            buildingUIPanel.SetActive(true);
        }

        UpdatePropertiesPanel();
        
        // Get actions from the selectable and populate grid
        SetupActionsGrid(selectable);

        // Check if it's a TownCenter for queue display
        currentTownCenter = selectable as TownCenter;
        currentBarracks = selectable as Barracks;
        
        if (currentTownCenter != null || currentBarracks != null)
        {
            ShowQueuePanel();
        }
        else
        {
            HideQueuePanel();
        }
    }

    private void ShowQueuePanel()
    {
        if (queuePanel != null)
        {
            queuePanel.SetActive(true);
        }
    }

    private void HideQueuePanel()
    {
        currentTownCenter = null;
        currentBarracks = null;
        
        if (queuePanel != null)
        {
            queuePanel.SetActive(false);
        }

        // Clear all queue slots
        foreach (var slot in queueSlots)
        {
            if (slot != null)
            {
                slot.SetEmpty();
            }
        }
    }

    /// <summary>
    /// Show UI for units - same as ShowUI but kept for backwards compatibility
    /// </summary>
    public void ShowUnitUI(Unit unit)
    {
        ShowUI(unit);
    }

    /// <summary>
    /// Setup action grid based on selectable's actions
    /// </summary>
    private void SetupActionsGrid(ISelectable selectable)
    {
        ClearAllSlots();
        currentActions.Clear();

        if (selectable == null) return;

        // Get actions from the selectable
        List<UnitAction> actions = selectable.GetActions();
        currentActions = actions;

        // Populate grid slots with actions
        int actionIndex = 0;
        for (int row = 0; row < 3 && actionIndex < actions.Count; row++)
        {
            for (int col = 0; col < 6 && actionIndex < actions.Count; col++)
            {
                UnitAction action = actions[actionIndex];
                
                if (slotScripts[row, col] != null && action != null)
                {
                    // Get hotkey from action name or index
                    string hotkey = GetHotkeyForSlot(row, col);
                    
                    slotScripts[row, col].SetSlotData(
                        action.actionIcon,
                        hotkey,
                        () => ExecuteAction(action),
                        action.IsAvailable()
                    );
                }
                
                actionIndex++;
            }
        }
    }

    /// <summary>
    /// Execute an action
    /// </summary>
    private void ExecuteAction(UnitAction action)
    {
        if (action != null)
        {
            action.Execute();
        }
    }

    /// <summary>
    /// Get hotkey string for a grid position
    /// </summary>
    private string GetHotkeyForSlot(int row, int col)
    {
        // Row 0: Q W E R T Y
        // Row 1: A S D F G H
        // Row 2: Z X C V B N
        string[,] hotkeys = new string[,]
        {
            { "Q", "W", "E", "R", "T", "Y" },
            { "A", "S", "D", "F", "G", "H" },
            { "Z", "X", "C", "V", "B", "N" }
        };
        
        if (row >= 0 && row < 3 && col >= 0 && col < 6)
        {
            return hotkeys[row, col];
        }
        return "";
    }

    private void ClearAllSlots()
    {
        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 6; col++)
            {
                if (slotScripts[row, col] != null)
                {
                    slotScripts[row, col].ClearSlot();
                }
            }
        }
    }

    public void HideUI()
    {
        currentSelectedObject = null;

        if (buildingUIPanel != null)
        {
            buildingUIPanel.SetActive(false);
        }

        HideQueuePanel();
    }

    private void UpdatePropertiesPanel()
    {
        if (currentSelectedObject == null) return;

        if (nameText != null)
        {
            nameText.text = $"Name: {currentSelectedObject.GetName()}";
        }

        if (healthText != null)
        {
            healthText.text = $"Health: {currentSelectedObject.GetCurrentHealth():F0}/{currentSelectedObject.GetMaxHealth():F0}";
        }

        if (attackText != null)
        {
            attackText.text = $"Attack: {currentSelectedObject.GetAttackDamage():F0}";
        }

        if (rangeText != null)
        {
            rangeText.text = $"Range: {currentSelectedObject.GetAttackRange():F0}";
        }

        if (attackSpeedText != null)
        {
            attackSpeedText.text = $"Attack Speed: {currentSelectedObject.GetAttackSpeed():F2}";
        }
    }

    private void Update()
    {
        // Update health in real-time if object is selected
        if (currentSelectedObject != null && buildingUIPanel != null && buildingUIPanel.activeSelf)
        {
            if (healthText != null)
            {
                healthText.text = $"Health: {currentSelectedObject.GetCurrentHealth():F0}/{currentSelectedObject.GetMaxHealth():F0}";
            }

            // Update production queue display
            UpdateQueueDisplay();
        }
    }

    /// <summary>
    /// Update production queue display for TownCenter or Barracks
    /// </summary>
    private void UpdateQueueDisplay()
    {
        // TownCenter queue
        if (currentTownCenter != null)
        {
            UpdateTownCenterQueue();
            return;
        }
        
        // Barracks queue
        if (currentBarracks != null)
        {
            UpdateBarracksQueue();
            return;
        }
    }

    /// <summary>
    /// TownCenter kuyruk görüntüsünü güncelle
    /// </summary>
    private void UpdateTownCenterQueue()
    {
        if (currentTownCenter == null) return;
        if (queueSlots.Count == 0) return;

        int queueCount = currentTownCenter.QueueCount;
        bool isProducing = currentTownCenter.IsProducing;
        float remainingTime = currentTownCenter.GetRemainingTime();

        for (int i = 0; i < queueSlots.Count; i++)
        {
            if (queueSlots[i] == null) continue;

            if (i < queueCount)
            {
                // Bu slot dolu - QueueItem'dan icon'u al
                var queueItem = currentTownCenter.GetQueueItem(i);
                Sprite itemIcon = queueItem?.icon;
                
                queueSlots[i].SetIcon(itemIcon);

                if (i == 0 && isProducing)
                {
                    // İlk slot aktif üretimde - kalan süreyi göster
                    queueSlots[i].SetRemainingTime(remainingTime);
                }
                else
                {
                    // Bekleyen slotlar - timer yok, sadece icon
                    queueSlots[i].HideTimer();
                }

                // Sağ tık ile iptal
                int slotIndex = i;
                queueSlots[i].SetCancelCallback(() => CancelTownCenterQueueItem(slotIndex));
            }
            else
            {
                // Bu slot boş
                queueSlots[i].SetEmpty();
            }
        }
    }

    /// <summary>
    /// Barracks kuyruk görüntüsünü güncelle
    /// </summary>
    private void UpdateBarracksQueue()
    {
        if (currentBarracks == null) return;
        if (queueSlots.Count == 0) return;

        int queueCount = currentBarracks.QueueCount;
        bool isProducing = currentBarracks.IsProducing;
        float remainingTime = currentBarracks.GetRemainingTime();

        for (int i = 0; i < queueSlots.Count; i++)
        {
            if (queueSlots[i] == null) continue;

            if (i < queueCount)
            {
                // Kuyruktaki item'in ikonunu al
                Barracks.QueueItem queueItem = currentBarracks.GetQueueItem(i);
                Sprite unitIcon = queueItem?.icon;

                // Bu slot dolu - icon'u göster
                queueSlots[i].SetIcon(unitIcon);

                if (i == 0 && isProducing)
                {
                    // İlk slot aktif üretimde - kalan süreyi göster
                    queueSlots[i].SetRemainingTime(remainingTime);
                }
                else
                {
                    // Bekleyen slotlar - timer yok, sadece icon
                    queueSlots[i].HideTimer();
                }

                // Sağ tık ile iptal
                int slotIndex = i;
                queueSlots[i].SetCancelCallback(() => CancelBarracksQueueItem(slotIndex));
            }
            else
            {
                // Bu slot boş
                queueSlots[i].SetEmpty();
            }
        }
    }

    /// <summary>
    /// Cancel TownCenter queue item (right-click on queue slot)
    /// </summary>
    private void CancelTownCenterQueueItem(int index)
    {
        if (currentTownCenter != null)
        {
            currentTownCenter.CancelLastInQueue();
            Debug.Log($"TownCenter queue item cancelled");
        }
    }

    /// <summary>
    /// Cancel Barracks queue item (right-click on queue slot)
    /// </summary>
    private void CancelBarracksQueueItem(int index)
    {
        if (currentBarracks != null)
        {
            currentBarracks.CancelLastInQueue();
            Debug.Log($"Barracks queue item cancelled");
        }
    }
}

