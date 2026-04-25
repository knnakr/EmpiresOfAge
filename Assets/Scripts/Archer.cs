using UnityEngine;
using Photon.Pun;

/// <summary>
/// Archer unit - Ranged combat specialist
/// Examples: Archer, Crossbowman, Longbowman
/// Multiplayer: Soldier'dan network özelliklerini devralır
/// </summary>
public class Archer : Soldier
{
    [Header("Archer Specific")]
    [SerializeField] private ArcherType archerType = ArcherType.Archer;
    
    [Header("Ranged Combat")]
    [Tooltip("Minimum attack range - target too close")]
    [SerializeField] private float minimumRange = 1f;
    
    [Header("Projectile Settings")]
    [Tooltip("Arrow/bolt prefab to instantiate")]
    [SerializeField] private GameObject projectilePrefab;
    
    [Tooltip("Spawn point for projectiles (e.g., bow position)")]
    [SerializeField] private Transform projectileSpawnPoint;
    
    [Tooltip("Bonus damage against buildings")]
    [SerializeField] private float buildingBonusDamage = 0f;

    public float MinimumRange => minimumRange;

    protected override void Awake()
    {
        base.Awake();
        unitType = UnitType.Ranged;
        
        // Set stats based on archer type
        SetArcherStats();
        
        // Archer has 1 idle variation
        idleVariationCount = 1;
        
        // If no spawn point assigned, use transform
        if (projectileSpawnPoint == null)
        {
            projectileSpawnPoint = transform;
        }
    }

    private void SetArcherStats()
    {
        switch (archerType)
        {
            case ArcherType.Archer:
                unitName = "Archer";
                maxHealth = 30f;
                attackDamage = 4f;
                attackRange = 4f;
                minimumRange = 1f;
                attackSpeed = 2.0f;
                armor = 0f;
                pierceArmor = 0f;
                break;

            case ArcherType.Crossbowman:
                unitName = "Crossbowman";
                maxHealth = 35f;
                attackDamage = 5f;
                attackRange = 5f;
                minimumRange = 1f;
                attackSpeed = 3.0f;
                armor = 0f;
                pierceArmor = 0f;
                break;

            case ArcherType.Longbowman:
                unitName = "Longbowman";
                maxHealth = 35f;
                attackDamage = 6f;
                attackRange = 6f;
                minimumRange = 2f;
                attackSpeed = 2.0f;
                armor = 0f;
                pierceArmor = 1f;
                break;
        }

        currentHealth = maxHealth;
    }

    /// <summary>
    /// Override attacking state to handle minimum range
    /// </summary>
    protected override void HandleAttackingState()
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

            // Check if target is too close (minimum range)
            if (distanceToTarget < minimumRange)
            {
                Debug.Log($"{unitName}: Target too close! (Distance: {distanceToTarget:F1}, Min Range: {minimumRange})");
                return;
            }

            // Check if target moved out of max range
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

            // Check if target is too close (minimum range)
            if (distanceToBuilding < minimumRange)
            {
                Debug.Log($"{unitName}: Building too close! (Distance: {distanceToBuilding:F1}, Min Range: {minimumRange})");
                return;
            }

            // Check if target moved out of max range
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
    /// Override chasing to stop at attack range (not point blank)
    /// </summary>
    protected override void HandleChasingState()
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

            if (distanceToTarget <= attackRange && distanceToTarget >= minimumRange)
            {
                if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
                {
                    navAgent.ResetPath();
                }
                ChangeState(CombatState.ATTACKING);
            }
            else if (distanceToTarget < minimumRange)
            {
                if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
                {
                    navAgent.ResetPath();
                }
            }
            else
            {
                if (navAgent != null && navAgent.isActiveAndEnabled && navAgent.isOnNavMesh)
                {
                    navAgent.stoppingDistance = attackRange - 0.5f;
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

            if (distanceToBuilding <= attackRange && distanceToBuilding >= minimumRange)
            {
                if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
                {
                    navAgent.ResetPath();
                }
                ChangeState(CombatState.ATTACKING);
            }
            else if (distanceToBuilding < minimumRange)
            {
                if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
                {
                    navAgent.ResetPath();
                }
            }
            else
            {
                if (navAgent != null && navAgent.isActiveAndEnabled && navAgent.isOnNavMesh)
                {
                    navAgent.stoppingDistance = attackRange - 0.5f;
                    navAgent.SetDestination(targetBuilding.transform.position);
                }
            }
            return;
        }
        
        // Hedef yok
        StopAttack();
    }

    /// <summary>
    /// Perform ranged attack - spawn projectile towards target
    /// </summary>
    protected override void PerformAttack()
    {
        if (targetUnit == null || !IsTargetValid()) return;

        // Trigger attack animation
        TriggerAttackAnimation();
        
        // MULTIPLAYER: Saldırı animasyonunu diğer oyunculara gönder
        NetworkTriggerAttack();

        // Spawn projectile
        FireProjectile();
        
        Debug.Log($"{unitName} fires at {targetUnit.UnitName}!");
    }

    /// <summary>
    /// Instantiate and fire a projectile at the target
    /// </summary>
    protected virtual void FireProjectile()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"{unitName}: No projectile prefab assigned! Dealing direct damage instead.");
            // Fallback: deal direct damage
            DealDirectDamage();
            return;
        }

        // Calculate spawn position
        Vector3 spawnPosition = projectileSpawnPoint != null ? 
            projectileSpawnPoint.position : 
            transform.position + Vector3.up * 1.5f;

        // Calculate direction to target
        Vector3 targetPos = targetUnit.transform.position + Vector3.up;
        Quaternion rotation = Quaternion.LookRotation(targetPos - spawnPosition);

        // Instantiate projectile
        GameObject projectileObj = Instantiate(projectilePrefab, spawnPosition, rotation);
        
        // Initialize projectile (if Projectile component exists)
        // For now, just deal direct damage if no Projectile component
        DealDirectDamage();
    }

    /// <summary>
    /// Fallback method - deals direct damage without projectile
    /// </summary>
    private void DealDirectDamage()
    {
        if (targetUnit == null) return;
        
        float finalDamage = CalculateDamage();
        
        // Apply pierce armor reduction
        if (targetUnit is Soldier targetSoldier)
        {
            finalDamage = Mathf.Max(1f, finalDamage - targetSoldier.PierceArmor);
        }
        
        // MULTIPLAYER: Hasar ağ üzerinden gönderilir
        if (PhotonNetwork.IsConnected && targetUnit.photonView != null)
        {
            targetUnit.NetworkTakeDamage(finalDamage);
        }
        else
        {
            // Singleplayer veya bağlı değilse direkt hasar ver
            targetUnit.TakeDamage(finalDamage);
        }
    }

    /// <summary>
    /// Calculate final damage including bonuses
    /// </summary>
    protected virtual float CalculateDamage()
    {
        float damage = attackDamage;

        // Apply pierce armor reduction
        if (targetUnit is Soldier targetSoldier)
        {
            damage = Mathf.Max(1f, damage - targetSoldier.PierceArmor);
        }

        return damage;
    }

    /// <summary>
    /// Draw attack range gizmos
    /// </summary>
    protected override void OnDrawGizmosSelected()
    {
        // Draw max attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Draw minimum range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, minimumRange);

        // Draw line to target
        if (targetUnit != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, targetUnit.transform.position);
        }
    }
}

public enum ArcherType
{
    Archer,
    Crossbowman,
    Longbowman,
    CavalryArcher
}

