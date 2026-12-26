using System.Linq;
using Elementia.Behaviours;
using GlobalEnums;
using UnityEngine;
using UnityEngine.Audio;

namespace Elementia;

[RequireComponent(typeof(DamageHero))]
[RequireComponent(typeof(EnemyDeathEffects))]
[RequireComponent(typeof(HealthManager))]
[RequireComponent(typeof(tk2dSprite))]
internal class BlueAngelBossModifier : MonoBehaviour
{
    private AngelModeManager _angelModeManager;
    private AudioSource _audioLoopVoice;
    private AudioMixerGroup _originalAudioMixerGroup;
    private BlackThreadState _blackThreadState;
    private DamageHero _damageHero;
    private EnemyDeathEffects _enemyDeathEffects;
    private HealthManager _healthManager;
    private HeroMaggotOnDamage _maggotOnDamage;
    private tk2dSprite _sprite;
    
    private void Awake()
    {
        _audioLoopVoice = GetComponentsInChildren<AudioSource>().FirstOrDefault(audioSource => audioSource.name == "Audio Loop Voice")!;
        _originalAudioMixerGroup = _audioLoopVoice.outputAudioMixerGroup;
        
        _sprite =  GetComponent<tk2dSprite>();
        
        if (!TryGetComponent(out _blackThreadState))
        {
            _blackThreadState = gameObject.AddComponent<BlackThreadState>();   
        }
        _blackThreadState.extraSpriteRenderers = [];
        _blackThreadState.extraMeshRenderers = [];
        ResetBlackThreadState();
        
        _damageHero = GetComponent<DamageHero>();

        _enemyDeathEffects = GetComponent<EnemyDeathEffects>();
        _enemyDeathEffects.CorpsePrefab.AddComponent<AngelModeColorModifier>();
        
        _healthManager = GetComponent<HealthManager>();
        _healthManager.hp = 2500;
        _healthManager.OnDeath += () => ElementiaPlugin.Instance.SaveData.DefeatedElementia = true;

        if (!TryGetComponent(out _maggotOnDamage))
        {
            _maggotOnDamage = gameObject.AddComponent<HeroMaggotOnDamage>();   
        }

        _angelModeManager = FindFirstObjectByType<AngelModeManager>();
        _angelModeManager.ModeChange += ChangeMode;

        ResetAll();
    }

    private void ChangeMode(AngelMode mode)
    {
        ResetAll();
        
        switch (mode)
        {
            case AngelMode.Magma:
                _damageHero.damagePropertyFlags |= DamagePropertyFlags.Flame;
                break;
            case AngelMode.Muck:
                _maggotOnDamage.enabled = true;
                break;
            case AngelMode.Void:
                _blackThreadState.BecomeThreadedNoSing();
                break;
        }
    }

    private void ResetAll()
    {
        ResetBlackThreadState();
        ResetDamageHero();
    }

    private void ResetBlackThreadState()
    {
        _blackThreadState.StopAllCoroutines();
        _audioLoopVoice.outputAudioMixerGroup = _originalAudioMixerGroup;
        _blackThreadState.SetBlackThreadAmount(0);
        _blackThreadState.UpdateBlackThreadEffects(true);
        _sprite.DisableKeyword("BLACKTHREAD");
    }

    private void ResetDamageHero()
    {
        _damageHero.damageDealt = 1;
        _damageHero.hazardType = HazardType.ENEMY;
        _damageHero.damagePropertyFlags = DamagePropertyFlags.None;
        
        _maggotOnDamage.enabled = false;
    }
}