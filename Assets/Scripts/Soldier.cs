using UnityEngine;
using UnityEngine.AI;
using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// Base class for military units (Infantry, Ranged, Cavalry)
/// Includes State Machine and Combat Logic
/// Multiplayer: Combat state ve attack senkronizasyonu
/// </summary>
public abstract class Soldier : Unit
{
    [Header("Soldier Specific")]
    [SerializeField] protected float armor = 0f;
    [SerializeField] protected float pierceArmor = 0f;
    [SerializeField] protected bool canAttackBuildings = true;

    [Header("Combat Settings")]
    [SerializeField] protected CombatStance currentStance = CombatStance.Aggressive;
    
    [Header("Animation")]
    [SerializeField] protected Animator animator;
    
    [Header("Random Idle Animation")]
    [Tooltip("Kaç farklı idle varyasyonu var (1'den başlar)")]
    [SerializeField] protected int idleVariationCount = 2;
    [Tooltip("Minimum bekleme süresi (saniye)")]
    [SerializeField] protected float idleMinInterval = 8f;
    [Tooltip("Maximum bekleme süresi (saniye)")]
    [SerializeField] protected float idleMaxInterval = 12f;
    [Tooltip("IdleIndex'i sıfırlamadan önce bekleme süresi")]
    [SerializeField] protected float idleResetDelay = 0.2f;
    
    [Header("Injured State")]
    [Tooltip("Yaralı sayılma eşiği (can yüzdesi)")]
    [SerializeField] protected float injuredThreshold = 0.3f; // %30
    
    // Animation Constants
    private const float MOVEMENT_THRESHOLD = 0.1f;

    // Random Idle System
    private float idleTimer = 0f;
    private float nextIdleTime = 0f;
    private bool isPlayingIdleVariation = false;

    // State Machine
    public enum CombatState
    {
        IDLE,
        CHASING,
        ATTACKING
    }

    protected CombatState currentState = CombatState.IDLE;
    protected Unit targetUnit;
    protected Building targetBuilding; // Bina hedefi
    protected NavMeshAgent navAgent;
    protected float lastAttackTime = 0f;
    protected bool isInCombat = false;

    // Properties
    public float Armor => armor;
    public float PierceArmor => pierceArmor;
    public bool IsInCombat => isInCombat;
    public Unit TargetUnit => targetUnit;
    public Building TargetBuilding => targetBuilding;
    public CombatState CurrentState => currentState;
    public CombatStance CurrentStance => currentStance;

    protected override void Awake()
    {
        base.Awake();
        navAgent = GetComponent<NavMeshAgent>();
        
        if (animator == null)
        {
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }
        
        // Initialize random idle timer with random offset (so units don't sync)
        ResetIdleTimer();
    }

    protected virtual void Update()
    {
        // Ölü birim hiçbir şey yapamaz
        if (isDead) return;
        
        // MULTIPLAYER: Sadece sahip (owner) state machine'i çalıştırır
        if (photonView != null && !photonView.IsMine)
        {
            // Sahip değilsek sadece animasyonları güncelle
            UpdateAnimations();
            return;
        }
        
        UpdateStateMachine();
        UpdateAnimations();
        UpdateRandomIdleSystem();
    }

    /// <summary>
    /// State Machine Update - handles IDLE, CHASING, ATTACKING states
    /// </summary>
    protected virtual void UpdateStateMachine()
    {
        switch (currentState)
        {
            case CombatState.IDLE:
                HandleIdleState();
                break;
            case CombatState.CHASING:
                HandleChasingState();
                break;
            case CombatState.ATTACKING:
                HandleAttackingState();
                break;
        }
    }

    /// <summary>
    /// IDLE State - waiting for a target or command
    /// </summary>
    protected virtual void HandleIdleState()
    {
        // If we have a target, start chasing
        if (targetUnit != null && IsTargetValid())
        {
            ChangeState(CombatState.CHASING);
        }
    }

