using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Base class for all harvestable resources (Trees, Gold Mines, Berry Bushes, etc.)
/// </summary>
public class Resource : MonoBehaviour, ISelectable
{
    [Header("Resource Properties")]
    [SerializeField] protected string resourceName = "Resource";
    [SerializeField] protected ResourceType resourceType = ResourceType.Wood;
    [SerializeField] protected float maxAmount = 100f;
    [SerializeField] protected float currentAmount;
    [SerializeField] protected float gatherRate = 1f; // Amount gathered per second

    [Header("Visuals")]
    [SerializeField] protected GameObject depletedModel; // Optional: model to show when depleted
    [SerializeField] protected bool destroyWhenDepleted = true;

    public string ResourceName => resourceName;
    public ResourceType Type => resourceType;
    public float MaxAmount => maxAmount;
    public float CurrentAmount => currentAmount;
    public float GatherRate => gatherRate;
    public bool IsDepleted => currentAmount <= 0;

    protected virtual void Awake()
    {
        currentAmount = maxAmount;
    }

    // ISelectable implementation
    public string GetName() => resourceName;
    public float GetMaxHealth() => maxAmount;
    public float GetCurrentHealth() => currentAmount;
    public float GetAttackDamage() => 0f;
    public float GetAttackRange() => 0f;
    public float GetAttackSpeed() => 0f;
    public GameObject GetGameObject() => gameObject;

    public virtual List<UnitAction> GetActions()
    {
        // Resources don't have actions
        return new List<UnitAction>();
    }

    public virtual void OnSelected()
    {
        SelectableUIManager.Instance?.ShowUI(this);
    }

    public virtual void OnDeselected()
    {
        Debug.Log($"{resourceName} deselected");
    }

    /// <summary>
    /// Gather resources from this source
    /// </summary>
    /// <param name="amount">Amount to gather</param>
    /// <returns>Actual amount gathered</returns>
    public virtual float Gather(float amount)
    {
        if (IsDepleted) return 0f;

        float gathered = Mathf.Min(amount, currentAmount);
        currentAmount -= gathered;

        if (currentAmount <= 0)
        {
            OnDepleted();
        }

        return gathered;
    }

    protected virtual void OnDepleted()
    {
        Debug.Log($"{resourceName} has been depleted!");

        if (depletedModel != null)
        {
            // Show depleted model (e.g., tree stump)
            depletedModel.SetActive(true);
            // Hide main model
            foreach (Transform child in transform)
            {
                if (child.gameObject != depletedModel)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        if (destroyWhenDepleted)
        {
            Destroy(gameObject, 0.5f);
        }
    }
}

