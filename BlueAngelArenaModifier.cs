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

    private const int NumDrifters = 4;
    internal GameObject DriftersParent;
    private FrostSpeedProfile _frostSpeedProfile;

    private static string LavaDeathEventName => HeroController.instance.lavaDeathPrefab.LocateMyFSM("Knight Acid Death")
        .GetAction<SendEventToRegister>("Effects", 6)!.eventName.Value;
    private const string AbyssDamageEventName = "ABYSS DAMAGE";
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
        
        AddPlasmiumArena();
        AddIceArena();
        AddMagmaArena();
        AddMuckArena();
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
        dropState.AddTransition(LavaDeathEventName, breakFallingPlatState.Name);
        breakFallingPlatState.AddTransition(FsmEvent.Finished.Name, checkNextDropPlatState.Name);
        
        dropAnticState.AddTransition(AbyssDamageEventName, checkNextDropPlatState.Name);
        dropAnticAndSinkState.AddTransition(AbyssDamageEventName, checkNextDropPlatState.Name);
        inactiveState.AddTransition(AbyssDamageEventName, checkNextDropPlatState.Name);
        splashState.AddTransition(AbyssDamageEventName, setRespawnState.Name);
        splashAwayState.AddTransition(AbyssDamageEventName, checkNextDropPlatState.Name);
        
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
        EventRegister.SubscribeEvent(EventRegister.GetRegisterGuaranteed(respawnPlat, LavaDeathEventName));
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
        float deltaX = (endX - startX) / NumDrifters; 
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