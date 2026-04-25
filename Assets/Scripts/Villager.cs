using UnityEngine;
using UnityEngine.AI;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// Villager unit - can gather resources and build structures
/// Age of Empires 3 style: Resources go directly to stockpile (no carrying)
/// Multiplayer: RPC ile kaynak toplama ve inşaat senkronizasyonu
/// </summary>
public class Villager : Unit
{
    [Header("Villager Specific")]
    [SerializeField] private float buildSpeed = 1.0f;
    [SerializeField] private float gatherDistance = 2.0f; // Distance to start gathering

    [Header("Gather Speeds (per resource type)")]
    [Tooltip("Yemek toplama hızı")]
    [SerializeField] private float foodGatherSpeed = 3.0f;
    [Tooltip("Odun kesme hızı")]
    [SerializeField] private float woodGatherSpeed = 3.0f;
    [Tooltip("Altın kazma hızı")]
    [SerializeField] private float goldGatherSpeed = 3.0f;

    [Header("Auto Resource Search")]
    [SerializeField] private float resourceSearchRadius = 15f; // Radius to search for new resources
    [SerializeField] private LayerMask resourceLayerMask; // Layer mask for selectable/resource objects

    [Header("Animation")]
    [SerializeField] private Animator animator;
    
    [Header("Random Idle Animation")]
    [Tooltip("Kaç farklı idle varyasyonu var")]
    [SerializeField] private int idleVariationCount = 2;
    [SerializeField] private float idleMinInterval = 10f;
    [SerializeField] private float idleMaxInterval = 20f;
    [SerializeField] private float idleResetDelay = 0.2f;

    // Animation Constants
    private const float MOVEMENT_THRESHOLD = 0.1f;
    
    // Random Idle System
    private float idleTimer = 0f;
    private float nextIdleTime = 0f;
    private bool isPlayingIdleVariation = false;
    
    // NavMeshAgent reference
    private NavMeshAgent navAgent;

    [Header("Gathering State")]
    private Resource targetResource;
    private ResourceType lastGatheredResourceType; // Track the type of last gathered resource
    private bool isGathering = false;
    private float gatherTimer = 0f;
    private float gatherInterval = 1f; // Gather every 1 second

    [Header("Building State")]
    private Building targetBuilding;
    private bool isBuilding = false;
    private float buildTimer = 0f;
    private float buildInterval = 1f; // Build every 1 second
    [SerializeField] private float buildDistance = 5f; // Distance to start building

    [Header("Mill/Farming State")]
    private InfiniteResourceBuilding currentResourceBuilding; // Çalıştığı sınırsız kaynak binası (Mill, Plantation vb.)
    private int assignedSlotIndex = -1; // Atandığı slot indexi
    private bool isFarming = false;
    private float farmTimer = 0f;
    private float farmInterval = 1f; // Her 1 saniyede bir kaynak topla
    // Properties
    public float GatherSpeed => GetCurrentGatherSpeed();
    public float BuildSpeed => buildSpeed;
    public bool IsGathering => isGathering;
    public bool IsBuilding => isBuilding;
    public Resource TargetResource => targetResource;
    public Building TargetBuilding => targetBuilding;
    public float FoodGatherSpeed => foodGatherSpeed;
    public float WoodGatherSpeed => woodGatherSpeed;
    public float GoldGatherSpeed => goldGatherSpeed;
    public bool IsFarming => isFarming;
    public InfiniteResourceBuilding CurrentResourceBuilding => currentResourceBuilding;
    
    // Geriye uyumluluk için Mill property
    public Mill CurrentMill => currentResourceBuilding as Mill;
    protected override void Awake()
    {
        base.Awake();
        unitName = "Villager";
        unitType = UnitType.Civilian;
        
        // Villager stats
        maxHealth = 25f;
        currentHealth = maxHealth;
        attackDamage = 3f;
        attackRange = 0.5f;
        attackSpeed = 2.0f;
        
        // Get NavMeshAgent
        navAgent = GetComponent<NavMeshAgent>();
        
        // Get Animator
        if (animator == null)
        {
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }
        
        // Initialize random idle timer
        ResetIdleTimer();
    }

