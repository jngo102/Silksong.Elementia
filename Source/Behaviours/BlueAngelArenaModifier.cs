using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace Elementia;

internal class BlueAngelArenaModifier : MonoBehaviour
{
    internal bool Ready { get; private set; }
    
    private Dictionary<AngelMode, GameObject> _modeArenaMap = new();

    private HeroWaterController _waterController => HeroController.instance.GetComponent<HeroWaterController>();

    private const float ArenaSlideOffset = 8;

    private struct ZapClusterInfo
    {
        internal Vector3 position;
        internal CoralInfo[] coralInfos;
    }
    
    private struct CoralInfo
    {
        internal int coralIndex;
        internal Vector3 position;
        internal float rotationZ;
        internal Vector3 scale;
    }

    private struct ZapGrassOffset
    {
        internal Vector3 localPosition;
        internal float rotationZ;
    }
    
    private static ZapClusterInfo[] _zapClusterInfos = [
        new ZapClusterInfo {
            position = new Vector3(24, 7.5f, 0),
            coralInfos = [
                new CoralInfo {
                    coralIndex = 2,
                    position = new Vector3(18.652f, 8.044f, 0.153f),
                    rotationZ = 60.016f,
                    scale = new Vector3(-1.056f, 1.056f, 1.056f),
                },
                new CoralInfo {
                    coralIndex = 1,
                    position = new Vector3(20.717f, 7.196f, -0.241f),
                    rotationZ = 315,
                    scale = Vector3.one * 1.052f,
                },
                new CoralInfo {
                    coralIndex = 2,
                    position = new Vector3(20.845f, 7.615f, 0.131f),
                    rotationZ = 307.039f,
                    scale = Vector3.one * 0.972f,
                },
                new CoralInfo {
                    coralIndex = 2,
                    position = new Vector3(23.644f, 7.18f, 0.182f),
                    rotationZ = 294.753f,
                    scale = Vector3.one * 0.972f,
                },
                new CoralInfo {
                    coralIndex = 0,
                    position = new Vector3(25.174f, 6.933f, -1.3f),
                    rotationZ = 333.776f,
                    scale = Vector3.one * 1.028f,
                },
                new CoralInfo {
                    coralIndex = 1,
                    position = new Vector3(26.804f, 6.787f, -0.325f),
                    rotationZ = 336.782f,
                    scale = Vector3.one * 1.056f,
                },
            ],
        },
        new ZapClusterInfo {
            position = new Vector3(32, 7.5f, 0),
            coralInfos = [
                new CoralInfo {
                    coralIndex = 2,
                    position = new Vector3(29.982f, 7.065f, -0.691f),
                    rotationZ = 63.786f,
                    scale = new Vector3(-1.028f, 1.028f, 1.028f),
                },
                new CoralInfo {
                    coralIndex = 0,
                    position = new Vector3(31.494f, 7.189f, -0.993f),
                    rotationZ = 47.533f,
                    scale = new Vector3(-0.972f, 0.972f, 0.972f),
                },
                new CoralInfo {
                    coralIndex = 1,
                    position = new Vector3(33.4f, 7.096f, -1.28f),
                    rotationZ = 323.956f,
                    scale = Vector3.one * 0.972f,
                },
            ],
        },
        new ZapClusterInfo {
            position = new Vector3(38, 7.5f, 0),
            coralInfos = [
                new CoralInfo {
                    coralIndex = 2,
                    position = new Vector3(36.853f, 6.853f, -0.749f),
                    rotationZ = 65.247f,
                    scale = new Vector3(-1.083f, 1.083f, 1.083f),
                },
                new CoralInfo {
                    coralIndex = 0,
                    position = new Vector3(38.932f, 6.864f, -0.993f),
                    rotationZ = 344.227f,
                    scale = Vector3.one * 0.944f,
                },
                new CoralInfo {
                    coralIndex = 1,
                    position = new Vector3(40.625f, 6.745f, -1.387f),
                    rotationZ = 324.753f,
                    scale = Vector3.one * 1.156f,
                },
            ],
        },
        new ZapClusterInfo {
            position = new Vector3(46, 7.5f, 0),
            coralInfos = [
                new CoralInfo {
                    coralIndex = 1,
                    position = new Vector3(44.624f, 6.965f, -0.636f),
                    rotationZ = 31.644f,
                    scale = new Vector3(-0.972f, 0.972f, 0.972f),
                },
                new CoralInfo {
                    coralIndex = 1,
                    position = new Vector3(48.072f, 7.258f, -1.387f),
                    rotationZ = 345.773f,
                    scale = Vector3.one * 1.056f,
                },
                new CoralInfo {
                    coralIndex = 2,
                    position = new Vector3(48.125f, 7.692f, -0.271f),
                    rotationZ = 355.052f,
                    scale = Vector3.one * 0.944f,
                },
            ],
        },
    ];
    private static string[] _coralPrefabNames = [
        "pink-coral_set_0003_1 (3)",
        "pink-coral_set_0003_1 (2)",
        "pink-coral_set_0003_1 (4)",
    ];
    private static ZapGrassOffset[][] _zapGrassOffsets = [
        [
            new ZapGrassOffset { localPosition = new Vector2(-1.2f, -0.719f), rotationZ = 220.0f },
            new ZapGrassOffset { localPosition = new Vector2(.976f, 0.707f), rotationZ = 200.0f },
        ],
        [
            new ZapGrassOffset { localPosition = new Vector2(-1.728f, -0.286f), rotationZ = 230.0f },
            new ZapGrassOffset { localPosition = new Vector2(-0.412f, -0.206f), rotationZ = 220.0f },
            new ZapGrassOffset { localPosition = new Vector2(0.324f, 0.738f), rotationZ = 200.0f },
            new ZapGrassOffset { localPosition = new Vector2(1.169f, 1.614f), rotationZ = 180.0f },
        ],
        [
            new ZapGrassOffset { localPosition = new Vector2(-0.878f, 0.146f), rotationZ = 240.0f },
            new ZapGrassOffset { localPosition = new Vector2(0.243f, 0.995f), rotationZ = 205.0f },
        ]
    ];
    private const int NumJellyZaps = 6;
    internal GameObject JellyZapsParent;

