using UnityEngine;
using UnityEngine.AI;
using Photon.Pun;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(PhotonView))]
public class UnitMovement : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float stoppingDistance = 0.1f;
    
    [Header("Age of Empires Style Movement")]
    [Tooltip("Instant rotation like AoE units")]
    [SerializeField] private bool instantRotation = true;
    [Tooltip("No acceleration - constant speed")]
    [SerializeField] private bool noAcceleration = true;

    [Header("Visual Feedback")]
    [SerializeField] private GameObject selectionCircle;
    [SerializeField] private Vector3 selectionCircleOffset = new Vector3(0, 0.05f, 0);
    [SerializeField] private Color moveTargetColor = Color.green;

    [Header("Network Smoothing")]
    [Tooltip("Diğer oyuncuların birimlerinin hareket yumuşatma hızı")]
    [SerializeField] private float networkSmoothingSpeed = 10f;
    [Tooltip("Teleport eşiği - bu mesafeden fazla fark varsa teleport")]
    [SerializeField] private float teleportThreshold = 5f;

    private NavMeshAgent navAgent;
    private Vector3 targetPosition;
    private bool isMoving = false;
    
    // Network sync variables
    private Vector3 networkPosition;
    private Quaternion networkRotation;
    private bool isNetworkControlled = false;

    public bool IsMoving => isMoving;
    public Vector3 TargetPosition => targetPosition;

    private void Awake()
    {
        navAgent = GetComponent<NavMeshAgent>();
        
        if (navAgent != null)
        {
            ConfigureNavMeshAgent();
        }
        else
        {
            Debug.LogError($"NavMeshAgent not found on {gameObject.name}!");
        }

        // Setup selection circle position
        SetupSelectionCircle();
        
        // Network için başlangıç değerleri
        networkPosition = transform.position;
        networkRotation = transform.rotation;
    }

    private void Start()
    {
        // Sahip değilsek NavMeshAgent'ı devre dışı bırak (network kontrolü için)
        if (photonView != null && !photonView.IsMine)
        {
            isNetworkControlled = true;
            if (navAgent != null)
            {
                navAgent.enabled = false;
            }
        }
    }

    private void ConfigureNavMeshAgent()
    {
        // Basic settings
        navAgent.speed = moveSpeed;
        navAgent.stoppingDistance = stoppingDistance;

        // Age of Empires style movement
        if (instantRotation)
        {
            // Very fast rotation - almost instant (like AoE)
            navAgent.angularSpeed = 999999f;
        }

        if (noAcceleration)
        {
            // No acceleration - instant max speed (like AoE)
            navAgent.acceleration = 999999f;
        }

        // Additional AoE-style settings
        navAgent.autoBraking = true;  // Stop immediately when reaching destination
        navAgent.updateRotation = true;  // Let NavMesh handle rotation
        navAgent.updateUpAxis = true;
    }

    private void SetupSelectionCircle()
    {
        if (selectionCircle != null)
        {
            // Make selection circle a child of this unit if it isn't already
            if (selectionCircle.transform.parent != transform)
            {
                selectionCircle.transform.SetParent(transform);
            }

            // Position it at the unit's feet
            selectionCircle.transform.localPosition = selectionCircleOffset;
            selectionCircle.transform.localRotation = Quaternion.identity;
            
            // Initially hide it
            selectionCircle.SetActive(false);
        }
    }

    private void Update()
    {
        // Network kontrolü altındaysak (sahip değilsek) LERP ile pozisyonu güncelle
        if (isNetworkControlled)
        {
            UpdateNetworkPosition();
            UpdateSelectionCirclePosition();
            return;
        }
        
        // Sahipsek normal NavMeshAgent kontrolü
        if (isMoving && navAgent != null)
        {
            // Check if we've reached the destination
            if (!navAgent.pathPending && navAgent.remainingDistance <= navAgent.stoppingDistance)
            {
                if (!navAgent.hasPath || navAgent.velocity.sqrMagnitude == 0f)
                {
                    StopMoving();
                }
            }
        }

        // Keep selection circle at correct position
        UpdateSelectionCirclePosition();
    }

    /// <summary>
    /// Network pozisyonunu LERP ile yumuşak güncelle
    /// Diğer oyuncuların ekranında ışınlanma yerine akıcı hareket
    /// </summary>
    private void UpdateNetworkPosition()
    {
        float distance = Vector3.Distance(transform.position, networkPosition);
        
        // Çok uzaksa teleport (lag kompanzasyonu)
        if (distance > teleportThreshold)
        {
            transform.position = networkPosition;
            transform.rotation = networkRotation;
        }
        else
        {
            // Yumuşak hareket (LERP)
            transform.position = Vector3.Lerp(
                transform.position, 
                networkPosition, 
                Time.deltaTime * networkSmoothingSpeed
            );
            
            // Yumuşak dönüş
            transform.rotation = Quaternion.Slerp(
                transform.rotation, 
                networkRotation, 
                Time.deltaTime * networkSmoothingSpeed
            );
        }
        
        // İsMoving durumunu mesafeye göre güncelle
        isMoving = distance > 0.1f;
    }

    private void UpdateSelectionCirclePosition()
    {
        if (selectionCircle != null && selectionCircle.activeSelf)
        {
            // Ensure it stays at the correct local position
            selectionCircle.transform.localPosition = selectionCircleOffset;
            selectionCircle.transform.localRotation = Quaternion.identity;
        }
    }

    public void MoveTo(Vector3 destination)
    {
        if (navAgent == null)
        {
            Debug.LogError("NavMeshAgent is null!");
            return;
        }

        targetPosition = destination;
        navAgent.SetDestination(destination);
        isMoving = true;

        Debug.Log($"{gameObject.name} moving to {destination}");
    }

    public void StopMoving()
    {
        if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
        {
            navAgent.ResetPath();
        }
        isMoving = false;
        Debug.Log($"{gameObject.name} stopped moving");
    }

    public void SetSpeed(float speed)
    {
        moveSpeed = speed;
        if (navAgent != null)
        {
            navAgent.speed = speed;
        }
    }

    public void SetInstantRotation(bool instant)
    {
        instantRotation = instant;
        if (navAgent != null)
        {
            navAgent.angularSpeed = instant ? 999999f : 120f;
        }
    }

    public void SetNoAcceleration(bool noAccel)
    {
        noAcceleration = noAccel;
        if (navAgent != null)
        {
            navAgent.acceleration = noAccel ? 999999f : 8f;
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectionCircle != null)
        {
            selectionCircle.SetActive(selected);
        }
    }

    private void OnDrawGizmos()
    {
        if (isMoving && Application.isPlaying)
        {
            // Draw line to target
            Gizmos.color = moveTargetColor;
            Gizmos.DrawLine(transform.position, targetPosition);
            Gizmos.DrawWireSphere(targetPosition, 0.5f);
        }
    }

    #region Photon Network Sync

    /// <summary>
    /// IPunObservable - Pozisyon ve rotasyonu senkronize et
    /// </summary>
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Sahip (Owner) verileri gönderir
            stream.SendNext(transform.position);
            stream.SendNext(transform.rotation);
            stream.SendNext(isMoving);
            stream.SendNext(targetPosition);
        }
        else
        {
            // Diğer oyuncular verileri alır
            networkPosition = (Vector3)stream.ReceiveNext();
            networkRotation = (Quaternion)stream.ReceiveNext();
            isMoving = (bool)stream.ReceiveNext();
            targetPosition = (Vector3)stream.ReceiveNext();
            
            // Lag kompanzasyonu - geçen süreye göre pozisyonu tahmin et
            float lag = Mathf.Abs((float)(PhotonNetwork.Time - info.SentServerTime));
            if (isMoving && lag > 0)
            {
                // Hareket yönünde lag süresince ilerleme tahmini
                Vector3 direction = (targetPosition - networkPosition).normalized;
                networkPosition += direction * moveSpeed * lag;
            }
        }
    }

    /// <summary>
    /// RPC - Hareket komutunu tüm client'lara gönder
    /// </summary>
    [PunRPC]
    public void RPC_MoveTo(Vector3 destination)
    {
        targetPosition = destination;
        
        if (photonView.IsMine && navAgent != null)
        {
            navAgent.SetDestination(destination);
            isMoving = true;
        }
    }

    /// <summary>
    /// RPC - Hareketi durdur
    /// </summary>
    [PunRPC]
    public void RPC_StopMoving()
    {
        if (photonView.IsMine && navAgent != null)
        {
            navAgent.ResetPath();
        }
        isMoving = false;
    }

    /// <summary>
    /// Ağ üzerinden hareket komutu gönder
    /// </summary>
    public void NetworkMoveTo(Vector3 destination)
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_MoveTo", RpcTarget.All, destination);
        }
    }

    /// <summary>
    /// Ağ üzerinden dur komutu gönder
    /// </summary>
    public void NetworkStopMoving()
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_StopMoving", RpcTarget.All);
        }
    }

    #endregion
}

