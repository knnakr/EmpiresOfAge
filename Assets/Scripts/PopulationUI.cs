using UnityEngine;
using TMPro;

/// <summary>
/// Nüfus UI göstergesi
/// Ekranın üst kısmında "Population: 5/20" şeklinde gösterir
/// </summary>
public class PopulationUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI populationText;

    [Header("Display Settings")]
    [SerializeField] private string prefix = "Population: ";
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color fullColor = Color.red;
    [SerializeField] private float warningThreshold = 0.8f; // %80 dolulukta uyarı

    private void Start()
    {
        // Event'e abone ol
        if (PopulationManager.Instance != null)
        {
            PopulationManager.Instance.OnPopulationChanged += UpdateUI;
            
            // İlk güncelleme
            UpdateUI(PopulationManager.Instance.CurrentPopulation, PopulationManager.Instance.PopulationCapacity);
        }
        else
        {
            Debug.LogWarning("PopulationUI: PopulationManager bulunamadı!");
        }
    }

    private void OnDestroy()
    {
        // Event'ten çık
        if (PopulationManager.Instance != null)
        {
            PopulationManager.Instance.OnPopulationChanged -= UpdateUI;
        }
    }

    /// <summary>
    /// UI'ı güncelle
    /// </summary>
    private void UpdateUI(int current, int capacity)
    {
        if (populationText == null) return;

        // Text'i güncelle
        populationText.text = $"{prefix}{current}/{capacity}";

        // Renk ayarla
        if (capacity > 0)
        {
            float ratio = (float)current / capacity;

            if (current >= capacity)
            {
                populationText.color = fullColor; // Tam dolu - kırmızı
            }
            else if (ratio >= warningThreshold)
            {
                populationText.color = warningColor; // Uyarı - sarı
            }
            else
            {
                populationText.color = normalColor; // Normal - beyaz
            }
        }
    }
}