    private void Update()
    {
        // Ölüyse hiçbir şey yapma
        if (isDead) return;
        
        // MULTIPLAYER: Sadece sahip (owner) güncelleme yapabilir
        if (photonView != null && !photonView.IsMine) return;
        
        // IMPORTANT: Check isGathering even if targetResource is null
        // This allows HandleGathering to search for new resources when current one is depleted/destroyed
        if (isGathering)
        {
            HandleGathering();
        }
        
        // Handle building state
        if (isBuilding)
        {
            HandleBuilding();
        }
        // Handle farming state (Mill)
        if (isFarming)
        {
            HandleFarming();
        }
        // Update animations
        UpdateAnimations();
        UpdateRandomIdleSystem();
    }

    protected override void ShowUnitUI()
    {
        SelectableUIManager.Instance?.ShowUnitUI(this);
    }

    /// <summary>
    /// Command villager to gather from a resource (AoE3 style - direct gathering)
    /// </summary>
    public void GatherResource(Resource resource)
    {
        if (resource == null || resource.IsDepleted)
        {
            Debug.Log("Cannot gather - resource is null or depleted");
            return;
        }

        targetResource = resource;
        lastGatheredResourceType = resource.Type; // Remember the resource type for auto-search
        isGathering = true;
        isBuilding = false;
        gatherTimer = 0f;

        // Move to the resource
        Vector3 gatherPosition = GetGatherPosition(resource);
        MoveToPosition(gatherPosition);

        Debug.Log($"{unitName} moving to gather {resource.ResourceName}");
    }

    private Vector3 GetGatherPosition(Resource resource)
    {
        // Get position near the resource
        Vector3 directionToVillager = (transform.position - resource.transform.position).normalized;
        return resource.transform.position + directionToVillager * gatherDistance;
    }

    private void HandleGathering()
    {
        // Check if resource is depleted or destroyed
        bool resourceIsNull = targetResource == null;
        bool resourceIsDepleted = !resourceIsNull && targetResource.IsDepleted;
        
        if (resourceIsNull || resourceIsDepleted)
        {
            Resource depletedResource = targetResource;
            
            // Try to find another resource of the same type
            if (!FindAndSetNearestResource(lastGatheredResourceType, depletedResource))
            {
                // No resource found, go idle
                StopGathering();
            }
            return;
        }

        // Check if close enough to gather
        float distanceToResource = Vector3.Distance(transform.position, targetResource.transform.position);
        
        if (distanceToResource <= gatherDistance + 0.5f)
        {
            // Stop moving and start gathering
            if (Movement.IsMoving)
            {
                Movement.StopMoving();
            }

            // Look at the resource
            Vector3 lookDirection = targetResource.transform.position - transform.position;
            lookDirection.y = 0;
            if (lookDirection != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(lookDirection);
            }

            // Gather over time - AoE3 style: resources go directly to stockpile
            gatherTimer += Time.deltaTime;
            if (gatherTimer >= gatherInterval)
            {
                gatherTimer = 0f;
                
                // Calculate amount to gather (kaynak tipine göre hız + Market upgrade bonusu)
                float currentGatherSpeed = GetGatherSpeedForResource(targetResource.Type);
                float gatherAmount = targetResource.GatherRate * currentGatherSpeed;
                float gathered = targetResource.Gather(gatherAmount);
                
                // Add resources DIRECTLY to player's stockpile (AoE3 style)
                if (gathered > 0 && ResourceManager.Instance != null)
                {
                    int resourceAmount = Mathf.Max(1, Mathf.RoundToInt(gathered));
                    ResourceManager.Instance.AddResource(targetResource.Type, resourceAmount);
                    
                    // DEBUG: Toplanan kaynak miktarını logla
                    Debug.Log($"💎 TOPLANDI: +{resourceAmount} {targetResource.Type} (gatherSpeed={currentGatherSpeed:F2}, gatherAmount={gatherAmount:F2})");
                }
            }
        }
    }

    /// <summary>
    /// Belirli kaynak türü için toplama hızını hesaplar (Market upgrade bonusları dahil)
    /// </summary>
    public float GetGatherSpeedForResource(ResourceType resourceType)
    {
        float baseSpeed;
        
        switch (resourceType)
        {
            case ResourceType.Food:
                baseSpeed = foodGatherSpeed;
                break;
            case ResourceType.Wood:
                baseSpeed = woodGatherSpeed;
                break;
            case ResourceType.Gold:
                baseSpeed = goldGatherSpeed;
                break;
            default:
                baseSpeed = 1f;
                break;
        }

        float finalSpeed = baseSpeed;

        // MarketManager'dan upgrade bonuslarını al
        if (MarketManager.Instance != null)
        {
            float multiplier = MarketManager.Instance.GetGatherRateMultiplier(resourceType);
            finalSpeed = baseSpeed * multiplier;
            Debug.Log($"⛏️ Villager GatherSpeed for {resourceType}: base={baseSpeed}, multiplier={multiplier}, final={finalSpeed}");
        }

        return finalSpeed;
    }

