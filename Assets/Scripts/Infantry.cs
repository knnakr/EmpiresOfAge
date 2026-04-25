using UnityEngine;
using Photon.Pun;

/// <summary>
/// Infantry unit - Melee combat specialist
/// Examples: Militia, Swordsman, Spearman
/// Multiplayer: Soldier'dan network özelliklerini devralır
/// </summary>
public class Infantry : Soldier
{
    [Header("Infantry Specific")]
    [SerializeField] private InfantryType infantryType = InfantryType.Militia;
    
    [Header("Melee Combat")]
    [Tooltip("Bonus damage against cavalry units")]
    [SerializeField] private float cavalryBonusDamage = 0f;
    
    [Tooltip("Bonus damage against buildings")]
    [SerializeField] private float buildingBonusDamage = 0f;

    protected override void Awake()
    {
        base.Awake();
        unitType = UnitType.Infantry;
        
        // Set stats based on infantry type
        SetInfantryStats();
    }

    private void SetInfantryStats()
    {
        switch (infantryType)
        {
            case InfantryType.Militia:
                unitName = "Militia";
                maxHealth = 40f;
                attackDamage = 4f;
                attackRange = 1f;
                attackSpeed = 2.0f;
                armor = 0f;
                pierceArmor = 1f;
                break;

            case InfantryType.ManAtArms:
                unitName = "Man-at-Arms";
                maxHealth = 60f;
                attackDamage = 6f;
                attackRange = 4f;
                attackSpeed = 2.0f;
                armor = 1f;
                pierceArmor = 1f;
                break;

            case InfantryType.LongSwordsman:
                unitName = "Long Swordsman";
                maxHealth = 80f;
                attackDamage = 9f;
                attackRange = 1f;
                attackSpeed = 2.0f;
                armor = 2f;
                pierceArmor = 1f;
                break;

            case InfantryType.Spearman:
                unitName = "Spearman";
                maxHealth = 45f;
                attackDamage = 3f;
                attackRange = 2.0f;
                attackSpeed = 3.0f;
                armor = 0f;
                pierceArmor = 0f;
                cavalryBonusDamage = 15f; // Spearmen are strong against cavalry
                break;
                
            case InfantryType.Champion:
                unitName = "Champion";
                maxHealth = 120f;
                attackDamage = 13f;
                attackRange = 1.5f;
                attackSpeed = 2.0f;
                armor = 3f;
                pierceArmor = 2f;
                break;
                
            case InfantryType.Pikeman:
                unitName = "Pikeman";
                maxHealth = 55f;
                attackDamage = 4f;
                attackRange = 2.5f;
                attackSpeed = 3.0f;
                armor = 0f;
                pierceArmor = 1f;
                cavalryBonusDamage = 22f; // Pikemen are very strong against cavalry
                break;
        }

        currentHealth = maxHealth;
    }

    /// <summary>
    /// Perform melee attack - deals direct damage to target
    /// </summary>
    protected override void PerformAttack()
    {
        if (targetUnit == null || !IsTargetValid()) return;

        // Trigger attack animation
        TriggerAttackAnimation();
        
        // MULTIPLAYER: Saldırı animasyonunu diğer oyunculara gönder
        NetworkTriggerAttack();

        // Calculate damage
        float finalDamage = CalculateDamage();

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
        
        Debug.Log($"{unitName} hits {targetUnit.UnitName} for {finalDamage} damage!");
    }

    /// <summary>
    /// Calculate final damage including bonuses
    /// </summary>
    protected virtual float CalculateDamage()
    {
        float damage = attackDamage;

        // Add cavalry bonus if target is cavalry
        if (targetUnit != null && targetUnit.Type == UnitType.Cavalry)
        {
            damage += cavalryBonusDamage;
        }

        // Subtract armor from damage (minimum 1 damage)
        if (targetUnit is Soldier targetSoldier)
        {
            damage = Mathf.Max(1f, damage - targetSoldier.Armor);
        }

        return damage;
    }
}

public enum InfantryType
{
    Militia,
    ManAtArms,
    LongSwordsman,
    Champion,
    Spearman,
    Pikeman
}