    private const int NumDrifters = 4;
    internal GameObject DriftersParent;
    private FrostSpeedProfile _frostSpeedProfile;

    private const string AbyssTendrilDamageEventName = "ABYSS TENDRIL DAMAGE";
    private const string LavaDeathEventName = "LAVA DEATH";
    private const string ZapDamageEventName = "ZAP DAMAGE";
    private const string BossDefeatedEventName =  "BOSS DEFEATED";
    
    private static Vector3[] _maggotPositions = [
        new Vector3(30.035f, 7.778f, 1.029f),
        new Vector3(23.045f, 7.939f, 0.01f),
        new Vector3(26.712f, 7.917f, -2.774f),
        new Vector3(42.744f, 7.653f, 1.219f),
        new Vector3(39.399f, 7.55f, -2.96f),
        new Vector3(36.339f, 7.824f, -0.85f),
        new Vector3(20.689f, 7.709f, -2.575f),
        new Vector3(32.722f, 7.74f, -1.009f),
        new Vector3(45.103f, 7.91f, 2.318f),
        new Vector3(47.901f, 7.523f, 0.803f),
        new Vector3(45.681f, 7.762f, -1.459f),
    ];

    private AngelModeManager _angelModeManager;

    private void Awake()
    {
        _angelModeManager =  FindFirstObjectByType<AngelModeManager>();
        _angelModeManager.ModeChange += ChangeMode;
    }

    private IEnumerator Start()
    {
        yield return new WaitUntil(() => AssetManager.IsLoaded);

        ModifyExistingArena();
        StartCoroutine(PreloadRapidShots());
        StartCoroutine(PreloadDeathMainBody());

        AddElectricArena();
        AddIceArena();
        AddMagmaArena();
        AddMuckArena();
        AddVoidArena();
        AddPlasmiumArena();

        Ready = true;
    }

    internal void ChangeMode(AngelMode newMode)
    {
        if (SceneManager.GetActiveScene().name != "Bay_Cave_10") return;
        
        GameManager.instance.StartCoroutine(ChangeModeRoutine(newMode));
    }

    private IEnumerator ChangeModeRoutine(AngelMode newMode)
    {
        switch (newMode)
        {
            case AngelMode.Ice:
                ActivateIceArena();
                break;
            case AngelMode.Magma:
                ChangeSplashes(isLava: true);
                DeactivateIceArena();
                break;
            default:
                ChangeSplashes(isLava: false);
                DeactivateIceArena();
                break;
        }
        
        _waterController.ExitWaterRegionIfInside();
        foreach (var (mode, arena) in _modeArenaMap)
        {
            if (mode == newMode)
            {
                iTween.MoveTo(arena, Vector3.zero, AngelModeManager.LerpDuration);
                arena.SetActive(true);
            } 
            else
            {
                iTween.MoveTo(arena, Vector3.down * ArenaSlideOffset, AngelModeManager.LerpDuration);
            }
        }

        yield return new WaitForSeconds(AngelModeManager.LerpDuration);

        foreach (var (mode, arena) in _modeArenaMap)
        {
            if (mode != newMode)
            {
                arena.SetActive(false);
            }
        }
    }

    private void ActivateIceArena()
    {
        GameManager.instance.sm.frostSpeed = _frostSpeedProfile;
    }

    private void DeactivateIceArena()
    {
        GameManager.instance.sm.frostSpeed = null;
    }

    private void ChangeSplashes(bool isLava)
    {
        foreach (var dropPlatCtrlFSM in GameObject.Find("Drop Plat Control").GetComponentsInChildren<PlayMakerFSM>()
                     .Where(fsm => Regex.IsMatch(fsm.name, "^Drop Plat [A-E]$") && fsm.FsmName == "Control"))
        {
            GameObject ptSplash;
            AudioClip splashAudio;
            if (isLava)
            {
                splashAudio = AssetManager.Get<AudioClip>("enemy_death_in_lava");
                ptSplash = dropPlatCtrlFSM.transform.Find("LavaSplash").gameObject;
            } 
            else
            {
                splashAudio = _bigSplashAudio;
                ptSplash = dropPlatCtrlFSM.transform.Find("Pt Splash").gameObject;
            }
            dropPlatCtrlFSM.GetGameObjectVariable("Pt Splash").Value = ptSplash;
            dropPlatCtrlFSM.GetFirstActionOfType<PlayAudioEvent>("Splash")?.audioClip.Value = splashAudio;
        }
    }

    private void ModifyExistingArena()
    {
        AddPtLavaSplashToDropPlats();
        SetRespawnPlatform();
        CancelLensGrabWhileRespawning();
    }

    private IEnumerator PreloadRapidShots()
    {
        var rapidShotControlObj = GameObject.Find("RapidShot Control");
        var rapidShotCtrlFSMs = rapidShotControlObj.GetComponentsInChildren<PlayMakerFSM>(true).Where(fsm =>
            Regex.IsMatch(fsm.name, "^RapidShot [A-D]$") && fsm.FsmName == "Control");
        var rapidShotAnims = new List<Animator>();
        foreach (PlayMakerFSM ctrlFSM in rapidShotCtrlFSMs)
        {
            var angelRapidShot = ctrlFSM.transform.Find("Angel_Rapid_Shot");
            var animator = angelRapidShot.GetComponent<Animator>();
            rapidShotAnims.Add(animator);
            var camCtrlAnimEvents = angelRapidShot.GetComponent<CameraControlAnimationEvents>();
            camCtrlAnimEvents.enabled = false;
            ctrlFSM.SendEvent("FIRE");
        }

        yield return new WaitUntil(() => rapidShotAnims.All(anim => anim.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1));
    }

