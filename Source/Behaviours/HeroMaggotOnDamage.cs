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
        _damageHero.OnDamagedHero.AddListener(SetHeroMaggoted);
    }

    private void OnDisable()
    {
        _damageHero.OnDamagedHero.RemoveListener(SetHeroMaggoted);
    }

    private void SetHeroMaggoted()
    {
        HeroController.instance.SetIsMaggoted(true);
    }
}