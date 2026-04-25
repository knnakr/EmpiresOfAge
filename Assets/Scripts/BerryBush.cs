using UnityEngine;

/// <summary>
/// Berry Bush resource - provides Food
/// </summary>
public class BerryBush : Resource
{
    protected override void Awake()
    {
        resourceName = "Berry Bush";
        resourceType = ResourceType.Food;
        maxAmount = 125f;
        gatherRate = 0.3f; // Food per second
        
        base.Awake();
    }
}

