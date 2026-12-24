using UnityEngine;

namespace Elementia.Behaviours;

/// <summary>
/// Set maggoted status on player when hurt by this damager.
/// </summary>
[RequireComponent(typeof(DamageHero))]
public class HeroMaggotOnDamage : MonoBehaviour
{
    private DamageHero _damageHero;

    private void Awake()
    {
        _damageHero = GetComponent<DamageHero>();
    }

    private void OnEnable()
    {
        _damageHero.HeroDamaged += SetHeroMaggoted;
    }

    private void OnDisable()
    {
        _damageHero.HeroDamaged -= SetHeroMaggoted;
    }

    private void OnDestroy()
    {
        Log.Info("MAGGOTED DESTROY");
        _damageHero.HeroDamaged -= SetHeroMaggoted;
    }

    private void SetHeroMaggoted()
    {
        HeroController.instance.SetIsMaggoted(true);
    }
}