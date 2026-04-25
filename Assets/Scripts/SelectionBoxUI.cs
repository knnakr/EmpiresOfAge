using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Box Selection için UI görselini yönetir
/// Canvas üzerinde bir Image olarak kullanılır
/// </summary>
[RequireComponent(typeof(Image))]
public class SelectionBoxUI : MonoBehaviour
{
    [Header("Appearance")]
    [SerializeField] private Color boxColor = new Color(0.2f, 0.8f, 0.2f, 0.3f);
    [SerializeField] private Color borderColor = new Color(0.2f, 0.8f, 0.2f, 0.8f);
    [SerializeField] private float borderWidth = 2f;

    private Image boxImage;
    private RectTransform rectTransform;

    private void Awake()
    {
        boxImage = GetComponent<Image>();
        rectTransform = GetComponent<RectTransform>();

        // Box görselini ayarla
        SetupBoxVisual();

        // Başlangıçta gizle
        gameObject.SetActive(false);
    }

    private void SetupBoxVisual()
    {
        if (boxImage != null)
        {
            boxImage.color = boxColor;
            
            // Border için Outline ekle
            Outline outline = GetComponent<Outline>();
            if (outline == null)
            {
                outline = gameObject.AddComponent<Outline>();
            }
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(borderWidth, borderWidth);
        }
    }

    /// <summary>
    /// Box'ı belirtilen pozisyon ve boyutta göster
    /// </summary>
    public void ShowBox(Vector2 startPos, Vector2 endPos)
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        Vector2 center = (startPos + endPos) / 2f;
        Vector2 size = new Vector2(
            Mathf.Abs(endPos.x - startPos.x),
            Mathf.Abs(endPos.y - startPos.y)
        );

        rectTransform.position = center;
        rectTransform.sizeDelta = size;
    }

    /// <summary>
    /// Box'ı gizle
    /// </summary>
    public void HideBox()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Box rengini değiştir
    /// </summary>
    public void SetColors(Color fill, Color border)
    {
        boxColor = fill;
        borderColor = border;
        
        if (boxImage != null)
        {
            boxImage.color = boxColor;
        }

        Outline outline = GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = borderColor;
        }
    }
}

