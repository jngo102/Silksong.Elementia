using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace Elementia;

internal class BlueAngelArenaModifier : MonoBehaviour
{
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
    internal GameObject JellyZapParent;

    private const int NumDrifters = 4;
    internal GameObject DriftersParent;
    private FrostSpeedProfile _frostSpeedProfile;

    private static string LavaDeathEventName => HeroController.instance.lavaDeathPrefab.LocateMyFSM("Knight Acid Death")
        .GetAction<SendEventToRegister>("Effects", 6)!.eventName.Value;
    private const string AbyssDamageEventName = "ABYSS DAMAGE";
    private const string ZapDamageEventName = "ZAP DAMAGE";
    private static float HazardRespawnClipDuration => HeroController.instance.GetComponent<tk2dSpriteAnimator>().GetClipByName("Hazard Respawn").Duration;

    private const int MaxMaggots = 24;
    
    private const int MaxTendrils = 16;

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

        AddElectricArena();
        AddIceArena();
        AddMagmaArena();
        AddMuckArena();
        AddPlasmiumArena();
        AddVoidArena();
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
            default:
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

    private void ModifyExistingArena()
    {
        SetRespawnPlatform();
    }

    private void SetRespawnPlatform()
    {
        var respawnPlat = GameObject.Find("Drop Plat C");
        PlayMakerFSM platCtrlFSM = respawnPlat.LocateMyFSM("Control");

        var platAEvent = new FsmEvent("PLATFORM A");
        var platBEvent = new FsmEvent("PLATFORM B");
        var sinkEvent = FsmEvent.GetFsmEvent("SINK");

        FsmBool dropANextBoolVar = platCtrlFSM.GetBoolVariable("Drop A Next");
        FsmBool keepFloatingAfterRespawnBoolVar = platCtrlFSM.GetBoolVariable("Keep Floating After Respawn");
        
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
        FsmState initState = platCtrlFSM.GetState("Init")!;
        initState.AddActions(
            new GetPosition {
                gameObject = ptBreakOwner,
                vector = ptBreakOrigPosVec3Var,
                space = Space.World,
                everyFrame = false,
            }
        );
        FsmState splashState = platCtrlFSM.GetState("Splash")!;
        FsmState splashAwayState = platCtrlFSM.GetState("Splash Away")!;
        
        FsmState bubbleUpState = platCtrlFSM.GetState("Bubble Up")!;
        
         FsmState checkNextDropPlatState = platCtrlFSM.AddState("Check Next Drop Plat State");
         checkNextDropPlatState.Position = new Rect(inactiveState.Position.position + Vector2.right * 800, new Vector2(inactiveState.Position.width * 1.5f, inactiveState.Position.height));
         
         checkNextDropPlatState.AddActions(
             new SetBoolValue {
                 boolVariable = keepFloatingAfterRespawnBoolVar,
                 boolValue = false,
                 everyFrame = false,
             },
             new BoolTest {
                 boolVariable = dropANextBoolVar,
                 isTrue = platBEvent,
                 isFalse = platAEvent,
                 everyFrame = false,
             }
         );
         
         FsmState setPlatAFloatingState = platCtrlFSM.AddState("Set Platform A Floating");
         setPlatAFloatingState.Position = new Rect(checkNextDropPlatState.Position.position + new Vector2(-100, 100), splashState.Position.size);
         setPlatAFloatingState.AddActions(
             new SetGameObject {
                 variable = floatingPlatObjVar,
                 gameObject = platformAObjVar,
                 everyFrame = false,
             }
         );
         checkNextDropPlatState.AddTransition(platAEvent.Name, setPlatAFloatingState.Name);

         FsmState setPlatBFloatingState = platCtrlFSM.CopyState(setPlatAFloatingState.Name, "Set Platform B Floating");
         setPlatBFloatingState.Position = new Rect(setPlatAFloatingState.Position.position + Vector2.right * 200, setPlatAFloatingState.Position.size);
         setPlatBFloatingState.GetFirstActionOfType<SetGameObject>()?.gameObject = platformBObjVar;
         checkNextDropPlatState.AddTransition(platBEvent.Name, setPlatBFloatingState.Name);
        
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
        respawnPlatRiseState.AddActions(
            new FadeNestedFadeGroup {
                Target = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = respawnPlat.transform.Find("Dust Field").gameObject,
                },
                ToAlpha = 0,
                FadeTime = 0.5f,
            }
        );
        setPlatAFloatingState.AddTransition(FsmEvent.Finished.Name, respawnPlatRiseState.Name);
        setPlatBFloatingState.AddTransition(FsmEvent.Finished.Name, respawnPlatRiseState.Name);
        