    /// <summary>
    /// CHASING State - moving towards the target
    /// </summary>
    protected virtual void HandleChasingState()
    {
        // Birim hedefi
        if (targetUnit != null)
        {
            if (!IsTargetValid())
            {
                StopAttack();
                return;
            }

            float distanceToTarget = Vector3.Distance(transform.position, targetUnit.transform.position);

            if (distanceToTarget <= attackRange)
            {
                if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
                {
                    navAgent.ResetPath();
                }
                ChangeState(CombatState.ATTACKING);
            }
            else
            {
                if (navAgent != null && navAgent.isActiveAndEnabled && navAgent.isOnNavMesh)
                {
                    navAgent.SetDestination(targetUnit.transform.position);
                }
            }
            return;
        }
        
        // Bina hedefi
        if (targetBuilding != null)
        {
            if (!IsBuildingTargetValid())
            {
                StopAttack();
                return;
            }

            float distanceToBuilding = Vector3.Distance(transform.position, targetBuilding.transform.position);

            if (distanceToBuilding <= attackRange)
            {
                if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
                {
                    navAgent.ResetPath();
                }
                ChangeState(CombatState.ATTACKING);
            }
            else
            {
                if (navAgent != null && navAgent.isActiveAndEnabled && navAgent.isOnNavMesh)
                {
                    navAgent.SetDestination(targetBuilding.transform.position);
                }
            }
            return;
        }
        
        // Hedef yok
        StopAttack();
    }

    /// <summary>
    /// ATTACKING State - attacking the target
    /// </summary>
    protected virtual void HandleAttackingState()
    {
        // Birim hedefi
        if (targetUnit != null)
        {
            if (!IsTargetValid())
            {
                StopAttack();
                return;
            }

            float distanceToTarget = Vector3.Distance(transform.position, targetUnit.transform.position);

            if (distanceToTarget > attackRange)
            {
                ChangeState(CombatState.CHASING);
                return;
            }

            FaceTarget();

            if (Time.time >= lastAttackTime + attackSpeed)
            {
                PerformAttack();
                lastAttackTime = Time.time;
            }
            return;
        }
        
        // Bina hedefi
        if (targetBuilding != null)
        {
            if (!IsBuildingTargetValid())
            {
                StopAttack();
                return;
            }

            float distanceToBuilding = Vector3.Distance(transform.position, targetBuilding.transform.position);

            if (distanceToBuilding > attackRange)
            {
                ChangeState(CombatState.CHASING);
                return;
            }

            FaceBuildingTarget();

            if (Time.time >= lastAttackTime + attackSpeed)
            {
                PerformBuildingAttack();
                lastAttackTime = Time.time;
            }
            return;
        }
        
        // Hedef yok
        StopAttack();
    }

    /// <summary>
    /// Change the current combat state
    /// </summary>
    protected virtual void ChangeState(CombatState newState)
    {
        if (currentState == newState) return;

        // Exit current state
        OnExitState(currentState);

        currentState = newState;

        // Enter new state
        OnEnterState(newState);

        Debug.Log($"{unitName} state changed to: {newState}");
    }

    protected virtual void OnExitState(CombatState state)
    {
        // Clean up idle animation when leaving IDLE state
        if (state == CombatState.IDLE)
        {
            CancelInvoke(nameof(ResetIdleIndex));
            ResetIdleIndex();
            ResetIdleTimer();
        }
        
        // Saldırı durumundan çıkınca trigger'ı resetle
        if (state == CombatState.ATTACKING)
        {
            if (animator != null)
            {
                animator.ResetTrigger("Attack");
            }
        }
    }

    protected virtual void OnEnterState(CombatState state)
    {
        switch (state)
        {
            case CombatState.IDLE:
                isInCombat = false;
                break;
            case CombatState.CHASING:
            case CombatState.ATTACKING:
                isInCombat = true;
                break;
        }
    }

