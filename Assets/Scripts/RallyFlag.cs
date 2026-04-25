using UnityEngine;

/// <summary>
/// Rally Point bayrağı - Basit bir görsel marker
/// Kameraya dönük (billboard) olabilir
/// </summary>
public class RallyFlag : MonoBehaviour
{
    [Header("Billboard Settings")]
    [Tooltip("Kameraya dönük olsun mu?")]
    [SerializeField] private bool billboardToCamera = true;
    
    [Tooltip("Yukarı aşağı hareket etsin mi? (animasyon)")]
    [SerializeField] private bool bobUpDown = true;
    
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float bobHeight = 0.2f;

    private Camera mainCamera;
    private Vector3 startPosition;
    private float bobTimer = 0f;

    private void Start()
    {
        mainCamera = Camera.main;
        startPosition = transform.position;
    }

    private void Update()
    {
        // Billboard - kameraya dön
        if (billboardToCamera && mainCamera != null)
        {
            transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward,
                           mainCamera.transform.rotation * Vector3.up);
        }

        // Yukarı aşağı hareket animasyonu
        if (bobUpDown)
        {
            bobTimer += Time.deltaTime * bobSpeed;
            float yOffset = Mathf.Sin(bobTimer) * bobHeight;
            transform.position = startPosition + Vector3.up * yOffset;
        }
    }

    /// <summary>
    /// Bayrağın pozisyonunu günceller
    /// </summary>
    public void SetPosition(Vector3 position)
    {
        startPosition = position;
        transform.position = position;
    }
}

