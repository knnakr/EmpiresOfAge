using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Represents a single slot in the building's production grid
/// Can display unit/tech icons and handle click events
/// </summary>
public class BuildingUISlot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI hotKeyText;
    [SerializeField] private Button button;
    [SerializeField] private GameObject disabledOverlay;

    [Header("Slot Data")]
    [SerializeField] private Sprite slotIcon;
    [SerializeField] private string hotKey;
    [SerializeField] private bool isEnabled = true;

    private System.Action onClickCallback;

    private void Awake()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }
        
        if (button != null)
        {
            button.onClick.AddListener(OnSlotClicked);
        }
    }

    public void SetSlotData(Sprite icon, string key, System.Action callback, bool enabled = true)
    {
        slotIcon = icon;
        hotKey = key;
        onClickCallback = callback;
        isEnabled = enabled;

        UpdateVisuals();
    }

    public void SetIcon(Sprite icon)
    {
        slotIcon = icon;
        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }
    }

    public void SetHotKey(string key)
    {
        hotKey = key;
        if (hotKeyText != null)
        {
            hotKeyText.text = key;
            hotKeyText.enabled = !string.IsNullOrEmpty(key);
        }
    }

    public void SetEnabled(bool enabled)
    {
        isEnabled = enabled;
        if (button != null)
        {
            button.interactable = enabled;
        }
        if (disabledOverlay != null)
        {
            disabledOverlay.SetActive(!enabled);
        }
    }

    public void ClearSlot()
    {
        slotIcon = null;
        hotKey = "";
        onClickCallback = null;
        isEnabled = false;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        // Icon
        if (iconImage != null)
        {
            iconImage.sprite = slotIcon;
            iconImage.enabled = slotIcon != null;
            
            // Make sure color is visible when icon exists
            if (slotIcon != null)
            {
                iconImage.color = Color.white;
            }
            else
            {
                iconImage.color = new Color(1, 1, 1, 0); // Transparent when no icon
            }
        }

        // HotKey text
        if (hotKeyText != null)
        {
            hotKeyText.text = hotKey;
            hotKeyText.enabled = !string.IsNullOrEmpty(hotKey);
        }

        // Button interactability
        if (button != null)
        {
            bool shouldBeInteractable = isEnabled && slotIcon != null;
            button.interactable = shouldBeInteractable;
        }

        // Disabled overlay
        if (disabledOverlay != null)
        {
            disabledOverlay.SetActive(!isEnabled && slotIcon != null);
        }
    }

    private void Start()
    {
        // Auto-find references if not assigned
        if (iconImage == null)
        {
            Transform iconTransform = transform.Find("Icon");
            if (iconTransform != null)
            {
                iconImage = iconTransform.GetComponent<Image>();
            }
        }

        if (hotKeyText == null)
        {
            Transform hotKeyTransform = transform.Find("HotKey");
            if (hotKeyTransform != null)
            {
                hotKeyText = hotKeyTransform.GetComponent<TextMeshProUGUI>();
            }
        }

        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (disabledOverlay == null)
        {
            Transform overlayTransform = transform.Find("DisabledOverlay");
            if (overlayTransform != null)
            {
                disabledOverlay = overlayTransform.gameObject;
            }
        }

        // IMPORTANT: Clear any default sprite from prefab
        // This ensures slots start empty
        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.enabled = false;
            iconImage.color = new Color(1, 1, 1, 0);
        }

        if (hotKeyText != null)
        {
            hotKeyText.text = "";
            hotKeyText.enabled = false;
        }
    }

    private void OnSlotClicked()
    {
        // Button.onClick tarafından çağrılır
        if (onClickCallback != null)
        {
            onClickCallback.Invoke();
        }
    }

    /// <summary>
    /// IPointerClickHandler - Button yoksa yedek olarak kullanılır
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        // Button varsa OnSlotClicked zaten çağrılacak, tekrar çağırma
        // Sadece Button component yoksa manuel çağır
        if (button == null && onClickCallback != null)
        {
            onClickCallback.Invoke();
        }
    }

    /// <summary>
    /// IPointerEnterHandler - Mouse üzerine gelince
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        // Hover efekti eklenebilir
    }

    /// <summary>
    /// IPointerExitHandler - Mouse ayrılınca
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        // Exit efekti eklenebilir
    }
    
}