    /// <summary>
    /// Face towards the current target
    /// </summary>
    protected virtual void FaceTarget()
    {
        if (targetUnit == null) return;

        Vector3 direction = (targetUnit.transform.position - transform.position).normalized;
        direction.y = 0; // Keep rotation on Y axis only
        
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        }
    }

    /// <summary>
    /// Perform the actual attack - Override in child classes (Infantry, Archer)
    /// </summary>
    protected abstract void PerformAttack();

    /// <summary>
    /// Update animator parameters based on movement and health state
    /// Animator Parameters:
    /// - IsMoving (bool): Hareket ediyor mu?
    /// - IsInjured (bool): Can %30 altında mı? (yaralı yürüme için)
    /// - Attack (trigger): Saldırı
    /// - Die (trigger): Ölüm
    /// - IdleIndex (int): Idle varyasyonu (0=base, 1-2=varyasyonlar)
    /// </summary>
    protected virtual void UpdateAnimations()
    {
        if (animator == null) return;

        // Movement
        bool isMoving = IsUnitMoving();
        animator.SetBool("IsMoving", isMoving);
        
        // Injured state (can %30 altında)
        bool isInjured = IsInjured();
        animator.SetBool("IsInjured", isInjured);
    }

    /// <summary>
    /// Check if unit is injured (health below threshold)
    /// </summary>
    protected bool IsInjured()
    {
        if (maxHealth <= 0) return false;
        float healthPercent = currentHealth / maxHealth;
        return healthPercent < injuredThreshold;
    }

    /// <summary>
    /// Check if unit is currently moving (velocity > threshold)
    /// </summary>
    protected bool IsUnitMoving()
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

    #region Random Idle System

    /// <summary>
    /// Random Idle Animation System
    /// Only runs when IsMoving = false (unit is stationary)
    /// Triggers random idle variation every 8-12 seconds
    /// </summary>
    protected virtual void UpdateRandomIdleSystem()
    {
        if (animator == null) return;
        
        // Only run when unit is stationary (IsMoving = false)
        if (IsUnitMoving())
        {
            ResetIdleTimer();
            return;
        }

        // Don't run during combat states
        if (currentState != CombatState.IDLE) 
        {
            ResetIdleTimer();
            return;
        }

        // Don't start new variation while one is playing
        if (isPlayingIdleVariation) return;

        // Increment timer
        idleTimer += Time.deltaTime;

        // Trigger variation when timer reaches target (8-12 seconds)
        if (idleTimer >= nextIdleTime)
        {
            TriggerRandomIdleVariation();
        }
    }

    /// <summary>
    /// Trigger a random idle animation variation
    /// </summary>
    protected virtual void TriggerRandomIdleVariation()
    {
        if (animator == null || idleVariationCount <= 0) return;

        // Pick random variation (1 to idleVariationCount, inclusive)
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

    /// <summary>
    /// Trigger attack animation
    /// </summary>
    protected virtual void TriggerAttackAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }
    }

    /// <summary>
    /// Check if the target is still valid (exists and alive)
    /// </summary>
    protected virtual bool IsTargetValid()
    {
        if (targetUnit == null) return false;
        if (targetUnit.gameObject == null) return false;
        if (targetUnit.IsDead) return false;
        if (targetUnit.CurrentHealth <= 0) return false;
        return true;
    }

    /// <summary>
    /// Check if the building target is still valid
    /// </summary>
    protected virtual bool IsBuildingTargetValid()
    {
        if (targetBuilding == null) return false;
        if (targetBuilding.gameObject == null) return false;
        if (targetBuilding.CurrentHealth <= 0) return false;
        return true;
    }

    /// <summary>
    /// Face towards the building target
    /// </summary>
    protected virtual void FaceBuildingTarget()
    {
        if (targetBuilding == null) return;

        Vector3 direction = (targetBuilding.transform.position - transform.position).normalized;
        direction.y = 0;
        
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        }
    }

    /// <summary>
    /// Perform attack on building
    /// </summary>
    protected virtual void PerformBuildingAttack()
    {
        if (targetBuilding == null || !IsBuildingTargetValid()) return;
        if (!canAttackBuildings)
        {
            Debug.Log($"{unitName} cannot attack buildings!");
            StopAttack();
            return;
        }

        // Trigger attack animation
        TriggerAttackAnimation();
        
        // MULTIPLAYER: Saldırı animasyonunu diğer oyunculara gönder
        NetworkTriggerAttack();

        // Calculate damage (binaların zırhı yok, direkt hasar)
        float finalDamage = attackDamage;

        // MULTIPLAYER: Hasar ağ üzerinden gönderilir
        if (PhotonNetwork.IsConnected && targetBuilding.photonView != null)
        {
            targetBuilding.NetworkTakeDamage(finalDamage);
        }
        else
        {
            targetBuilding.TakeDamage(finalDamage);
        }
        
        Debug.Log($"{unitName} hits {targetBuilding.BuildingName} for {finalDamage} damage!");
    }

    /// <summary>
    /// Set a new attack target
    /// </summary>
    public virtual void SetTarget(Unit target)
    {
        if (target == null || target == this) return;

        targetUnit = target;
        targetBuilding = null; // Birim hedefi seçilince bina hedefini temizle
        isInCombat = true;
        
        if (currentState == CombatState.IDLE)
        {
            ChangeState(CombatState.CHASING);
        }
        
        Debug.Log($"{unitName} targeting {target.UnitName}");
    }

    /// <summary>
    /// Set a building as attack target
    /// </summary>
    public virtual void SetBuildingTarget(Building target)
    {
        if (target == null) return;
        if (!canAttackBuildings)
        {
            Debug.Log($"{unitName} cannot attack buildings!");
            return;
        }

        targetBuilding = target;
        targetUnit = null; // Bina hedefi seçilince birim hedefini temizle
        isInCombat = true;
        
        if (currentState == CombatState.IDLE)
        {
            ChangeState(CombatState.CHASING);
        }
        
        Debug.Log($"{unitName} targeting building: {target.BuildingName}");
    }

    /// <summary>
    /// Attack a GameObject (finds Unit component)
    /// </summary>
    public virtual void Attack(GameObject target)
    {
        if (target == null) return;

        Unit unit = target.GetComponent<Unit>();
        if (unit != null)
        {
            SetTarget(unit);
            return;
        }
        
        Building building = target.GetComponent<Building>();
        if (building != null)
        {
            SetBuildingTarget(building);
            return;
        }
        
        Debug.LogWarning($"{unitName}: Target has no Unit or Building component!");
    }

    /// <summary>
    /// Stop attacking and return to IDLE
    /// </summary>
    public virtual void StopAttack()
    {
        targetUnit = null;
        targetBuilding = null;
        isInCombat = false;
        
        if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
        {
            navAgent.ResetPath();
        }
        
        // Saldırı trigger'ını resetle
        if (animator != null)
        {
            animator.ResetTrigger("Attack");
        }
        
        ChangeState(CombatState.IDLE);
        Debug.Log($"{unitName} stopped attacking");
    }

    /// <summary>
    /// Set combat stance
    /// </summary>
    public virtual void SetStance(CombatStance stance)
    {
        currentStance = stance;
        Debug.Log($"{unitName} stance set to {stance}");
    }

    protected override void ShowUnitUI()
    {
        // Show soldier-specific UI (combat stance, formations, etc.)
        base.ShowUnitUI();
    }

    /// <summary>
    /// Called when this unit takes damage - can trigger aggro
    /// Note: This is a virtual method, not an override, since Unit base class doesn't have this signature
    /// </summary>
    public virtual void OnDamageReceived(Unit attacker)
    {
        // Ölüyse tepki verme
        if (isDead) return;
        
        // If we don't have a target and we're attacked, retaliate
        if (targetUnit == null && attacker != null && currentStance != CombatStance.NoAttack)
        {
            SetTarget(attacker);
        }
    }

    #region Death System

    /// <summary>
    /// Soldier death - plays animation, disables NavMesh, cleanup
    /// </summary>
    protected override void Die()
    {
        // Zaten ölüyse tekrar çalıştırma
        if (isDead) return;
        
        // Saldırıyı durdur
        StopCombat();
        
        // NavMeshAgent'ı devre dışı bırak (yolu tıkamasın)
        DisableNavMeshAgent();
        
        // Ölüm animasyonunu tetikle
        TriggerDeathAnimation();
        
        // Base Die() - isDead=true, collider disable, destroy delay
        base.Die();
    }

    /// <summary>
    /// Stop all combat activity
    /// </summary>
    private void StopCombat()
    {
        targetUnit = null;
        isInCombat = false;
        currentState = CombatState.IDLE;
        
        // Cancel any pending idle animation resets
        CancelInvoke(nameof(ResetIdleIndex));
    }

    /// <summary>
    /// Disable NavMeshAgent so dead unit doesn't block paths
    /// </summary>
    private void DisableNavMeshAgent()
    {
        if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
        {
            navAgent.ResetPath();
            navAgent.isStopped = true;
        }
        
        if (navAgent != null)
        {
            navAgent.enabled = false;
        }
    }

    /// <summary>
    /// Trigger death animation
    /// </summary>
    protected virtual void TriggerDeathAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger("Die");
        }
    }

    #endregion

    // Gizmos for debugging
    protected virtual void OnDrawGizmosSelected()
    {
        // Draw attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Draw line to target
        if (targetUnit != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, targetUnit.transform.position);
        }
    }

    #region Photon Network Sync

    /// <summary>
    /// Override OnPhotonSerializeView for Soldier-specific sync
    /// </summary>
    public override void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        base.OnPhotonSerializeView(stream, info);
        
        if (stream.IsWriting)
        {
            // Combat durumlarını gönder
            stream.SendNext((int)currentState);
            stream.SendNext(isInCombat);
            stream.SendNext((int)currentStance);
            
            // Target'ın ViewID'sini gönder (varsa)
            int targetViewId = (targetUnit != null && targetUnit.photonView != null) 
                ? targetUnit.photonView.ViewID : -1;
            stream.SendNext(targetViewId);
        }
        else
        {
            // Combat durumlarını al
            currentState = (CombatState)(int)stream.ReceiveNext();
            isInCombat = (bool)stream.ReceiveNext();
            currentStance = (CombatStance)(int)stream.ReceiveNext();
            
            // Target'ı bul (varsa)
            int targetViewId = (int)stream.ReceiveNext();
            if (targetViewId != -1)
            {
                PhotonView targetView = PhotonView.Find(targetViewId);
                if (targetView != null)
                {
                    targetUnit = targetView.GetComponent<Unit>();
                }
            }
            else
            {
                targetUnit = null;
            }
        }
    }

    /// <summary>
    /// RPC - Hedef belirle (ağ üzerinden)
    /// </summary>
    [PunRPC]
    public void RPC_SetTarget(int targetViewId)
    {
        if (targetViewId == -1)
        {
            StopAttack();
            return;
        }
        
        PhotonView targetView = PhotonView.Find(targetViewId);
        if (targetView != null)
        {
            Unit unit = targetView.GetComponent<Unit>();
            if (unit != null)
            {
                SetTarget(unit);
            }
        }
    }

    /// <summary>
    /// Ağ üzerinden hedef belirleme komutu gönder
    /// </summary>
    public void NetworkSetTarget(Unit target)
    {
        if (photonView != null && photonView.IsMine)
        {
            int viewId = (target != null && target.photonView != null) 
                ? target.photonView.ViewID : -1;
            photonView.RPC("RPC_SetTarget", RpcTarget.All, viewId);
        }
    }

    /// <summary>
    /// RPC - Saldırıyı durdur (ağ üzerinden)
    /// </summary>
    [PunRPC]
    public void RPC_StopAttack()
    {
        StopAttack();
    }

    /// <summary>
    /// Ağ üzerinden saldırıyı durdur
    /// </summary>
    public void NetworkStopAttack()
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_StopAttack", RpcTarget.All);
        }
    }

    /// <summary>
    /// RPC - Stance değiştir (ağ üzerinden)
    /// </summary>
    [PunRPC]
    public void RPC_SetStance(int stance)
    {
        SetStance((CombatStance)stance);
    }

    /// <summary>
    /// Ağ üzerinden stance değiştir
    /// </summary>
    public void NetworkSetStance(CombatStance stance)
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_SetStance", RpcTarget.All, (int)stance);
        }
    }

    /// <summary>
    /// RPC - Saldırı animasyonunu tetikle (diğer oyuncular görsün)
    /// </summary>
    [PunRPC]
    public void RPC_TriggerAttack()
    {
        TriggerAttackAnimation();
    }

    /// <summary>
    /// Ağ üzerinden saldırı animasyonu tetikle
    /// </summary>
    protected void NetworkTriggerAttack()
    {
        if (photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_TriggerAttack", RpcTarget.Others);
        }
    }

    #endregion
}

public enum CombatStance
{
    Aggressive,     // Attack enemies on sight
    Defensive,      // Only attack when attacked
    StandGround,    // Don't move, but attack in range
    NoAttack        // Don't attack at all
}
