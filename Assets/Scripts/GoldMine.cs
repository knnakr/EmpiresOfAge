using UnityEngine;

/// <summary>
/// Gold Mine resource - provides Gold
/// </summary>
public class GoldMine : Resource
{
    [Header("Gold Mine Specific")]
    [SerializeField] private int maxGatherers = 3; // Max villagers that can gather at once
    private int currentGatherers = 0;

    protected override void Awake()
    {
        resourceName = "Gold Mine";
        resourceType = ResourceType.Gold;
        maxAmount = 800f;
        gatherRate = 0.3f; // Gold per second (slower than wood)
        destroyWhenDepleted = false; // Gold mines become empty but don't disappear
        
        base.Awake();
    }

    public bool CanAddGatherer()
    {
        return currentGatherers < maxGatherers;
    }

    public void AddGatherer()
    {
        currentGatherers++;
    }

    public void RemoveGatherer()
    {
        currentGatherers = Mathf.Max(0, currentGatherers - 1);
    }
}

