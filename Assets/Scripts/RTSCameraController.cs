using UnityEngine;

/// <summary>
/// Age of Empires tarzı RTS oyunları için profesyonel kamera kontrol scripti
/// Unity Input Manager kullanır (evrensel uyumluluk)
/// WASD/Ok tuşları, Edge Scrolling ve Zoom özellikleri içerir
/// </summary>
public class RTSCameraController : MonoBehaviour
{
    [Header("Hareket Ayarları")]
    [Tooltip("Kameranın hareket hızı")]
    [SerializeField] private float movementSpeed = 30f;
    
    [Tooltip("Hareket pürüzsüzlüğü (düşük değer = daha yavaş/yumuşak)")]
    [SerializeField] private float movementSmoothness = 0.1f;

    [Header("Kenar Kaydırma Ayarları")]
    [Tooltip("Kenar kaydırma özelliğini aktif/pasif yapar")]
    [SerializeField] private bool enableEdgeScrolling = true;
    
    [Tooltip("Ekran kenarından kaç piksel uzaklıkta tetiklenir (örn: 5 = en kenarda)")]
    [SerializeField] private int edgeScrollingPixels = 5;
    
    [Tooltip("Kenar kaydırma hızı")]
    [SerializeField] private float edgeScrollingSpeed = 25f;

    [Header("Yakınlaştırma Ayarları")]
    [Tooltip("Mouse scroll zoom hızı")]
    [SerializeField] private float zoomSpeed = 500f;
    
    [Tooltip("Zoom pürüzsüzlüğü")]
    [SerializeField] private float zoomSmoothness = 0.1f;
    
    [Tooltip("Minimum yükseklik (en yakın zoom)")]
    [SerializeField] private float minZoomHeight = 10f;
    
    [Tooltip("Maximum yükseklik (en uzak zoom)")]
    [SerializeField] private float maxZoomHeight = 80f;
    
    [Tooltip("Zoom sırasında Z ekseni kayması (açılı zoom için)")]
    [SerializeField] private float zoomAngleOffset = 0.5f;

    [Header("Sınırlar")]
    [Tooltip("Minimum X koordinatı")]
    [SerializeField] private float minX = -100f;
    
    [Tooltip("Maximum X koordinatı")]
    [SerializeField] private float maxX = 100f;
    
    [Tooltip("Minimum Z koordinatı")]
    [SerializeField] private float minZ = -100f;
    
    [Tooltip("Maximum Z koordinatı")]
    [SerializeField] private float maxZ = 100f;

    // Private değişkenler
    private Vector3 targetPosition;
    private Vector3 movementInput;
    private float targetZoomHeight;

    /// <summary>
    /// Başlangıç ayarları
    /// </summary>
    private void Start()
    {
        // Başlangıç pozisyonunu hedef pozisyon olarak ayarla
        targetPosition = transform.position;
        targetZoomHeight = transform.position.y;
        
        // Zoom sınırları kontrol et
        if (targetZoomHeight < minZoomHeight)
            targetZoomHeight = minZoomHeight;
        else if (targetZoomHeight > maxZoomHeight)
            targetZoomHeight = maxZoomHeight;
    }

    /// <summary>
    /// Her frame'de çalışır
    /// </summary>
    private void Update()
    {
        HandleKeyboardInput();
        
        if (enableEdgeScrolling)
            HandleEdgeScrolling();
        
        HandleZoom();
    }

    /// <summary>
    /// Fizik güncellemelerinden sonra çalışır - smooth hareket için ideal
    /// </summary>
    private void LateUpdate()
    {
        ApplySmoothMovement();
    }

    /// <summary>
    /// WASD ve Ok tuşlarından gelen girdiyi işler (Input Manager)
    /// </summary>
    private void HandleKeyboardInput()
    {
        movementInput = Vector3.zero;
        bool isMoving = false;

        // Yatay hareket (WASD veya Ok tuşları)
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
        {
            movementInput += Vector3.forward;
            isMoving = true;
        }
        
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
        {
            movementInput += Vector3.back;
            isMoving = true;
        }
        
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
        {
            movementInput += Vector3.left;
            isMoving = true;
        }
        
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
        {
            movementInput += Vector3.right;
            isMoving = true;
        }

        // Normalize ile diagonal hareketin daha hızlı olmasını engelle
        if (movementInput.magnitude > 0)
        {
            movementInput.Normalize();
            targetPosition += movementInput * movementSpeed * Time.deltaTime;
        }
    }