    private IEnumerator PreloadDeathMainBody()
    {
        var mainBodyBodyDepartObj = GameObject.Find("Boss Scene/Angel Main Body Depart Activator").transform.Find("Angel_Main_Body_Depart");
        var animator = mainBodyBodyDepartObj.GetComponent<Animator>();
        var camCtrlAnimEvents = mainBodyBodyDepartObj.GetComponent<CameraControlAnimationEvents>();
        camCtrlAnimEvents.enabled = false;
        var playRandomAudioEvent = mainBodyBodyDepartObj.GetComponent<PlayRandomAudioEvent>();
        playRandomAudioEvent.enabled = false;
        EventRegister.SendEvent("MAIN BODY DEPART");

        yield return new WaitUntil(() => animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1);
        
        mainBodyBodyDepartObj.gameObject.SetActive(false);
        camCtrlAnimEvents.enabled = true;
        playRandomAudioEvent.enabled = true;
    }

    private AudioClip _bigSplashAudio;
    
    private void AddPtLavaSplashToDropPlats()
    {
        foreach (Transform child in GameObject.Find("Drop Plat Control").transform)
        {
            if (!Regex.IsMatch(child.name, "^Drop Plat [A-E]$")) continue;

            if (!_bigSplashAudio)
            {
                _bigSplashAudio = child.gameObject.LocateMyFSM("Control").GetFirstActionOfType<PlayAudioEvent>("Splash")?.audioClip.Value as AudioClip;
            }
            
            var lavaSplashParent = new GameObject("LavaSplash");
            lavaSplashParent.transform.SetParent(child);
            lavaSplashParent.transform.localPosition = Vector3.zero;
            var ptLavaSplash = Instantiate(AssetManager.Get<GameObject>("Pt LavaSplash"), lavaSplashParent.transform);
            ptLavaSplash.transform.SetLocalPositionY(-2);
        }
    }
    
    private void SetRespawnPlatform()
    {
        var respawnPlat = GameObject.Find("Drop Plat C");
        PlayMakerFSM platCtrlFSM = respawnPlat.LocateMyFSM("Control");

        var platAEvent = "PLATFORM A";
        var platBEvent = "PLATFORM B";
        var sinkEvent = "SINK";

        FsmBool dropANextBoolVar = platCtrlFSM.GetBoolVariable("Drop A Next");
        FsmBool keepFloatingAfterRespawnBoolVar = platCtrlFSM.GetBoolVariable("Keep Floating After Respawn");
        FsmBool noneBoolVar = platCtrlFSM.AddBoolVariable(string.Empty);

        var noneEvent = FsmEvent.GetFsmEvent(string.Empty);
        
        FsmGameObject fallingPlatObjVar = platCtrlFSM.GetGameObjectVariable("Platform Falling");
        FsmGameObject floatingPlatObjVar = platCtrlFSM.GetGameObjectVariable("Platform Floating");
        var floatingPlatOwner = new FsmOwnerDefault {
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
            gameObject = floatingPlatObjVar,
        };
        FsmGameObject platformAObjVar = platCtrlFSM.GetGameObjectVariable("Platform A");
        FsmGameObject platformBObjVar = platCtrlFSM.GetGameObjectVariable("Platform B");
        FsmGameObject ptBreakObjVar = platCtrlFSM.GetGameObjectVariable("Pt Break");
        var ptBreakOwner = new FsmOwnerDefault {
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
            gameObject = ptBreakObjVar,
        };

        FsmVector3 ptBreakOrigPosVec3Var = platCtrlFSM.AddVector3Variable("Pt Break Orig Pos");
        
        FsmState dropAnticState = platCtrlFSM.GetState("Drop Antic")!;
        FsmState dropAnticAndSinkState = platCtrlFSM.GetState("Drop Antic & Sink")!;
        FsmState dropState = platCtrlFSM.GetState("Drop")!;
        FsmState inactiveState = platCtrlFSM.GetState("Inactive")!;
        inactiveState.AddActions(
            new SetBoolValue {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                boolValue = false,
                everyFrame = false,
            }
        );
        FsmState initState = platCtrlFSM.GetState("Init")!;
        initState.AddActions(
            new GetPosition {
                gameObject = ptBreakOwner,
                vector = ptBreakOrigPosVec3Var,
                space = Space.World,
                everyFrame = false,
            }
        );
        FsmState bubbleUpState = platCtrlFSM.GetState("Bubble Up")!;
        FsmState splashState = platCtrlFSM.GetState("Splash")!;
        FsmState splashAwayState = platCtrlFSM.GetState("Splash Away")!;
        
        FsmState checkNextDropPlatState = platCtrlFSM.AddState("Check Next Drop Plat");
        checkNextDropPlatState.Position = new Rect(inactiveState.Position.position + Vector2.right * 800, new Vector2(inactiveState.Position.width * 1.5f, inactiveState.Position.height));
        
        checkNextDropPlatState.AddActions(
            new BoolTest {
                boolVariable = dropANextBoolVar,
                isTrue = FsmEvent.GetFsmEvent(platBEvent),
                isFalse = FsmEvent.GetFsmEvent(platAEvent),
                everyFrame = false,
            }
        );
        
        FsmState setPlatAFloatingState = platCtrlFSM.AddState("Set Plat A Floating");
        setPlatAFloatingState.Position = new Rect(checkNextDropPlatState.Position.position + new Vector2(-100, 100), splashState.Position.size);
        setPlatAFloatingState.AddActions(
            new SetGameObject {
                variable = floatingPlatObjVar,
                gameObject = platformAObjVar,
                everyFrame = false,
            }
        );
        checkNextDropPlatState.AddTransition(platAEvent, setPlatAFloatingState.Name);

        FsmState setPlatBFloatingState = platCtrlFSM.CopyState(setPlatAFloatingState.Name, "Set Plat B Floating");
        setPlatBFloatingState.Position = new Rect(setPlatAFloatingState.Position.position + Vector2.right * 200, setPlatAFloatingState.Position.size);
        setPlatBFloatingState.GetFirstActionOfType<SetGameObject>()?.gameObject = platformBObjVar;
        checkNextDropPlatState.AddTransition(platBEvent, setPlatBFloatingState.Name);

        FsmFloat posYActive = platCtrlFSM.GetFloatVariable("Pos Y Active");

        FsmState respawnPlatRiseState = platCtrlFSM.CopyState(bubbleUpState.Name, "Respawn Plat Rise");
        respawnPlatRiseState.Position = new Rect(checkNextDropPlatState.Position.position + Vector2.up * 200, splashState.Position.size);
        var setPos2DAction = respawnPlatRiseState.GetAction<SetPosition2d>(2);
        setPos2DAction?.gameObject.GameObject = floatingPlatObjVar;
        setPos2DAction?.y.Value = -4;
        respawnPlatRiseState.GetAction<ActivateGameObject>(3)?.gameObject.GameObject = floatingPlatObjVar;
        respawnPlatRiseState.GetAction<FindNamedChild>(4)?.gameObject.GameObject = floatingPlatObjVar;
        respawnPlatRiseState.GetAction<FindNamedChild>(8)?.gameObject.GameObject = floatingPlatObjVar;
        var animYPosToState = respawnPlatRiseState.GetAction<AnimateYPositionTo>(10);
        animYPosToState?.GameObject.GameObject = floatingPlatObjVar;
        animYPosToState?.time.Value = 0.5f;
        respawnPlatRiseState.RemoveFirstActionOfType<Wait>();
        respawnPlatRiseState.RemoveFirstActionOfType<SetGameObject>();
        respawnPlatRiseState.InsertActions(0,
            new SetGameObject {
                variable = fallingPlatObjVar,
                gameObject = null,
                everyFrame = false,
            },
            new FadeNestedFadeGroup {
                Target = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = respawnPlat.transform.Find("Dust Field").gameObject,
                },
                ToAlpha = 0,
                FadeTime = 0.5f,
            },
            new BoolTest {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                isTrue = FsmEvent.Finished,
                isFalse = FsmEvent.GetFsmEvent(string.Empty),
                everyFrame = false,
            }
        );
        setPlatAFloatingState.AddTransition(FsmEvent.Finished.Name, respawnPlatRiseState.Name);
        setPlatBFloatingState.AddTransition(FsmEvent.Finished.Name, respawnPlatRiseState.Name);
        
