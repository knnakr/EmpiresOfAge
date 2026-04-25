using UnityEngine;

/// <summary>
/// Tree resource - provides Wood
/// </summary>
public class TreeResource : Resource
{
    protected override void Awake()
    {
        resourceName = "Tree";
        resourceType = ResourceType.Wood;
        maxAmount = 100f;
        gatherRate = 0.4f; // Wood per second
        
        base.Awake();
    }
}