    /// <summary>
    /// Mouse ekran kenarına geldiğinde kamerayı hareket ettirir (Input Manager)
    /// Sadece ekranın tam kenarına (belirlenen piksel içinde) gidildiğinde çalışır
    /// </summary>
    private void HandleEdgeScrolling()
    {
        Vector3 edgeMovement = Vector3.zero;
        Vector3 mousePosition = Input.mousePosition;

        // Piksel bazlı kenar kontrolü - sadece tam kenarda tetiklenir
        bool isAtEdge = false;

        // Sol kenar - fare 0'dan edgeScrollingPixels'e kadar
        if (mousePosition.x <= edgeScrollingPixels)
        {
            edgeMovement += Vector3.left;
            isAtEdge = true;
        }
        
        // Sağ kenar - fare ekran genişliği - edgeScrollingPixels'ten büyükse
        if (mousePosition.x >= Screen.width - edgeScrollingPixels)
        {
            edgeMovement += Vector3.right;
            isAtEdge = true;
        }
        
        // Alt kenar - fare 0'dan edgeScrollingPixels'e kadar
        if (mousePosition.y <= edgeScrollingPixels)
        {
            edgeMovement += Vector3.back;
            isAtEdge = true;
        }
        
        // Üst kenar - fare ekran yüksekliği - edgeScrollingPixels'ten büyükse
        if (mousePosition.y >= Screen.height - edgeScrollingPixels)
        {
            edgeMovement += Vector3.forward;
            isAtEdge = true;
        }

        // Kenar hareketini uygula
        if (edgeMovement.magnitude > 0)
        {
            edgeMovement.Normalize();
            targetPosition += edgeMovement * edgeScrollingSpeed * Time.deltaTime;
        }
    }

    /// <summary>
    /// Mouse scroll ile zoom işlemini yapar (Input Manager)
    /// </summary>
    private void HandleZoom()
    {
        // Scroll wheel değerini oku
        float scrollInput = Input.GetAxis("Mouse ScrollWheel");

        if (Mathf.Abs(scrollInput) > 0.01f)
        {
            // Zoom değişimini hesapla
            float zoomChange = -scrollInput * zoomSpeed * Time.deltaTime;
            targetZoomHeight += zoomChange;

            // Zoom sınırları içinde tut
            targetZoomHeight = Mathf.Clamp(targetZoomHeight, minZoomHeight, maxZoomHeight);
        }
    }

    /// <summary>
    /// Tüm hareketleri yumuşak bir şekilde uygular (Lerp kullanarak)
    /// </summary>
    private void ApplySmoothMovement()
    {
        // Hedef pozisyonu sınırlar içinde tut
        targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
        targetPosition.z = Mathf.Clamp(targetPosition.z, minZ, maxZ);

        // Zoom için yeni pozisyon hesapla (Y ve Z offset ile açılı zoom)
        Vector3 finalPosition = targetPosition;
        finalPosition.y = targetZoomHeight;
        
        // Zoom seviyesine göre Z offset ekle (uzaklaştıkça geriye git)
        float zoomProgress = (targetZoomHeight - minZoomHeight) / (maxZoomHeight - minZoomHeight);
        finalPosition.z = targetPosition.z - (zoomProgress * zoomAngleOffset * (maxZoomHeight - minZoomHeight));

        // Smooth hareket uygula
        transform.position = Vector3.Lerp(
            transform.position, 
            finalPosition, 
            movementSmoothness
        );
    }

    /// <summary>
    /// Kamerayı belirli bir pozisyona taşır (dışarıdan çağrılabilir)
    /// </summary>
    /// <param name="position">Hedef pozisyon</param>
    public void SetCameraPosition(Vector3 position)
    {
        targetPosition = position;
        targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
        targetPosition.z = Mathf.Clamp(targetPosition.z, minZ, maxZ);
    }

    /// <summary>
    /// Kamera zoom seviyesini ayarlar (dışarıdan çağrılabilir)
    /// </summary>
    /// <param name="height">Hedef yükseklik</param>
    public void SetZoomHeight(float height)
    {
        targetZoomHeight = Mathf.Clamp(height, minZoomHeight, maxZoomHeight);
    }

    /// <summary>
    /// Edge scrolling'i runtime'da açıp kapatır
    /// </summary>
    /// <param name="enabled">Aktif/Pasif</param>
    public void SetEdgeScrolling(bool enabled)
    {
        enableEdgeScrolling = enabled;
    }

    /// <summary>
    /// Harita sınırlarını runtime'da ayarlar
    /// </summary>
    public void SetBounds(float xMin, float xMax, float zMin, float zMax)
    {
        minX = xMin;
        maxX = xMax;
        minZ = zMin;
        maxZ = zMax;
    }

    // Gizmos ile sınırları Editor'da görselleştirir
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        
        // Zemin seviyesinde sınır çizgilerini çiz
        float groundLevel = 0f;
        
        // Alt kenar
        Gizmos.DrawLine(
            new Vector3(minX, groundLevel, minZ),
            new Vector3(maxX, groundLevel, minZ)
        );
        
        // Üst kenar
        Gizmos.DrawLine(
            new Vector3(minX, groundLevel, maxZ),
            new Vector3(maxX, groundLevel, maxZ)
        );
        
        // Sol kenar
        Gizmos.DrawLine(
            new Vector3(minX, groundLevel, minZ),
            new Vector3(minX, groundLevel, maxZ)
        );
        
        // Sağ kenar
        Gizmos.DrawLine(
            new Vector3(maxX, groundLevel, minZ),
            new Vector3(maxX, groundLevel, maxZ)
        );
    }
}