        var setRespawnState = platCtrlFSM.AddState("Set Respawn");
        setRespawnState.Position = new Rect(respawnPlatRiseState.Position.position + Vector2.up * 100, inactiveState.Position.size);
        setRespawnState.AddMethod(() => HeroController.instance.SetHazardRespawn(respawnPlat.transform.position + Vector3.up * 12, false));
        setRespawnState.AddActions(
            new SetPosition2d {
                gameObject = floatingPlatOwner,
                vector = Vector2.zero,
                x = 0,
                y = -1.08f,
                space = Space.Self,
                everyFrame = false,
                lateUpdate = false,
            }
        );
        respawnPlatRiseState.RemoveTransition("PEARL COLLECTED");
        respawnPlatRiseState.AddTransition(FsmEvent.Finished.Name, setRespawnState.Name);
        
        FsmState respawnGraceWaitState = platCtrlFSM.AddState("Respawn Grace Wait");
        respawnGraceWaitState.Position = new Rect(setRespawnState.Position.position + Vector2.up * 100, setRespawnState.Position.size);
        respawnGraceWaitState.AddActions(
            new Wait {
                time = HazardRespawnClipDuration + 1,
                finishEvent = FsmEvent.Finished,
            }
        );
        respawnGraceWaitState.AddTransition(AbyssDamageEventName, setRespawnState.Name);
        respawnGraceWaitState.AddTransition(ZapDamageEventName, setRespawnState.Name);
        respawnGraceWaitState.AddTransition(LavaDeathEventName, setRespawnState.Name);
        setRespawnState.AddTransition(FsmEvent.Finished.Name, respawnGraceWaitState.Name);
        