    /// <summary>
    /// Aktif kaynak için mevcut gather hızını döndürür
    /// </summary>
    private float GetCurrentGatherSpeed()
    {
        if (targetResource != null)
        {
            return GetGatherSpeedForResource(targetResource.Type);
        }
        return foodGatherSpeed;
    }

    public void StopGathering()
    {
        isGathering = false;
        targetResource = null;
        gatherTimer = 0f;
    }

    #region Mill/Farming System

    /// <summary>
    /// Köylüyü değirmende çalışmaya gönderir
    /// </summary>
    public void WorkAtMill(Mill mill)
    {
        // Mill, InfiniteResourceBuilding'den türediği için direkt çağırabiliriz
        WorkAtInfiniteResourceBuilding(mill);
    }

    /// <summary>
    /// Köylüyü herhangi bir sınırsız kaynak binasında (Mill, Plantation vb.) çalışmaya gönderir
    /// </summary>
    public void WorkAtInfiniteResourceBuilding(InfiniteResourceBuilding building)
    {
        if (building == null)
        {
            Debug.LogWarning("WorkAtInfiniteResourceBuilding: Building is null!");
            return;
        }

        // MULTIPLAYER: Sahiplik kontrolü - sadece kendi binalarında çalışabilir
        if (PhotonNetwork.IsConnected && photonView != null && building.photonView != null)
        {
            if (photonView.Owner != building.photonView.Owner)
            {
                Debug.Log($"❌ {unitName}: Bu bina sana ait değil! Başka oyuncunun binasında çalışamazsın.");
                return;
            }
        }

        // Bina inşa edilmemişse çalışma
        if (!building.IsConstructed)
        {
            Debug.Log($"{unitName}: Bina henüz tamamlanmamış!");
            return;
        }

        // Boş slot var mı kontrol et
        int slotIndex = building.GetAvailableSlot();
        if (slotIndex < 0)
        {
            Debug.Log($"{unitName}: Binada boş slot yok!");
            return;
        }

        // Diğer aktiviteleri durdur
        StopGathering();
        StopBuildingWork();
        StopFarming(); // Önceki farming varsa durdur

        // Slot'u claim et
        if (!building.AssignVillagerToSlot(slotIndex, this))
        {
            Debug.LogWarning($"{unitName}: Slot assignment failed!");
            return;
        }

        currentResourceBuilding = building;
        assignedSlotIndex = slotIndex;
        isFarming = true;
        farmTimer = 0f;

        // Slot pozisyonuna git (GetSlotPosition kullan)
        Vector3 slotPos = building.GetSlotPosition(slotIndex);
        MoveToPosition(slotPos);
        
        string resourceName = building.ProducedResourceType.ToString();
        Debug.Log($"🏭 {unitName} {resourceName} üretmeye başlıyor (Slot {slotIndex}, pos={slotPos})");
    }

