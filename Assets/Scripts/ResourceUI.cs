using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Displays player's resources in the UI (Wood, Food, Gold, Population)
/// Place this on a panel in the top or bottom corner
/// </summary>
public class ResourceUI : MonoBehaviour
{
    [Header("Resource Text References")]
    [SerializeField] private TextMeshProUGUI woodText;
    [SerializeField] private TextMeshProUGUI foodText;
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private TextMeshProUGUI populationText;

    [Header("Optional Icons")]
    [SerializeField] private Image woodIcon;
    [SerializeField] private Image foodIcon;
    [SerializeField] private Image goldIcon;
    [SerializeField] private Image populationIcon;

    [Header("Population Colors")]
    [SerializeField] private Color normalPopColor = Color.white;
    [SerializeField] private Color warningPopColor = Color.yellow;
    [SerializeField] private Color fullPopColor = Color.red;

    private bool isPopulationSubscribed = false;
    private bool isResourceSubscribed = false;

    private void Awake()
    {
        // Eğer populationText atanmamışsa, otomatik bul
        if (populationText == null)
        {
            // Önce child'larda "Population" içeren text ara
            var allTexts = GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var text in allTexts)
            {
                if (text.gameObject.name.ToLower().Contains("population") || 
                    text.text.ToLower().Contains("population"))
                {
                    populationText = text;
                    Debug.Log($"✅ PopulationText otomatik bulundu: {text.gameObject.name}");
                    break;
                }
            }
            
            if (populationText == null)
            {
                Debug.LogWarning("⚠️ PopulationText bulunamadı! Inspector'dan atayın veya 'Population' içeren bir Text oluşturun.");
            }
        }
    }

    private void Start()
    {
        SubscribeToManagers();
    }

    private void Update()
    {
        // Geç bağlanma - Manager'lar Start'tan sonra hazır olabilir
        if (!isResourceSubscribed || !isPopulationSubscribed)
        {
            SubscribeToManagers();
        }

        // Her frame population'ı güncelle
        if (PopulationManager.Instance != null)
        {
            if (populationText != null)
            {
                int current = PopulationManager.Instance.CurrentPopulation;
                int capacity = PopulationManager.Instance.PopulationCapacity;
                populationText.text = $"Population: {current}/{capacity}";
            }
        }
    }

    private void SubscribeToManagers()
    {
        // Subscribe to resource changes
        if (!isResourceSubscribed && ResourceManager.Instance != null)
        {
            ResourceManager.Instance.OnResourceChanged += OnResourceChanged;
            UpdateAllResources();
            isResourceSubscribed = true;
        }

        // Subscribe to population changes
        if (!isPopulationSubscribed && PopulationManager.Instance != null)
        {
            PopulationManager.Instance.OnPopulationChanged += OnPopulationChanged;
            UpdatePopulationDisplay(PopulationManager.Instance.CurrentPopulation, PopulationManager.Instance.PopulationCapacity);
            isPopulationSubscribed = true;
        }
    }

    private void OnDestroy()
    {
        // Unsubscribe from events
        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.OnResourceChanged -= OnResourceChanged;
        }

        if (PopulationManager.Instance != null)
        {
            PopulationManager.Instance.OnPopulationChanged -= OnPopulationChanged;
        }
    }

    private void OnResourceChanged(ResourceType type, int amount)
    {
        switch (type)
        {
            case ResourceType.Wood:
                UpdateWoodDisplay(amount);
                break;
            case ResourceType.Food:
                UpdateFoodDisplay(amount);
                break;
            case ResourceType.Gold:
                UpdateGoldDisplay(amount);
                break;
        }
    }

    private void UpdateAllResources()
    {
        if (ResourceManager.Instance == null) return;

        UpdateWoodDisplay(ResourceManager.Instance.Wood);
        UpdateFoodDisplay(ResourceManager.Instance.Food);
        UpdateGoldDisplay(ResourceManager.Instance.Gold);
    }

    private void UpdateWoodDisplay(int amount)
    {
        if (woodText != null)
        {
            woodText.text = $"Wood: {amount}";
        }
    }

    private void UpdateFoodDisplay(int amount)
    {
        if (foodText != null)
        {
            foodText.text = $"Food: {amount}";
        }
    }

    private void UpdateGoldDisplay(int amount)
    {
        if (goldText != null)
        {
            goldText.text = $"Gold: {amount}";
        }
    }

    private void OnPopulationChanged(int current, int capacity)
    {
        Debug.Log($"📊 UI Event alındı: Population {current}/{capacity}");
        UpdatePopulationDisplay(current, capacity);
    }

    private void UpdatePopulationDisplay(int current, int capacity)
    {
        if (populationText == null)
        {
            return;
        }

        populationText.text = $"Population: {current}/{capacity}";

        // Renk ayarla
        if (capacity > 0)
        {
            float ratio = (float)current / capacity;

            if (current >= capacity)
            {
                populationText.color = fullPopColor; // Tam dolu - kırmızı
            }
            else if (ratio >= 0.8f)
            {
                populationText.color = warningPopColor; // Uyarı - sarı
            }
            else
            {
                populationText.color = normalPopColor; // Normal - beyaz
            }
        }
    }

    // Optional: Flash effect when resources change
    public void FlashResource(ResourceType type)
    {
        // TODO: Add visual feedback when resources change
    }
}