        FsmState checkShouldSinkState = platCtrlFSM.AddState("Check Should Sink");
        checkShouldSinkState.Position = new Rect(respawnGraceWaitState.Position.position + Vector2.up * 100, respawnGraceWaitState.Position.size);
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
                isFalse = sinkEvent,
                everyFrame = false,
            }
        );
        respawnGraceWaitState.AddTransition(FsmEvent.Finished.Name, checkShouldSinkState.Name);
        
        FsmState sinkAnticState = platCtrlFSM.AddState("Sink Antic");
        sinkAnticState.Position = new Rect(checkShouldSinkState.Position.position + Vector2.one * 100, checkShouldSinkState.Position.size);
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
        sinkAnticState.AddTransition(AbyssDamageEventName, setRespawnState.Name);
        sinkAnticState.AddTransition(ZapDamageEventName, setRespawnState.Name);
        sinkAnticState.AddTransition(LavaDeathEventName, setRespawnState.Name);
        checkShouldSinkState.AddTransition(sinkEvent.Name, sinkAnticState.Name);
        
        // Identical events and transitions to "Splash" state without any of the effects or tweens 
        FsmState stayFloatingState = platCtrlFSM.CopyState("Splash", "Stay Floating");
        stayFloatingState.Position = new Rect(checkShouldSinkState.Position.position + new Vector2(-100, 100), checkShouldSinkState.Position.size);
        stayFloatingState.Actions = [
            new SetBoolValue {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                boolValue = false,
                everyFrame = false,
            },
            stayFloatingState.Actions.Last(),
        ];
        checkShouldSinkState.AddTransition(FsmEvent.Finished.Name, stayFloatingState.Name);

        FsmState breakFallingPlatState = platCtrlFSM.CopyState("Break", "Break Falling Plat");
        breakFallingPlatState.Position = new Rect(dropAnticAndSinkState.Position.position + Vector2.right * 200, dropAnticAndSinkState.Position.size);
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
        dropState.AddTransition(AbyssDamageEventName, breakFallingPlatState.Name);
        dropState.AddTransition(ZapDamageEventName, breakFallingPlatState.Name);
        dropState.AddTransition(LavaDeathEventName, breakFallingPlatState.Name);
        breakFallingPlatState.AddTransition(FsmEvent.Finished.Name, checkNextDropPlatState.Name);
        
        dropAnticState.AddTransition(AbyssDamageEventName, checkNextDropPlatState.Name);
        dropAnticAndSinkState.AddTransition(AbyssDamageEventName, checkNextDropPlatState.Name);
        inactiveState.AddTransition(AbyssDamageEventName, checkNextDropPlatState.Name);
        splashState.AddTransition(AbyssDamageEventName, setRespawnState.Name);
        splashAwayState.AddTransition(AbyssDamageEventName, checkNextDropPlatState.Name);
        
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
        platCtrlFSM.InsertAction("Set Plats",
            new SetBoolValue {
                boolVariable = keepFloatingAfterRespawnBoolVar,
                boolValue = true,
                everyFrame = false,
            },
        0);
        
        EventRegister.SubscribeEvent(EventRegister.GetRegisterGuaranteed(respawnPlat, AbyssDamageEventName));
        EventRegister.SubscribeEvent(EventRegister.GetRegisterGuaranteed(respawnPlat, ZapDamageEventName));
        EventRegister.SubscribeEvent(EventRegister.GetRegisterGuaranteed(respawnPlat, LavaDeathEventName));
    }

    private void AddElectricArena()
    {
        var electricParent = new GameObject("Electric Parent");
        
        Instantiate(GameObject.Find("Surface Water Region Control"), electricParent.transform);

        #region Zap grass setup
        var audioZapAtmos = Instantiate(AssetManager.Get("Audio Zap Atmos"), electricParent.transform) as GameObject;
        audioZapAtmos.transform.position = new Vector2(36, 4);

        var zapGrassClusterPrefab = AssetManager.Get("Zap Grass Cluster (1)") as GameObject;
        var zapGrassPrefab = AssetManager.Get("Grass L") as GameObject;
        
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
                var pinkCoral = Instantiate(AssetManager.Get(coralPrefabName), electricParent.transform) as GameObject;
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
        
        Instantiate(AssetManager.Get("Zap Death Pool"), electricParent.transform);
        var zapHazardCollider =  Instantiate(AssetManager.Get("Zap Hazard Collider"), electricParent.transform) as GameObject;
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
        JellyZapParent = new GameObject("Jelly Zap Parent");
        JellyZapParent.transform.SetParent(electricParent.transform);
        var megaJellyZapPrefab = AssetManager.Get("Mega Jelly Zap") as GameObject;
        float startX = ArenaInfo.LeftX + 4;
        float endX = ArenaInfo.RightX - 4;
        float startY = ArenaInfo.BottomY + 3;
        float endY = ArenaInfo.TopY - 8;
        float deltaX = (endX - startX) / (NumJellyZaps - 1);
        for (int i = 0; i < NumJellyZaps; i++)
        {
            float posX = startX + i * deltaX;
            float posY = i % 2 == 0 ? startY : endY;
            var megaJellyZap = Instantiate(megaJellyZapPrefab, JellyZapParent.transform) as GameObject;
            megaJellyZap?.transform.SetPosition2D(posX, posY);
        }
        #endregion
        
        AddElementalArena(AngelMode.Electric, electricParent);
    }

    private void AddIceArena()
    {
        var iceParent = new GameObject("Ice Parent");
        var iceWater = Instantiate(AssetManager.Get("Water"), iceParent.transform) as GameObject;
        iceWater?.transform.position = new Vector3(-80, 54.38f, -6.64f);
        iceWater?.transform.Find("water_components_short_simple (1)").SetPosition3D(163.96f, 6.78f, 0.68f);
        
        _frostSpeedProfile = ScriptableObject.CreateInstance<FrostSpeedProfile>();
        _frostSpeedProfile.frostSpeed = 7;

        DriftersParent = new GameObject("Drifters Parent");
        DriftersParent.transform.SetParent(iceParent.transform);
        var crystalDrifterPrefab = AssetManager.Get("Crystal Drifter");
        float startX = ArenaInfo.LeftX + 4;
        float endX = ArenaInfo.RightX - 4;
        float startY = ArenaInfo.BottomY + 3;
        float endY = ArenaInfo.TopY - 8;
        float deltaX = (endX - startX) / (NumDrifters - 1);
        for (int i = 0; i < NumDrifters; i++)
        {
            float posX = startX + i * deltaX;
            float posY = i % 2 == 0 ? startY : endY;
            var crystalDrifter = Instantiate(crystalDrifterPrefab, DriftersParent.transform) as GameObject;
            crystalDrifter?.transform.SetPosition2D(posX, posY);
            crystalDrifter?.AddComponent<CrystalDrifter>();
            PlayMakerFSM.BroadcastEvent("SUMMONABLE");
        }
        
        AddElementalArena(AngelMode.Ice, iceParent);
    }

    private void AddMagmaArena()
    {
        var magmaParent = new GameObject("Magma Parent");
        var heatPlaneObj = Instantiate(AssetManager.Get("HeatPlane"), magmaParent.transform) as GameObject;
        heatPlaneObj.transform.position = Vector2.zero;
        var lavaBoxObj = Instantiate(AssetManager.Get("Lava Box"), magmaParent.transform) as GameObject;
        lavaBoxObj.transform.position = new Vector2(32.18f, 8.9f);
        var lavaHaze = Instantiate(AssetManager.Get("lava haze"), magmaParent.transform) as GameObject;
        lavaHaze.transform.position = new Vector2(32.18f, 8.9f);
        lavaHaze.transform.localScale = new Vector3(100, 2, 1);
        var lavaHazeRenderer = lavaHaze.GetComponent<SpriteRenderer>();
        lavaHazeRenderer.color = new Color(lavaHazeRenderer.color.r, lavaHazeRenderer.color.g, lavaHazeRenderer.color.b, 0.5f);
        var lavaSet = Instantiate(AssetManager.Get("lava_set"), magmaParent.transform) as GameObject;
        lavaSet.transform.position = new Vector2(38.22f, 7.5f);

        AddElementalArena(AngelMode.Magma, magmaParent);
    }

    private void AddMuckArena()
    {
        var muckParent = new GameObject("Muck Parent");
        var swampWaterSet = Instantiate(AssetManager.Get("swamp_water_set (8)"), muckParent.transform) as GameObject;
        swampWaterSet.transform.position = new Vector3(34.33f, 8.3f, -3);
        swampWaterSet.transform.Find("acid_top_version_03_030 (18)").SetPosition3D(45.96f, 8.35f, -0.54f);
        swampWaterSet.transform.SetScaleX(1);
        var surfaceWaterRegionObj = Instantiate(AssetManager.Get("Surface Water Region (3)"), muckParent.transform) as GameObject;
        surfaceWaterRegionObj.transform.SetPosition2D(36, 8.1f);
        surfaceWaterRegionObj.transform.SetScaleX(0.25f);
        
        var swampMaggotsPrefab = AssetManager.Get("swamp_maggot_animated0000 (19)") as GameObject;
        bool keepSpawningMaggots = true;
        float minMaggotX = ArenaInfo.LeftX + 2;
        float maxMaggotX = ArenaInfo.RightX - 2;
        float minMaggotY = ArenaInfo.BottomY - 1;
        float maxMaggotY = ArenaInfo.BottomY - 0.5f;
        float minMaggotZ = -3;
        float maxMaggotZ = 3;
        var prevMaggotPosList = new List<Vector2>();
        var nextMaggotPos = Vector3.zero;
        do
        {
            nextMaggotPos = new Vector3(Random.Range(minMaggotX, maxMaggotX), Random.Range(minMaggotY, maxMaggotY), Random.Range(minMaggotZ, maxMaggotZ));
            
            int iterations = 0;
            while (true)
            {
                if (prevMaggotPosList.Count <= 0 || prevMaggotPosList.All(prevMaggotPos => Vector2.Distance(nextMaggotPos, prevMaggotPos) > 2))
                {
                    break;
                }
                nextMaggotPos = new Vector3(Random.Range(minMaggotX, maxMaggotX), Random.Range(minMaggotY, maxMaggotY), Random.Range(minMaggotZ, maxMaggotZ));
                iterations++;
                if (iterations >= 500)
                {
                    keepSpawningMaggots = false;
                    break;
                }
            }

            if (!keepSpawningMaggots)
            {
                break;
            }
            
            var swampMaggotsObj = Instantiate(swampMaggotsPrefab, muckParent.transform);
            swampMaggotsObj?.transform.position = nextMaggotPos;
            prevMaggotPosList.Add(nextMaggotPos);

            if (prevMaggotPosList.Count >= MaxMaggots)
            {
                break;
            }
        } while (keepSpawningMaggots);

        AddElementalArena(AngelMode.Muck, muckParent);
    }

    private void AddPlasmiumArena()
    {
        var plasmiumParent = new GameObject("Plasmium Parent");
        var surfaceWaterRegionCtrlObj = GameObject.Find("Surface Water Region Control");
        surfaceWaterRegionCtrlObj.transform.SetParent(plasmiumParent.transform);
        var surfaceWaterRegionCtrlFSM = surfaceWaterRegionCtrlObj.LocateMyFSM("Control");
        surfaceWaterRegionCtrlFSM.SendEvent("STOP CONTROL");
        surfaceWaterRegionCtrlFSM.SendEvent("SALT WATER START");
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
        var blackWaterObj = Instantiate(AssetManager.Get("abyss_black-water"), voidParent.transform) as GameObject;
        blackWaterObj.transform.SetPosition2D(35.12f, 13.88f);
        var abyssWaterCtrlObj = Instantiate(AssetManager.Get("Abyss Water Control"), voidParent.transform) as GameObject;
        abyssWaterCtrlObj.transform.position = new Vector2(0, 2.86f);

        var abyssTendrilPrefab = AssetManager.Get("Abyss Tendrils (3)") as GameObject;
        bool keepSpawningTendrils = true;
        float minTendrilX = ArenaInfo.LeftX + 1;
        float maxTendrilX = ArenaInfo.RightX - 1;
        float minTendrilY = ArenaInfo.BottomY;
        float maxTendrilY = ArenaInfo.BottomY - 0.5f;
        float minTendrilZ = -0.5f;
        float maxTendrilZ = 0.5f;
        var prevTendrilPosList = new List<Vector2>();
        var nextTendrilPos = Vector3.zero;
        do
        {
            nextTendrilPos = new Vector3(Random.Range(minTendrilX, maxTendrilX), Random.Range(minTendrilY, maxTendrilY), Random.Range(minTendrilZ, maxTendrilZ));
            
            int iterations = 0;
            while (true)
            {
                if (prevTendrilPosList.Count <= 0 || prevTendrilPosList.All(prevTendrilPos => Vector2.Distance(nextTendrilPos, prevTendrilPos) > 2))
                {
                    break;
                }
                nextTendrilPos = new Vector3(Random.Range(minTendrilX, maxTendrilX), Random.Range(minTendrilY, maxTendrilY), Random.Range(minTendrilZ, maxTendrilZ));
                iterations++;
                if (iterations >= 500)
                {
                    keepSpawningTendrils = false;
                    break;
                }
            }

            if (!keepSpawningTendrils)
            {
                break;
            }
            
            var abyssTendril = Instantiate(abyssTendrilPrefab, voidParent.transform);
            abyssTendril?.transform.position = nextTendrilPos;
            prevTendrilPosList.Add(nextTendrilPos);

            if (prevTendrilPosList.Count >= MaxTendrils)
            {
                break;
            }
        } while (keepSpawningTendrils);

        Instantiate(AssetManager.Get("Abyss Tendril Hero Damager"), voidParent.transform);
        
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