    /// <summary>
    /// Farming sürecini yönetir
    /// </summary>
    private void HandleFarming()
    {
        // Bina kontrolü
        if (currentResourceBuilding == null || !currentResourceBuilding.IsConstructed)
        {
            Debug.Log($"🏭 HandleFarming: Building null veya incomplete - farming durduruluyor");
            StopFarming();
            return;
        }

        // Slot pozisyonunu hesapla
        Vector3 targetPos = currentResourceBuilding.GetSlotPosition(assignedSlotIndex);
        float distanceToSlot = Vector3.Distance(transform.position, targetPos);

        // Farming için mesafe toleransı - VEYA köylü durmuşsa başla
        float farmingDistance = 3.0f;
        bool villagerStopped = !Movement.IsMoving;
        
        if (distanceToSlot <= farmingDistance || villagerStopped)
        {
            // Hareket ediyorsa dur
            if (Movement.IsMoving)
            {
                Movement.StopMoving();
            }

            // Binaya bak
            Vector3 lookDirection = currentResourceBuilding.transform.position - transform.position;
            lookDirection.y = 0;
            if (lookDirection != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(lookDirection);
            }

            // Farming yap
            farmTimer += Time.deltaTime;
            if (farmTimer >= farmInterval)
            {
                farmTimer = 0f;

                // Binanın ürettiği kaynak türünü al
                ResourceType producedResource = currentResourceBuilding.ProducedResourceType;
                
                // Kaynak toplama hızı (Market upgrade dahil)
                float gatherSpeed = GetGatherSpeedForResource(producedResource);
                float gatherAmount = currentResourceBuilding.GatherRate * gatherSpeed;
                
                // Binadan kaynak topla (infinite olduğu için hep aynı kalır)
                float gathered = currentResourceBuilding.Gather(gatherAmount);

                if (gathered > 0 && ResourceManager.Instance != null)
                {
                    int resourceAmount = Mathf.Max(1, Mathf.RoundToInt(gathered));
                    ResourceManager.Instance.AddResource(producedResource, resourceAmount);
                    
                    string emoji = producedResource switch
                    {
                        ResourceType.Food => "🌾",
                        ResourceType.Gold => "💰",
                        ResourceType.Wood => "🪵",
                        _ => "📦"
                    };
                    
                    Debug.Log($"{emoji} FARMING: +{resourceAmount} {producedResource} (gatherSpeed={gatherSpeed:F2})");
                }
            }
        }
        else
        {
            // Slot'a henüz ulaşmadı - debug
            if (Time.frameCount % 120 == 0) // Her 2 saniyede bir
            {
                Debug.Log($"🏭 Köylü slot'a gidiyor: mesafe={distanceToSlot:F1}, hedef={farmingDistance}, moving={Movement.IsMoving}");
            }
        }
    }

    /// <summary>
    /// Farming'i durdurur ve slot'u serbest bırakır
    /// </summary>
    public void StopFarming()
    {
        if (currentResourceBuilding != null && assignedSlotIndex >= 0)
        {
            currentResourceBuilding.ReleaseSlot(assignedSlotIndex);
            Debug.Log($"🏭 {unitName} binayı bıraktı (Slot {assignedSlotIndex})");
        }

        isFarming = false;
        currentResourceBuilding = null;
        assignedSlotIndex = -1;
        farmTimer = 0f;
    }

    #endregion
    
    #region Building System

    /// <summary>
    /// Köylüyü bir binayı inşa etmeye gönderir
    /// </summary>
    /// <param name="building">İnşa edilecek bina</param>
    public void BuildTarget(Building building)
    {
        if (building == null)
        {
            Debug.LogWarning("BuildTarget: Building is null!");
            return;
        }

        // MULTIPLAYER: Sahiplik kontrolü - sadece kendi binalarını inşa edebilir
        if (PhotonNetwork.IsConnected && photonView != null && building.photonView != null)
        {
            if (photonView.Owner != building.photonView.Owner)
            {
                Debug.Log($"❌ {unitName}: Bu bina sana ait değil! Başka oyuncunun binasını inşa edemezsin.");
                return;
            }
        }

        // Zaten tamamlanmış bir binaysa gitme
        if (building.IsConstructed)
        {
            Debug.Log($"{unitName}: {building.BuildingName} zaten tamamlanmış!");
            return;
        }

        // Diğer aktiviteleri durdur
        StopGathering();
        
        targetBuilding = building;
        isBuilding = true;
        buildTimer = 0f;

        // Binaya git
        Vector3 buildPosition = GetBuildPosition(building);
        MoveToPosition(buildPosition);

        Debug.Log($"🏗️ {unitName} inşaat için gidiyor: {building.BuildingName}");
    }

    /// <summary>
    /// Bina yanındaki pozisyonu hesaplar
    /// </summary>
    private Vector3 GetBuildPosition(Building building)
    {
        Vector3 directionToVillager = (transform.position - building.transform.position).normalized;
        return building.transform.position + directionToVillager * buildDistance;
    }