        var setRespawnState = platCtrlFSM.AddState("Set Respawn");
        setRespawnState.Position = new Rect(respawnPlatRiseState.Position.position + Vector2.up * 100, inactiveState.Position.size);
        setRespawnState.AddActions(
            new SetHazardRespawn {
                hazardRespawnMarker = platCtrlFSM.GetComponentInChildren<HazardRespawnMarker>(true).gameObject,
            },
            new SetPosition2d {
                gameObject = floatingPlatOwner,
                vector = Vector2.zero,
                x = 0,
                y = posYActive,
                space = Space.Self,
                everyFrame = false,
                lateUpdate = false,
            }
        );
        respawnPlatRiseState.RemoveTransition("PEARL COLLECTED");
        respawnPlatRiseState.AddTransition(FsmEvent.Finished.Name, setRespawnState.Name);

        FsmBool isHeroRecoilingBoolVar = platCtrlFSM.AddBoolVariable("Is Hero Recoiling");
        FsmBool isHeroHazardDeathBoolVar = platCtrlFSM.AddBoolVariable("Is Hero Hazard Death");
        FsmBool isHeroHazardRespawningBoolVar = platCtrlFSM.AddBoolVariable("Is Hero Hazard Respawning");

        FsmState waitBufferState = platCtrlFSM.AddState("Wait Buffer");
        waitBufferState.Position = new Rect(setRespawnState.Position.position + Vector2.up * 100, setRespawnState.Position.size);
        waitBufferState.AddActions(
            new Wait {
                time = 1,
                finishEvent = FsmEvent.Finished,
            }
        );
        setRespawnState.AddTransition(FsmEvent.Finished.Name, waitBufferState.Name);
        
