using System;
using System.Linq;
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
    private tk2dSprite _sprite;
    
    private void Awake()
    {
        _audioLoopVoice = GetComponentsInChildren<AudioSource>().FirstOrDefault(audioSource => audioSource.name == "Audio Loop Voice")!;
        _originalAudioMixerGroup = _audioLoopVoice.outputAudioMixerGroup;
        
        _sprite =  GetComponent<tk2dSprite>();
        
        _blackThreadState = gameObject.AddComponent<BlackThreadState>();
        _blackThreadState.extraSpriteRenderers = [];
        _blackThreadState.extraMeshRenderers = [];
        ResetBlackThreadState();
        
        _damageHero = GetComponent<DamageHero>();

        _enemyDeathEffects = GetComponent<EnemyDeathEffects>();
        _enemyDeathEffects.CorpsePrefab.AddComponent<AngelModeColorModifier>();
        
        _healthManager = GetComponent<HealthManager>();
        _healthManager.hp = 500;

        _angelModeManager = FindFirstObjectByType<AngelModeManager>(FindObjectsInactive.Include);
        _angelModeManager.ModeChange += ChangeMode;
    }

    private void ChangeMode(AngelMode mode)
    {
        ResetBlackThreadState();
        ResetDamageHero();
        
        switch (mode)
        {
            case AngelMode.Magma:
                _damageHero.damagePropertyFlags |= DamagePropertyFlags.Flame;
                break;
            case AngelMode.Muck:
                _damageHero.OnDamagedHero.AddListener(SetHeroMaggoted);
                break;
            case AngelMode.Void:
                _blackThreadState.BecomeThreadedNoSing();
                break;
        }
    }

    private void ResetBlackThreadState()
    {
        _blackThreadState.StopAllCoroutines();
        _blackThreadState.isThreaded = true;
        _blackThreadState.ResetThreaded();
        _blackThreadState.isThreaded = false;
        _audioLoopVoice.outputAudioMixerGroup = _originalAudioMixerGroup;
        _blackThreadState.SetBlackThreadAmount(0);
        _sprite.DisableKeyword("BLACKTHREAD");
    }

    private void ResetDamageHero()
    {
        _damageHero.damageDealt = 1;
        _damageHero.damagePropertyFlags = DamagePropertyFlags.None;
        _damageHero.OnDamagedHero.RemoveListener(SetHeroMaggoted);
    }

    private void SetHeroMaggoted()
    {
        HeroController.instance.SetIsMaggoted(true);
    }
}