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
    // private PlayMakerFSM _multiWounderFSM;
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
        // _blackThreadState.singFsm = gameObject.LocateMyFSM("Control");
        ResetBlackThreadState();
        
        _damageHero = GetComponent<DamageHero>();

        _enemyDeathEffects = GetComponent<EnemyDeathEffects>();
        _enemyDeathEffects.CorpsePrefab.AddComponent<AngelModeColorModifier>();
        
        _healthManager = GetComponent<HealthManager>();
        _healthManager.hp = 2500;

        if (!TryGetComponent(out _maggotOnDamage))
        {
            _maggotOnDamage = gameObject.AddComponent<HeroMaggotOnDamage>();   
        }
        
        // _multiWounderFSM = gameObject.AddComponent<PlayMakerFSM>();
        // _multiWounderFSM.Fsm = new Fsm(Gameplay.HornetMultiWounderFsmTemplate.fsm);
        // _multiWounderFSM.Init();

        _angelModeManager = FindFirstObjectByType<AngelModeManager>();
        _angelModeManager.ModeChange += ChangeMode;

        ResetAll();
    }

    private void ChangeMode(AngelMode mode)
    {
        ResetAll();
        
        switch (mode)
        {
            case AngelMode.Electric:
                // _multiWounderFSM.enabled = true;
                break;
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
        // _blackThreadState.isThreaded = true;
        // _blackThreadState.ResetThreaded();
        // _blackThreadState.isThreaded = false;
        _audioLoopVoice.outputAudioMixerGroup = _originalAudioMixerGroup;
        _blackThreadState.SetBlackThreadAmount(0);
        _sprite.DisableKeyword("BLACKTHREAD");
    }

    private void ResetDamageHero()
    {
        _damageHero.damageDealt = 1;
        _damageHero.hazardType = HazardType.ENEMY;
        _damageHero.damagePropertyFlags = DamagePropertyFlags.None;
        
        _maggotOnDamage.enabled = false;

        // _multiWounderFSM.enabled = false;
    }
}