        FsmState waitUntilRespawnCompleteState = platCtrlFSM.AddState("Wait Until Respawn Complete");
        waitUntilRespawnCompleteState.Position = new Rect(waitBufferState.Position.position + Vector2.up * 100, waitBufferState.Position.size);
        waitUntilRespawnCompleteState.AddActions(
            new GetHeroCStateEvent {
                VariableName = nameof(HeroControllerStates.recoiling),
                StoreValue = isHeroRecoilingBoolVar,
                TrueEvent = noneEvent,
                FalseEvent = noneEvent,
                EveryFrame = true,
            },
            new GetHeroCStateEvent {
                VariableName = nameof(HeroControllerStates.hazardDeath),
                StoreValue = isHeroHazardDeathBoolVar,
                TrueEvent = noneEvent,
                FalseEvent = noneEvent,
                EveryFrame = true,
            },
            new GetHeroCStateEvent {
                VariableName = nameof(HeroControllerStates.hazardRespawning),
                StoreValue = isHeroHazardRespawningBoolVar,
                TrueEvent = noneEvent,
                FalseEvent = noneEvent,
                EveryFrame = true,
            },
            new BoolNoneTrue {
                boolVariables = [isHeroRecoilingBoolVar, isHeroHazardDeathBoolVar, isHeroHazardRespawningBoolVar],
                sendEvent = FsmEvent.Finished,
                storeResult = noneBoolVar,
                everyFrame = true,
            }
        );
        waitUntilRespawnCompleteState.AddTransition(AbyssTendrilDamageEventName, setRespawnState.Name);
        waitUntilRespawnCompleteState.AddTransition(ZapDamageEventName, setRespawnState.Name);
        waitUntilRespawnCompleteState.AddTransition(LavaDeathEventName, setRespawnState.Name);
        waitBufferState.AddTransition(FsmEvent.Finished.Name, waitUntilRespawnCompleteState.Name);
        
        FsmState respawnGraceWaitState = platCtrlFSM.AddState("Respawn Grace Wait");
        respawnGraceWaitState.Position = new Rect(waitUntilRespawnCompleteState.Position.position + Vector2.up * 200, waitUntilRespawnCompleteState.Position.size);
        respawnGraceWaitState.AddActions(
            new Wait {
                time = 0.25f,
                finishEvent = FsmEvent.Finished,
            }
        );
        respawnGraceWaitState.AddTransition(AbyssTendrilDamageEventName, setRespawnState.Name);
        respawnGraceWaitState.AddTransition(ZapDamageEventName, setRespawnState.Name);
        respawnGraceWaitState.AddTransition(LavaDeathEventName, setRespawnState.Name);
        waitUntilRespawnCompleteState.AddTransition(FsmEvent.Finished.Name, respawnGraceWaitState.Name);
        
        FsmState checkShouldSinkState = platCtrlFSM.AddState("Check Should Sink");
        checkShouldSinkState.Position = new Rect(respawnGraceWaitState.Position.position + Vector2.up * 150, respawnGraceWaitState.Position.size);
        checkShouldSinkState.AddActions(
            new SetPosition {
                gameObject = ptBreakOwner,
                vector = ptBreakOrigPosVec3Var,
                x = 0,
                y = 0,
                z = 0,
                space = Space.World,
                everyFrame = false,
                lateUpdate = false,
            },
            new BoolTest {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                isTrue = FsmEvent.Finished,
                isFalse = FsmEvent.GetFsmEvent(sinkEvent),
                everyFrame = false,
            }
        );
        respawnGraceWaitState.AddTransition(FsmEvent.Finished.Name, checkShouldSinkState.Name);
        
        FsmState sinkAnticState = platCtrlFSM.AddState("Sink Antic");
        sinkAnticState.Position = new Rect(checkShouldSinkState.Position.position + new Vector2(200, 100), setRespawnState.Position.size);
        sinkAnticState.AddActions(
            new SetBoolValue {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                boolValue = false,
                everyFrame = false,
            },
            new ObjectJitterLocal {
                gameObject = floatingPlatOwner,
                x = 0.125f,
                y = 0.125f,
                z = 0,
                resetPosOnStateExit = true,
                limitFps = Mathf.Infinity,
            },
            new Wait {
                time = 1,
                finishEvent = FsmEvent.Finished,
            }
        );
        sinkAnticState.AddTransition(FsmEvent.Finished.Name, splashAwayState.Name);
        sinkAnticState.AddTransition(AbyssTendrilDamageEventName, setRespawnState.Name);
        sinkAnticState.AddTransition(ZapDamageEventName, setRespawnState.Name);
        sinkAnticState.AddTransition(LavaDeathEventName, setRespawnState.Name);
        checkShouldSinkState.AddTransition(sinkEvent, sinkAnticState.Name);
        
        // Identical events and transitions to "Splash" state without any of the effects or tweens 
        FsmState stayFloatingState = platCtrlFSM.CopyState("Splash", "Stay Floating");
        stayFloatingState.Position = new Rect(checkShouldSinkState.Position.position + new Vector2(-200, 100), setRespawnState.Position.size);
        stayFloatingState.Actions = [
            new SetBoolValue {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                boolValue = false,
                everyFrame = false,
            },
            stayFloatingState.Actions.Last(),
        ];
        stayFloatingState.AddTransition(AbyssTendrilDamageEventName, checkNextDropPlatState.Name);
        stayFloatingState.AddTransition(LavaDeathEventName, checkNextDropPlatState.Name);
        stayFloatingState.AddTransition(ZapDamageEventName, checkNextDropPlatState.Name);
        checkShouldSinkState.AddTransition(FsmEvent.Finished.Name, stayFloatingState.Name);
        
        FsmState forceFloatingState = platCtrlFSM.AddState("Force Floating");
        forceFloatingState.Position = new Rect(waitBufferState.Position.position + Vector2.right * 300, waitBufferState.Position.size);
        forceFloatingState.AddActions(
            new SetBoolValue {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                boolValue = true,
                everyFrame = false,
            }
        );
        forceFloatingState.AddTransition(FsmEvent.Finished.Name, checkNextDropPlatState.Name);
        respawnPlatRiseState.AddTransition(BossDefeatedEventName, forceFloatingState.Name);
        waitBufferState.AddTransition(BossDefeatedEventName, forceFloatingState.Name);
        waitUntilRespawnCompleteState.AddTransition(BossDefeatedEventName, forceFloatingState.Name);
        respawnGraceWaitState.AddTransition(BossDefeatedEventName,  forceFloatingState.Name);
        sinkAnticState.AddTransition(BossDefeatedEventName,  forceFloatingState.Name);

