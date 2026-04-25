using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Production Queue Slot - Tek bir kuyruk slotu
/// Kalan süreyi saniye olarak icon üstünde gösterir
/// </summary>
public class ProductionQueueSlot : MonoBehaviour, IPointerClickHandler
{
    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI timerText; // Kalan süre text'i
    [SerializeField] private Image backgroundImage;

    [Header("Colors")]
    [SerializeField] private Color emptyColor = new Color(0.15f, 0.15f, 0.15f, 0.5f);
    [SerializeField] private Color filledColor = new Color(0.2f, 0.2f, 0.2f, 0.9f);
    [SerializeField] private Color timerTextColor = Color.white;

    private int slotIndex;
    private bool isEmpty = true;
    private System.Action onCancelCallback;

    public void Initialize(int index)
    {
        slotIndex = index;

        // Auto-find references
        if (iconImage == null)
        {
            Transform iconTransform = transform.Find("Icon");
            if (iconTransform != null)
            {
                iconImage = iconTransform.GetComponent<Image>();
            }
        }

        if (timerText == null)
        {
            Transform timerTransform = transform.Find("TimerText");
            if (timerTransform != null)
            {
                timerText = timerTransform.GetComponent<TextMeshProUGUI>();
            }
        }

        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }

        SetEmpty();
    }

    /// <summary>
    /// Slot'u boş olarak ayarla
    /// </summary>
    public void SetEmpty()
    {
        isEmpty = true;
        onCancelCallback = null;

        if (iconImage != null)
        {
            iconImage.enabled = false;
            iconImage.sprite = null;
        }

        if (timerText != null)
        {
            timerText.enabled = false;
            timerText.text = "";
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = emptyColor;
        }
    }

    /// <summary>
    /// Slot ikonunu ayarla
    /// </summary>
    public void SetIcon(Sprite icon)
    {
        isEmpty = icon == null;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
            iconImage.preserveAspect = true;
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = icon != null ? filledColor : emptyColor;
        }

        // Timer text'i gizle (SetRemainingTime ile gösterilecek)
        if (timerText != null)
        {
            timerText.enabled = false;
        }
    }

    /// <summary>
    /// Kalan süreyi saniye olarak göster (sadece aktif üretim için)
    /// </summary>
    public void SetRemainingTime(float remainingSeconds)
    {
        if (timerText != null)
        {
            if (remainingSeconds > 0)
            {
                // Saniye olarak göster (örn: "5", "12")
                timerText.text = Mathf.CeilToInt(remainingSeconds).ToString();
                timerText.color = timerTextColor;
                timerText.enabled = true;
            }
            else
            {
                timerText.enabled = false;
            }
        }
    }

    /// <summary>
    /// Timer'ı gizle (bekleyen slotlar için)
    /// </summary>
    public void HideTimer()
    {
        if (timerText != null)
        {
            timerText.enabled = false;
        }
    }

    /// <summary>
    /// İptal callback'i ayarla
    /// </summary>
    public void SetCancelCallback(System.Action callback)
    {
        onCancelCallback = callback;
    }

    /// <summary>
    /// Sağ tık ile iptal
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (!isEmpty && onCancelCallback != null)
            {
                onCancelCallback.Invoke();
            }
        }
    }
}