    /// <summary>
    /// İnşaat sürecini yönetir
    /// </summary>
    private void HandleBuilding()
    {
        // Hedef bina kontrolü
        if (targetBuilding == null)
        {
            StopBuildingWork();
            return;
        }

        // Bina zaten tamamlandıysa dur
        if (targetBuilding.IsConstructed)
        {
            Debug.Log($"✅ {unitName}: {targetBuilding.BuildingName} tamamlandı! Boşta kalıyorum.");
            StopBuildingWork();
            return;
        }

        // Mesafe kontrolü
        float distanceToBuilding = Vector3.Distance(transform.position, targetBuilding.transform.position);

        if (distanceToBuilding <= buildDistance + 0.5f)
        {
            // Hareket ediyorsa dur
            if (Movement.IsMoving)
            {
                Movement.StopMoving();
            }

            // Binaya bak
            Vector3 lookDirection = targetBuilding.transform.position - transform.position;
            lookDirection.y = 0;
            if (lookDirection != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(lookDirection);
            }

            // İnşaat yap - belirli aralıklarla
            buildTimer += Time.deltaTime;
            if (buildTimer >= buildInterval)
            {
                buildTimer = 0f;

                // İnşaata katkı sağla
                float workAmount = buildSpeed;
                Debug.Log($"🔨 {unitName} inşaat yapıyor: +{workAmount} iş birimi");
                bool completed = targetBuilding.Construct(workAmount);

                if (completed)
                {
                    Debug.Log($"✅ {unitName}: {targetBuilding.BuildingName} inşaatını tamamladı!");
                    StopBuildingWork();
                }
            }
        }
    }

    /// <summary>
    /// İnşaat çalışmasını durdurur
    /// </summary>
    public void StopBuildingWork()
    {
        isBuilding = false;
        targetBuilding = null;
        buildTimer = 0f;
    }

    #endregion

    /// <summary>
    /// Get current status text for UI
    /// </summary>
    public string GetStatusText()
    {
        if (isFarming && currentResourceBuilding != null)
        {
            return $"Farming at {currentResourceBuilding.BuildingName}";
        }
        else if (isGathering && targetResource != null)
        {
            return $"Gathering {targetResource.Type}";
        }
        else if (isBuilding && targetBuilding != null)
        {
            return $"Building {targetBuilding.BuildingName} ({targetBuilding.ConstructionProgress:F0}%)";
        }
        else if (isBuilding)
        {
            return "Building";
        }
        else if (Movement.IsMoving)
        {
            return "Moving";
        }
        return "Idle";
    }

    /// <summary>
    /// Finds the nearest resource of the specified type and sets it as the new target.
    /// Used for auto-gathering when current resource is depleted.
    /// </summary>
    /// <param name="resourceType">The type of resource to search for</param>
    /// <param name="excludeResource">Resource to exclude from search (usually the depleted one)</param>
    /// <returns>True if a suitable resource was found and set as target, false otherwise</returns>
    private bool FindAndSetNearestResource(ResourceType resourceType, Resource excludeResource = null)
    {
        // Use OverlapSphere to find all colliders within search radius
        Collider[] nearbyColliders = Physics.OverlapSphere(transform.position, resourceSearchRadius, resourceLayerMask);
        
        if (nearbyColliders.Length == 0)
            return false;

        Resource nearestResource = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider col in nearbyColliders)
        {
            // Try to get Resource component
            Resource resource = col.GetComponent<Resource>();
            
            // Skip if not a resource
            if (resource == null)
                continue;

            // Skip if this is the excluded (depleted) resource
            if (excludeResource != null && resource == excludeResource)
                continue;

            // Skip if resource is depleted
            if (resource.IsDepleted)
                continue;

            // Skip if not the same resource type
            if (resource.Type != resourceType)
                continue;

            // Calculate distance and check if nearest
            float distance = Vector3.Distance(transform.position, resource.transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestResource = resource;
            }
        }

