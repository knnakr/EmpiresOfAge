using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bina inşaat ilerleme çubuğu - World Space Canvas
/// Her zaman kameraya dönük (Billboard)
/// </summary>
public class ConstructionProgressBar : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image fillImage;
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform fillRectTransform;

    [Header("Settings")]
    [SerializeField] private Color backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);
    [SerializeField] private Color fillColor = new Color(0.2f, 0.8f, 0.2f, 1f);
    [SerializeField] private Color almostDoneColor = new Color(0.2f, 1f, 0.2f, 1f);
    
    [Header("Position Settings")]
    [Tooltip("Progress bar'ın binanın üstünden ne kadar yüksekte olacağı")]
    [SerializeField] public float heightOffset = 0.5f;

    private Building targetBuilding;
    private Camera mainCamera;

    public void Initialize(Building building)
    {
        targetBuilding = building;
        mainCamera = Camera.main;
        
        // Pozisyonu binanın bounds'una göre ayarla
        AdjustPositionToBounds();

        // Başlangıçta progress 0 olmalı - genişliği 0 yap
        if (fillRectTransform != null)
        {
            // anchorMax.x = 0 yaparak genişliği 0 yap
            fillRectTransform.anchorMax = new Vector2(0f, fillRectTransform.anchorMax.y);
            Debug.Log("📊 Fill genişliği 0'a ayarlandı (anchor tabanlı)");
        }

        // Event'e abone ol
        if (targetBuilding != null)
        {
            targetBuilding.OnConstructionProgressChanged += UpdateProgress;
            // Mevcut progress'i güncelle (genelde 0 olacak)
            UpdateProgress(targetBuilding.ConstructionProgress);
            Debug.Log($"📊 Initialize: Progress = {targetBuilding.ConstructionProgress}%");
        }
    }
    
    /// <summary>
    /// Progress bar pozisyonunu ve boyutunu binanın bounds'una göre ayarlar
    /// </summary>
    private void AdjustPositionToBounds()
    {
        if (transform.parent == null) return;
        
        Transform parentTransform = transform.parent;
        Bounds buildingBounds = new Bounds(parentTransform.position, Vector3.zero);
        bool foundBounds = false;
        
        // Önce Renderer'lardan bounds hesapla
        Renderer[] renderers = parentTransform.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            foreach (Renderer r in renderers)
            {
                // Progress bar'ın kendi renderer'ını atla
                if (r.transform.IsChildOf(transform)) continue;
                buildingBounds.Encapsulate(r.bounds);
            }
            foundBounds = true;
        }
        
        // Renderer yoksa Collider'lardan dene
        if (!foundBounds)
        {
            Collider[] colliders = parentTransform.GetComponentsInChildren<Collider>();
            if (colliders.Length > 0)
            {
                foreach (Collider c in colliders)
                {
                    buildingBounds.Encapsulate(c.bounds);
                }
                foundBounds = true;
            }
        }
        
        // Bounds bulunduysa pozisyonu ve boyutu ayarla
        if (foundBounds)
        {
            // World space'te en üst nokta + offset
            float targetY = buildingBounds.max.y + heightOffset;
            
            // World position olarak ayarla
            Vector3 worldPos = new Vector3(parentTransform.position.x, targetY, parentTransform.position.z);
            transform.position = worldPos;
            
            // Binanın genişliğine göre scale ve boyut ayarla
            AdjustScaleToBuilding(buildingBounds);
            
            Debug.Log($"📊 Progress bar ayarlandı - Y: {targetY:F2}, Bina genişliği: {buildingBounds.size.x:F2}");
        }
        else
        {
            // Varsayılan değerler
            transform.localPosition = new Vector3(0, 4f + heightOffset, 0);
            SetDefaultScale();
            Debug.LogWarning("📊 Bounds bulunamadı, varsayılan değerler kullanılıyor");
        }
    }
    
    /// <summary>
    /// Progress bar boyutunu binanın genişliğine göre ayarlar
    /// Parent'ın scale'ını hesaba katarak doğru boyutta görünmesini sağlar
    /// </summary>
    private void AdjustScaleToBuilding(Bounds buildingBounds)
    {
        RectTransform canvasRect = GetComponent<RectTransform>();
        if (canvasRect == null) return;
        
        // Binanın genişliğini al (X veya Z'den büyük olanı)
        float buildingWidth = Mathf.Max(buildingBounds.size.x, buildingBounds.size.z);
        
        // Progress bar için sabit bir UI boyutu kullan
        float canvasWidthPixels = 200f;
        float canvasHeightPixels = 20f;
        
        // Bina genişliğine göre uygun scale
        float targetScale;
        
        if (buildingWidth <= 5f)
        {
            // Orta binalar (2-5m arası)
            targetScale = 0.01f;
        }
        else if (buildingWidth <= 10f)
        {
            // Büyük binalar (5-10m arası)
            targetScale = 0.015f;
        }
        else
        {
            // Çok büyük binalar (10m üstü)
            targetScale = 0.015f;
        }
        
        // Parent'ın world scale'ını al ve ters uygula
        // Bu sayede parent 100x100x100 olsa bile progress bar normal boyutta kalır
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        float maxParentScale = Mathf.Max(parentScale.x, Mathf.Max(parentScale.y, parentScale.z));
        float inverseScale = 1f / maxParentScale;
        
        float finalScale = targetScale * inverseScale;
        
        canvasRect.sizeDelta = new Vector2(canvasWidthPixels, canvasHeightPixels);
        canvasRect.localScale = new Vector3(finalScale, finalScale, finalScale);
        
        Debug.Log($"📊 Scale ayarlandı - Bina: {buildingWidth:F2}m, ParentScale: {maxParentScale:F2}, TargetScale: {targetScale:F4}, FinalScale: {finalScale:F6}, Pos: {transform.position}");
    }
    
    /// <summary>
    /// Varsayılan scale değerlerini ayarlar
    /// Parent'ın scale'ını hesaba katarak doğru boyutta görünmesini sağlar
    /// </summary>
    private void SetDefaultScale()
    {
        RectTransform canvasRect = GetComponent<RectTransform>();
        if (canvasRect == null) return;
        
        float targetScale = 0.015f;
        
        // Parent'ın world scale'ını al ve ters uygula
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        float maxParentScale = Mathf.Max(parentScale.x, Mathf.Max(parentScale.y, parentScale.z));
        float inverseScale = 1f / maxParentScale;
        
        float finalScale = targetScale * inverseScale;
        
        canvasRect.sizeDelta = new Vector2(200f, 20f);
        canvasRect.localScale = new Vector3(finalScale, finalScale, finalScale);
        Debug.Log($"📊 Varsayılan scale kullanıldı - ParentScale: {maxParentScale:F2}, FinalScale: {finalScale:F6}, Pos: {transform.position}");
    }

    private void OnDestroy()
    {
        // Event'ten çık
        if (targetBuilding != null)
        {
            targetBuilding.OnConstructionProgressChanged -= UpdateProgress;
        }
    }

    private void LateUpdate()
    {
        // Billboard - her zaman kameraya dönük
        if (mainCamera != null)
        {
            transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward,
                           mainCamera.transform.rotation * Vector3.up);
        }
    }

    /// <summary>
    /// Progress'i güncelle (0-100)
    /// </summary>
    public void UpdateProgress(float progress)
    {
        float normalizedProgress = Mathf.Clamp01(progress / 100f);

        if (fillRectTransform != null)
        {
            // Anchor tabanlı genişlik değişimi
            // anchorMin.x = 0 (sol kenar sabit)
            // anchorMax.x = normalizedProgress (sağ kenar progress'e göre)
            fillRectTransform.anchorMin = new Vector2(0f, 0f);
            fillRectTransform.anchorMax = new Vector2(normalizedProgress, 1f);
            fillRectTransform.offsetMin = new Vector2(2, 2);
            fillRectTransform.offsetMax = new Vector2(-2, -2);

            // Renk değişimi
            if (fillImage != null)
            {
                if (normalizedProgress >= 0.9f)
                {
                    fillImage.color = almostDoneColor;
                }
                else
                {
                    fillImage.color = fillColor;
                }
            }
            
            // Debug - her 10%'da bir log
            if (Mathf.RoundToInt(progress) % 10 == 0)
            {
                Debug.Log($"📊 Progress güncellendi: {progress:F1}% (anchorMax.x: {normalizedProgress:F2})");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ fillRectTransform null!");
        }
    }

    /// <summary>
    /// Dinamik olarak progress bar oluşturur
    /// </summary>
    public static GameObject CreateProgressBar(Transform parent, float customHeightOffset = 0.5f)
    {
        Debug.Log($"📊 Progress bar oluşturuluyor: {parent.name}");

        // Ana obje
        GameObject progressBarObj = new GameObject("ConstructionProgressBar");
        progressBarObj.transform.SetParent(parent, false);
        
        // Geçici pozisyon - Initialize'da düzeltilecek
        progressBarObj.transform.localPosition = new Vector3(0, 5f, 0);

        // Canvas
        Canvas canvas = progressBarObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        
        Camera cam = Camera.main;
        if (cam == null)
        {
            cam = Object.FindObjectOfType<Camera>();
            Debug.LogWarning("📊 Camera.main null, FindObjectOfType ile kamera bulundu");
        }
        canvas.worldCamera = cam;
        canvas.sortingOrder = 100;
        
        Debug.Log($"📊 Canvas oluşturuldu - Camera: {(cam != null ? cam.name : "NULL")}, RenderMode: {canvas.renderMode}");

        // RectTransform ayarla - Geçici değerler, Initialize'da düzeltilecek
        RectTransform canvasRect = progressBarObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(200f, 20f);
        canvasRect.localScale = new Vector3(0.003f, 0.003f, 0.003f); // Geçici küçük scale

        // Background (koyu çerçeve)
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(progressBarObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
        bgImage.raycastTarget = false;
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Fill Container (fill'in içinde olacağı alan - gri)
        GameObject fillContainerObj = new GameObject("FillContainer");
        fillContainerObj.transform.SetParent(progressBarObj.transform, false);
        Image fillContainerImage = fillContainerObj.AddComponent<Image>();
        fillContainerImage.color = new Color(0.3f, 0.3f, 0.3f, 1f); // Gri arka plan
        fillContainerImage.raycastTarget = false;
        RectTransform fillContainerRect = fillContainerObj.GetComponent<RectTransform>();
        fillContainerRect.anchorMin = new Vector2(0.02f, 0.15f);
        fillContainerRect.anchorMax = new Vector2(0.98f, 0.85f);
        fillContainerRect.offsetMin = Vector2.zero;
        fillContainerRect.offsetMax = Vector2.zero;

        // Fill (yeşil progress bar) - FillContainer'ın child'i
        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillContainerObj.transform, false);
        Image fillImage = fillObj.AddComponent<Image>();
        fillImage.color = new Color(0.2f, 0.9f, 0.2f, 1f); // Yeşil
        fillImage.type = Image.Type.Simple; // Simple type kullan!
        fillImage.raycastTarget = false;
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        
        // BAŞLANGIÇTA BOŞ - anchorMax.x = 0
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f); // ⚠️ x = 0, yani genişlik 0
        fillRect.offsetMin = new Vector2(2, 2);
        fillRect.offsetMax = new Vector2(-2, -2);
        fillRect.pivot = new Vector2(0, 0.5f); // Sol orta pivot
        
        Debug.Log($"📊 Fill oluşturuldu, başlangıç genişliği = 0 (anchorMax.x = 0)");

        // ConstructionProgressBar component ekle
        ConstructionProgressBar progressBar = progressBarObj.AddComponent<ConstructionProgressBar>();
        progressBar.backgroundImage = bgImage;
        progressBar.fillImage = fillImage;
        progressBar.fillRectTransform = fillRect;
        progressBar.canvas = canvas;
        progressBar.heightOffset = customHeightOffset; // Özel offset değeri

        Debug.Log("✅ Progress bar oluşturuldu!");

        return progressBarObj;
    }
}