        FsmState breakFallingPlatState = platCtrlFSM.CopyState("Break", "Break Falling Plat");
        breakFallingPlatState.Position = new Rect(dropAnticAndSinkState.Position.position + Vector2.right * 200, dropAnticAndSinkState.Position.size);
        // Change disable floating platform to disable falling platform
        breakFallingPlatState.GetAction<ActivateGameObject>(0)?.gameObject.GameObject = fallingPlatObjVar;
        breakFallingPlatState.GetAction<FindNamedChild>(1)?.gameObject.GameObject = fallingPlatObjVar;
        breakFallingPlatState.GetAction<SetPosition2d>(3)?.gameObject.GameObject = fallingPlatObjVar;
        
        breakFallingPlatState.InsertActions(0,
            new SetPositionToObject {
                gameObject = ptBreakOwner,
                targetObject = fallingPlatObjVar,
                xOffset = 0,
                yOffset = 0,
                zOffset = 0,
                overrideZ = 0,
                everyFrame = false, 
            }
        );
        
        dropState.AddTransition(AbyssTendrilDamageEventName, breakFallingPlatState.Name);
        dropState.AddTransition(ZapDamageEventName, breakFallingPlatState.Name);
        dropState.AddTransition(LavaDeathEventName, breakFallingPlatState.Name);
        breakFallingPlatState.ChangeTransition(FsmEvent.Finished.Name, checkNextDropPlatState.Name);
        
        dropAnticState.AddTransition(AbyssTendrilDamageEventName, checkNextDropPlatState.Name);
        dropAnticAndSinkState.AddTransition(AbyssTendrilDamageEventName, checkNextDropPlatState.Name);
        inactiveState.AddTransition(AbyssTendrilDamageEventName, checkNextDropPlatState.Name);
        splashState.AddTransition(AbyssTendrilDamageEventName, setRespawnState.Name);
        splashAwayState.AddTransition(AbyssTendrilDamageEventName, checkNextDropPlatState.Name);
        
        dropAnticState.AddTransition(ZapDamageEventName, checkNextDropPlatState.Name);
        dropAnticAndSinkState.AddTransition(ZapDamageEventName, checkNextDropPlatState.Name);
        inactiveState.AddTransition(ZapDamageEventName, checkNextDropPlatState.Name);
        splashState.AddTransition(ZapDamageEventName, setRespawnState.Name);
        splashAwayState.AddTransition(ZapDamageEventName, checkNextDropPlatState.Name);
        
        dropAnticState.AddTransition(LavaDeathEventName, checkNextDropPlatState.Name);
        dropAnticAndSinkState.AddTransition(LavaDeathEventName, checkNextDropPlatState.Name);
        inactiveState.AddTransition(LavaDeathEventName, checkNextDropPlatState.Name);
        splashState.AddTransition(LavaDeathEventName, setRespawnState.Name);
        splashAwayState.AddTransition(LavaDeathEventName, checkNextDropPlatState.Name);
        
        // Make respawn platform not sink away if it was already floating
        platCtrlFSM.InsertAction(splashState.Name,
            new SetBoolValue {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                boolValue = true,
                everyFrame = false,
            },
        0);

