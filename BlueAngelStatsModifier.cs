using UnityEngine;

namespace Elementia;

internal static class BlueAngelStatsModifier
{
    internal static void ModifyStats(GameObject blueAngelGameObject)
    {
        IncreaseHP(blueAngelGameObject);
        SetAllDoubleDamage(blueAngelGameObject);
    }

    private static void IncreaseHP(GameObject blueAngelGameObject)
    {
        var health = blueAngelGameObject.GetComponent<HealthManager>();
        health.hp = 2200;
    }

    private static void SetAllDoubleDamage(GameObject blueAngelGameObject)
    {
        var bodyDamager = blueAngelGameObject.GetComponent<DamageHero>();
        bodyDamager.damageDealt = 2;
    }
}