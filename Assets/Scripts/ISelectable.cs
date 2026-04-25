using UnityEngine;
using System.Collections.Generic;

public interface ISelectable
{
    string GetName();
    float GetMaxHealth();
    float GetCurrentHealth();
    float GetAttackDamage();
    float GetAttackRange();
    float GetAttackSpeed();
    GameObject GetGameObject();
    void OnSelected();
    void OnDeselected();
    
    /// <summary>
    /// Bu objenin yapabileceği aksiyonları döndürür (Grid UI için)
    /// </summary>
    List<UnitAction> GetActions();
}