        EventRegister.GetRegisterGuaranteed(respawnPlat, AbyssTendrilDamageEventName);
        EventRegister.GetRegisterGuaranteed(respawnPlat, ZapDamageEventName);
        EventRegister.GetRegisterGuaranteed(respawnPlat, LavaDeathEventName);
    }
    
    private void CancelLensGrabWhileRespawning()
    {
        var noneEvent = FsmEvent.GetFsmEvent(string.Empty);
        var cancelLensGrabEvent = "CANCEL LENS GRAB";
        
        foreach (var lensGrabFsm in FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .Where(fsm => fsm.name.Contains("Angel_Lense_Grab")))
        {
            FsmBool isHeroRecoilingBoolVar = lensGrabFsm.AddBoolVariable("Is Hero Recoiling");
            FsmBool isHeroHazardDeathBoolVar = lensGrabFsm.AddBoolVariable("Is Hero Hazard Death");
            FsmBool isHeroHazardRespawningBoolVar = lensGrabFsm.AddBoolVariable("Is Hero Hazard Respawning");
            FsmBool noneBoolVar = lensGrabFsm.AddBoolVariable("None");
            foreach (var state in lensGrabFsm.FsmStates)
            {
                foreach (var t in state.Transitions)
                {
                    if (t.EventName == "BOSS STUNNED")
                    {
                        state.InsertActions(0,
                            new GetHeroCStateEvent {
                                VariableName = nameof(HeroControllerStates.hazardDeath),
                                StoreValue = isHeroHazardDeathBoolVar,
                                TrueEvent = noneEvent,
                                FalseEvent = noneEvent,
                                EveryFrame = true,
                            },
                            new GetHeroCStateEvent {
                                VariableName = nameof(HeroControllerStates.hazardRespawning),
                                StoreValue = isHeroHazardRespawningBoolVar,
                                TrueEvent = noneEvent,
                                FalseEvent = noneEvent,
                                EveryFrame = true,
                            },
                            new BoolAnyTrue {
                                boolVariables = [isHeroRecoilingBoolVar, isHeroHazardDeathBoolVar, isHeroHazardRespawningBoolVar],
                                sendEvent = FsmEvent.GetFsmEvent(cancelLensGrabEvent),
                                storeResult = noneBoolVar,
                                everyFrame = true,
                            }
                        );
                        state.AddTransition(cancelLensGrabEvent, t.ToState);
                    }
                }
            }
        }
    }

    private void AddElectricArena()
    {
        var electricParent = new GameObject("Electric Parent");
        
        Instantiate(GameObject.Find("Surface Water Region Control"), electricParent.transform);

        #region Zap grass setup
        var audioZapAtmos = Instantiate(AssetManager.Get<GameObject>("Audio Zap Atmos"), electricParent.transform);
        audioZapAtmos.transform.position = new Vector2(ArenaInfo.CenterX, ArenaInfo.BottomY);

        var zapGrassClusterPrefab = AssetManager.Get<GameObject>("Zap Grass Cluster (1)");
        var zapGrassPrefab = AssetManager.Get<GameObject>("Grass L");
        
        foreach (ZapClusterInfo zapClusterInfo in _zapClusterInfos)
        {
            var zapGrassClusterObj = Instantiate(zapGrassClusterPrefab, electricParent.transform);
            zapGrassClusterObj.transform.position = zapClusterInfo.position;
            var zapGrassCluster = zapGrassClusterObj.GetComponent<ZapGrassCluster>();
            // Destroy existing grass so we can instantiate and position our own
            Transform[] grassParents = [zapGrassCluster.grassL, zapGrassCluster.grassR];
            foreach (Transform grassParent in grassParents)
            {
                foreach (Transform childGrass in grassParent)
                {
                    Destroy(childGrass.gameObject);
                }
            }
            
            foreach (var coralInfo in zapClusterInfo.coralInfos)
            {
                string coralPrefabName = _coralPrefabNames[coralInfo.coralIndex];
                var pinkCoral = Instantiate(AssetManager.Get<GameObject>(coralPrefabName), electricParent.transform);
                pinkCoral.transform.position = coralInfo.position;
                pinkCoral.transform.SetRotationZ(coralInfo.rotationZ);
                pinkCoral.transform.localScale = coralInfo.scale;
                foreach (var grassOffset in _zapGrassOffsets[coralInfo.coralIndex]) {
                    var zapGrassObj = Instantiate(zapGrassPrefab, pinkCoral.transform);
                    zapGrassObj.transform.SetLocalPositionAndRotation(grassOffset.localPosition, Quaternion.identity);
                    var grassParent = grassParents[Random.Range(0, grassParents.Length - 1)];
                    zapGrassObj.transform.SetLocalRotation2D(grassOffset.rotationZ);
                    zapGrassObj.transform.SetParent(grassParent, true);
                }
            }
        }
        
        Instantiate(AssetManager.Get<GameObject>("Zap Death Pool"), electricParent.transform);
        var zapHazardCollider =  Instantiate(AssetManager.Get<GameObject>("Zap Hazard Collider"), electricParent.transform);
        zapHazardCollider.transform.SetPosition2D(ArenaInfo.CenterX, ArenaInfo.BottomY + 4);
        zapHazardCollider.transform.SetScaleMatching(1);
        zapHazardCollider.transform.SetRotationZ(0);
        var hazardCol = zapHazardCollider.GetComponent<PolygonCollider2D>();
        hazardCol.points = [
            new Vector2(-16, -4),
            new Vector2(-16, -8),
            new Vector2(20, -8),
            new Vector2(20, -4),
            new Vector2(12, -5),
            new Vector2(-10, -5),
        ];

        void SendZapDamageEvent()
        {
            EventRegister.SendEvent(ZapDamageEventName);
        }
        
        zapHazardCollider.GetComponent<DamageHero>().OnDamagedHero.AddListener(SendZapDamageEvent);
        #endregion
        
        #region Mega jelly zap setup
        var megaJellyZapPrefab = AssetManager.Get<GameObject>("Mega Jelly Zap");
        float startX = ArenaInfo.LeftX + 4;
        float endX = ArenaInfo.RightX - 4;
        float startY = ArenaInfo.BottomY + 3;
        float endY = ArenaInfo.TopY - 8;
        JellyZapsParent = new GameObject("Jelly Zaps Parent");
        float deltaX = (endX - startX) / (NumJellyZaps - 1);
        for (int jellyZapIndex = 0; jellyZapIndex < NumJellyZaps; jellyZapIndex++)
        {
            float posX = startX + jellyZapIndex * deltaX;
            float posY = jellyZapIndex % 2 == 0 ? startY : endY;
            var megaJellyZap = Instantiate(megaJellyZapPrefab, JellyZapsParent.transform);
            megaJellyZap?.transform.SetPosition2D(posX, posY);
        }
        #endregion
        
        AddElementalArena(AngelMode.Electric, electricParent);
    }

    private void AddIceArena()
    {
        var iceParent = new GameObject("Ice Parent");
        var iceWater = Instantiate(AssetManager.Get<GameObject>("Water"), iceParent.transform);
        iceWater?.transform.position = new Vector3(-80, 54.38f, -6.64f);
        iceWater?.transform.Find("water_components_short_simple (1)").SetPosition3D(163.96f, 6.78f, 0.68f);
        
        _frostSpeedProfile = ScriptableObject.CreateInstance<FrostSpeedProfile>();
        _frostSpeedProfile.frostSpeed = 7;

        DriftersParent = new GameObject("Drifters Parent");
        var crystalDrifterPrefab = AssetManager.Get<GameObject>("Crystal Drifter");
        float startX = ArenaInfo.LeftX + 4;
        float endX = ArenaInfo.RightX - 4;
        float startY = ArenaInfo.BottomY + 3;
        float endY = ArenaInfo.TopY - 8;
        float deltaX = (endX - startX) / (NumDrifters - 1);
        for (int i = 0; i < NumDrifters; i++)
        {
            float posX = startX + i * deltaX;
            float posY = i % 2 == 0 ? startY : endY;
            var crystalDrifter = Instantiate(crystalDrifterPrefab, DriftersParent.transform);
            crystalDrifter?.transform.SetPosition2D(posX, posY);
            crystalDrifter?.AddComponent<CrystalDrifter>();
        }
        
        AddElementalArena(AngelMode.Ice, iceParent);
    }

    private void AddMagmaArena()
    {
        var magmaParent = new GameObject("Magma Parent");
        var heatPlaneObj = Instantiate(AssetManager.Get<GameObject>("HeatPlane"), magmaParent.transform);
        heatPlaneObj.transform.position = Vector2.zero;
        var lavaBoxObj = Instantiate(AssetManager.Get<GameObject>("Lava Box"), magmaParent.transform);
        lavaBoxObj.transform.position = new Vector2(32.18f, 8.9f);
        var lavaHaze = Instantiate(AssetManager.Get<GameObject>("lava haze"), magmaParent.transform);
        lavaHaze.transform.position = new Vector2(32.18f, 8.9f);
        lavaHaze.transform.localScale = new Vector3(100, 2, 1);
        var lavaHazeRenderer = lavaHaze.GetComponent<SpriteRenderer>();
        lavaHazeRenderer.color = new Color(lavaHazeRenderer.color.r, lavaHazeRenderer.color.g, lavaHazeRenderer.color.b, 0.5f);
        var lavaSet = Instantiate(AssetManager.Get<GameObject>("lava_set"), magmaParent.transform);
        lavaSet.transform.position = new Vector2(38.22f, 7.5f);

        AddElementalArena(AngelMode.Magma, magmaParent);
    }

    private void AddMuckArena()
    {
        var muckParent = new GameObject("Muck Parent");
        var audioSwampWater = Instantiate(AssetManager.Get<GameObject>("Audio Swamp Water"), muckParent.transform);
        audioSwampWater.transform.SetPosition2D(ArenaInfo.CenterX, ArenaInfo.BottomY);
        var swampWaterSet = Instantiate(AssetManager.Get<GameObject>("swamp_water_set (8)"), muckParent.transform);
        swampWaterSet.transform.position = new Vector3(34.33f, 8.3f, -3);
        swampWaterSet.transform.Find("acid_top_version_03_030 (18)").SetPosition3D(45.96f, 8.35f, -0.54f);
        swampWaterSet.transform.SetScaleX(1);
        var surfaceWaterRegionObj = Instantiate(AssetManager.Get<GameObject>("Surface Water Region (3)"), muckParent.transform);
        surfaceWaterRegionObj.transform.SetPosition2D(36, 8.1f);
        surfaceWaterRegionObj.transform.SetScaleX(0.25f);
        
        var swampMaggotsPrefab = AssetManager.Get<GameObject>("swamp_maggot_animated0000 (19)");
        foreach (Vector3 maggotPos in _maggotPositions)
        {
            var swampMaggots = Instantiate(swampMaggotsPrefab, muckParent.transform);
            swampMaggots.transform.position = maggotPos;
        }

        AddElementalArena(AngelMode.Muck, muckParent);
    }

    private void AddPlasmiumArena()
    {
        var plasmiumParent = new GameObject("Plasmium Parent");
        var surfaceWaterRegionCtrlObj = GameObject.Find("Surface Water Region Control");
        surfaceWaterRegionCtrlObj.transform.SetParent(plasmiumParent.transform);
        var defaultWaterParentObj = GameObject.Find("Angel Room Fade-in");
        foreach (var child in defaultWaterParentObj.GetComponentsInChildren<Transform>()
                     .Where(child => child.name.Contains("acid_top_version") || child.name.Contains("water_fog")))
        {
            child.SetParent(plasmiumParent.transform);
        }

        AddElementalArena(AngelMode.Plasmium, plasmiumParent);
    }

    private void AddVoidArena()
    {
        var voidParent = new GameObject("Void Parent");
        var blackWaterObj = Instantiate(AssetManager.Get<GameObject>("abyss_black-water"), voidParent.transform);
        blackWaterObj?.transform.SetPosition2D(35.12f, 14.686f);
        var abyssWaterCtrlObj = Instantiate(AssetManager.Get<GameObject>("Abyss Water Control"), voidParent.transform);
        abyssWaterCtrlObj?.transform.position = new Vector2(0, 3.627f);

        var abyssTendrilPrefab = AssetManager.Get<GameObject>("Abyss Tendrils (3)");
        float minTendrilX = ArenaInfo.LeftX - 2;
        float maxTendrilX = ArenaInfo.RightX + 2;
        for (float tendrilX = minTendrilX; tendrilX <= maxTendrilX; tendrilX += Random.Range(3, 5))
        {
            var abyssTendril = Instantiate(abyssTendrilPrefab, voidParent.transform);
            abyssTendril?.transform.position = new Vector3(tendrilX, 8.877f + Random.Range(-0.5f, 0), -0.35f);
        }
        
        var abyssTendrilHeroDamager = Instantiate(AssetManager.Get<GameObject>("Abyss Tendril Hero Damager"), voidParent.transform);
        abyssTendrilHeroDamager.LocateMyFSM("Control").AddActions("Hit",
            new SendEventToRegister {
                eventName = AbyssTendrilDamageEventName,
            }
        );
        
        AddElementalArena(AngelMode.Void, voidParent);
    }

    private void AddElementalArena(AngelMode mode, GameObject elementalArena)
    {
        if (mode != _angelModeManager.CurrentMode)
        {
            elementalArena.transform.position = Vector2.down * ArenaSlideOffset;
            elementalArena.SetActive(false);
        }
        _modeArenaMap[mode] = elementalArena;
    }
}