        // If we found a valid resource, set it as the new target
        if (nearestResource != null)
        {
            GatherResource(nearestResource);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Draws the resource search radius in the editor for debugging
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, resourceSearchRadius);
    }

    #region Animation System

    /// <summary>
    /// Update animator parameters
    /// Animator Parameters:
    /// - IsMoving (bool): Yürüyor mu?
    /// - IsGathering (bool): Kaynak topluyor mu?
    /// - GatherType (int): 0=None, 1=Food, 2=Wood, 3=Gold (opsiyonel)
    /// - IsBuilding (bool): İnşaat yapıyor mu? (opsiyonel)
    /// </summary>
    private void UpdateAnimations()
    {
        if (animator == null) return;

        bool isMoving = IsVillagerMoving();
        
        // Movement animation
        animator.SetBool("IsMoving", isMoving);
        
        // Gathering animations
        bool actuallyGathering = isGathering && !isMoving && targetResource != null;
        animator.SetBool("IsGathering", actuallyGathering);
        
        // GatherType - sadece parametre varsa kullan
        if (actuallyGathering)
        {
            int gatherType = GetGatherTypeIndex(targetResource.Type);
            SetAnimatorIntegerSafe("GatherType", gatherType);
        }
        else
        {
            SetAnimatorIntegerSafe("GatherType", 0);
        }
        
        // Building animation - sadece parametre varsa kullan
        bool actuallyBuilding = isBuilding && !isMoving && targetBuilding != null;
        SetAnimatorBoolSafe("IsBuilding", actuallyBuilding);
    }

    /// <summary>
    /// Animator parametresi varsa set et, yoksa hata verme
    /// </summary>
    private void SetAnimatorBoolSafe(string paramName, bool value)
    {
        // Try-catch yerine doğrudan set ediyoruz, Unity sadece warning veriyor
        try { animator.SetBool(paramName, value); } catch { }
    }

    private void SetAnimatorIntegerSafe(string paramName, int value)
    {
        try { animator.SetInteger(paramName, value); } catch { }
    }

    /// <summary>
    /// Check if villager is currently moving
    /// </summary>
    private bool IsVillagerMoving()
    {
        if (navAgent != null)
        {
            return navAgent.velocity.magnitude > MOVEMENT_THRESHOLD;
        }
        
        if (movement != null)
        {
            return movement.IsMoving;
        }
        
        return false;
    }

    /// <summary>
    /// Get animation index for resource type
    /// 0 = None, 1 = Food (Berry), 2 = Wood, 3 = Gold (Mining)
    /// </summary>
    private int GetGatherTypeIndex(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Food:
                return 1; // Berry/Food gathering animation
            case ResourceType.Wood:
                return 2; // Woodcutting animation
            case ResourceType.Gold:
                return 3; // Mining animation
            default:
                return 0;
        }
    }

    #endregion

    #region Random Idle System

    /// <summary>
    /// Random Idle Animation System
    /// Triggers random idle variation when villager is truly idle
    /// </summary>
    private void UpdateRandomIdleSystem()
    {
        if (animator == null) return;
        
        // Only run when completely idle (not moving, not gathering, not building)
        bool isTrulyIdle = !IsVillagerMoving() && !isGathering && !isBuilding;
        
        if (!isTrulyIdle)
        {
            ResetIdleTimer();
            return;
        }

        // Don't start new variation while one is playing
        if (isPlayingIdleVariation) return;

        // Increment timer
        idleTimer += Time.deltaTime;

        // Trigger variation when timer reaches target
        if (idleTimer >= nextIdleTime)
        {
            TriggerRandomIdleVariation();
        }
    }

    /// <summary>
    /// Trigger a random idle animation variation
    /// </summary>
    private void TriggerRandomIdleVariation()
    {
        if (animator == null || idleVariationCount <= 0) return;

        // Pick random variation (1 to idleVariationCount)
        int randomIndex = Random.Range(1, idleVariationCount + 1);
        
        // Set the IdleIndex parameter
        animator.SetInteger("IdleIndex", randomIndex);
        
        isPlayingIdleVariation = true;

        // Schedule reset to 0 after delay
        Invoke(nameof(ResetIdleIndex), idleResetDelay);

        // Reset timer for next variation
        ResetIdleTimer();
    }

    /// <summary>
    /// Reset IdleIndex to 0 (base idle)
    /// </summary>
    private void ResetIdleIndex()
    {
        if (animator != null)
        {
            animator.SetInteger("IdleIndex", 0);
        }
        isPlayingIdleVariation = false;
    }

    /// <summary>
    /// Reset idle timer with new random interval
    /// </summary>
    private void ResetIdleTimer()
    {
        idleTimer = 0f;
        nextIdleTime = Random.Range(idleMinInterval, idleMaxInterval);
    }

    #endregion

    #region Death Override

    /// <summary>
    /// Override Die to handle villager-specific cleanup
    /// </summary>
    protected override void Die()
    {
        if (isDead) return;
        
        // Stop all activities
        StopGathering();
        StopBuildingWork();
        StopFarming();
        
        // Disable NavMeshAgent
        if (navAgent != null)
        {
            navAgent.ResetPath();
            navAgent.isStopped = true;
            navAgent.enabled = false;
        }
        
        // Trigger death animation
        if (animator != null)
        {
            animator.SetTrigger("Die");
        }
        
        base.Die();
    }

    #endregion

    #region Photon Network Sync

    /// <summary>
    /// Override OnPhotonSerializeView for Villager-specific sync
    /// </summary>
    public override void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        base.OnPhotonSerializeView(stream, info);
        
        if (stream.IsWriting)
        {
            // Villager durumlarını gönder
            stream.SendNext(isGathering);
            stream.SendNext(isBuilding);
            stream.SendNext(isFarming);
            stream.SendNext((int)lastGatheredResourceType);
        }
        else
        {
            // Villager durumlarını al
            isGathering = (bool)stream.ReceiveNext();
            isBuilding = (bool)stream.ReceiveNext();
            isFarming = (bool)stream.ReceiveNext();
            lastGatheredResourceType = (ResourceType)(int)stream.ReceiveNext();
        }
    }

    /// <summary>
    /// RPC - Kaynak toplamaya başla (ağ üzerinden)
    /// </summary>
    [PunRPC]
    public void RPC_GatherResource(int resourceViewId)
    {
        PhotonView resourceView = PhotonView.Find(resourceViewId);
        if (resourceView != null)
        {
            Resource resource = resourceView.GetComponent<Resource>();
            if (resource != null)
            {
                GatherResource(resource);
            }
        }
    }

    /// <summary>
    /// Ağ üzerinden kaynak toplama komutu gönder
    /// </summary>
    public void NetworkGatherResource(Resource resource)
    {
        if (resource == null) return;
        
        PhotonView resourceView = resource.GetComponent<PhotonView>();
        if (resourceView != null && photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_GatherResource", RpcTarget.All, resourceView.ViewID);
        }
        else
        {
            // PhotonView yoksa lokal olarak çalıştır
            GatherResource(resource);
        }
    }

    /// <summary>
    /// RPC - İnşaata başla (ağ üzerinden)
    /// </summary>
    [PunRPC]
    public void RPC_BuildTarget(int buildingViewId)
    {
        PhotonView buildingView = PhotonView.Find(buildingViewId);
        if (buildingView != null)
        {
            Building building = buildingView.GetComponent<Building>();
            if (building != null)
            {
                BuildTarget(building);
            }
        }
    }

    /// <summary>
    /// Ağ üzerinden inşaat komutu gönder
    /// </summary>
    public void NetworkBuildTarget(Building building)
    {
        if (building == null) return;
        
        PhotonView buildingView = building.GetComponent<PhotonView>();
        if (buildingView != null && photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_BuildTarget", RpcTarget.All, buildingView.ViewID);
        }
        else
        {
            // PhotonView yoksa lokal olarak çalıştır
            BuildTarget(building);
        }
    }

    /// <summary>
    /// RPC - Sınırsız kaynak binasında çalışmaya başla (ağ üzerinden)
    /// </summary>
    [PunRPC]
    public void RPC_WorkAtInfiniteResourceBuilding(int buildingViewId)
    {
        PhotonView buildingView = PhotonView.Find(buildingViewId);
        if (buildingView != null)
        {
            InfiniteResourceBuilding building = buildingView.GetComponent<InfiniteResourceBuilding>();
            if (building != null)
            {
                WorkAtInfiniteResourceBuilding(building);
            }
        }
    }

    /// <summary>
    /// Ağ üzerinden farming komutu gönder
    /// </summary>
    public void NetworkWorkAtInfiniteResourceBuilding(InfiniteResourceBuilding building)
    {
        if (building == null) return;
        
        PhotonView buildingView = building.GetComponent<PhotonView>();
        if (buildingView != null && photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_WorkAtInfiniteResourceBuilding", RpcTarget.All, buildingView.ViewID);
        }
        else
        {
            // PhotonView yoksa lokal olarak çalıştır
            WorkAtInfiniteResourceBuilding(building);
        }
    }

    /// <summary>
    /// RPC - Tüm aktiviteleri durdur
    /// </summary>
    [PunRPC]
    public void RPC_StopAllActivities()
    {
        StopGathering();
        StopBuildingWork();
        StopFarming();
    }

    /// <summary>
    /// Ağ üzerinden tüm aktiviteleri durdur
    /// </summary>
    public void NetworkStopAllActivities()
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_StopAllActivities", RpcTarget.All);
        }
    }

    #endregion
}

