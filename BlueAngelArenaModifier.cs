using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using TeamCherry.SharedUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elementia;

internal static class BlueAngelArenaModifier
{
    private static Dictionary<AngelMode, GameObject> _modeArenaMap = new();

    private static HeroWaterController _waterController => HeroController.instance.GetComponent<HeroWaterController>();

    private static float ArenaSlideOffset = 4;

    private const int NumDrifters = 3;
    internal static GameObject DriftersParent;
    private static FrostSpeedProfile _frostSpeedProfile;

    private static string LavaDeathEventName => HeroController.instance.lavaDeathPrefab.LocateMyFSM("Knight Acid Death")
        .GetAction<SendEventToRegister>("Effects", 6).eventName.Value;

    private const int MaxMaggots = 24;
    
    internal static void SetUpArena()
    {
        AngelModeManager.ChangeMode(AngelMode.Plasmium);
        
        GameManager.instance.StartCoroutine(SetUpArenaRoutine());
    }

    internal static void ChangeMode(AngelMode newMode)
    {
        if (SceneManager.GetActiveScene().name != "Bay_Cave_10") return;
        
        GameManager.instance.StartCoroutine(ChangeModeRoutine(newMode));
    }

    private static IEnumerator ChangeModeRoutine(AngelMode newMode)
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
            // var fadeGroup = arena.GetComponent<FadeGroup>();
            if (mode == newMode)
            {
                iTween.MoveTo(arena, Vector3.zero, AngelModeManager.LerpDuration);
                arena.SetActive(true);
                // fadeGroup.FadeUp();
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

    private static void ActivateIceArena()
    {
        GameManager.instance.sm.frostSpeed = _frostSpeedProfile;
    }

    private static void DeactivateIceArena()
    {
        GameManager.instance.sm.frostSpeed = null;
    }

    private static IEnumerator SetUpArenaRoutine()
    {
        yield return new WaitUntil(() => AssetManager.IsLoaded);

        ModifyExistingArena();
        
        AddPlasmiumArena();
        AddIceArena();
        AddMagmaArena();
        AddMuckArena();
        AddVoidArena();
    }

    private static void ModifyExistingArena()
    {
        SetRespawnPlatform();
    }

    private static void SetRespawnPlatform()
    {
        var respawnPlat = GameObject.Find("Drop Plat C");
        PlayMakerFSM platCtrlFSM = respawnPlat.LocateMyFSM("Control");

        var endEvent = new FsmEvent("END");
        var platAEvent = new FsmEvent("PLATFORM A");
        var platBEvent = new FsmEvent("PLATFORM B");

        FsmBool dropANextBoolVar = platCtrlFSM.GetBoolVariable("Drop A Next");
        
        FsmGameObject fallingPlatObjVar = platCtrlFSM.GetGameObjectVariable("Platform Falling");
        FsmGameObject floatingPlatObjVar = platCtrlFSM.GetGameObjectVariable("Platform Floating");
        FsmGameObject platformAObjVar = platCtrlFSM.GetGameObjectVariable("Platform A");
        FsmGameObject platformBObjVar = platCtrlFSM.GetGameObjectVariable("Platform B");

        FsmState inactiveState = platCtrlFSM.GetState("Inactive");
        FsmState splashState = platCtrlFSM.GetState("Splash");
        
        FsmState bubbleUpState = platCtrlFSM.GetState("Bubble Up");
        // var checkAlreadyFloatingState = platCtrlFSM.AddState("Check Already Floating");
        // checkAlreadyFloatingState.Position = new Rect(bubbleUpState.Position.position + Vector2.right * 400, bubbleUpState.Position.size);
        // checkAlreadyFloatingState.AddActions(
        //     new GameObjectIsActive {
        //         Target = new FsmOwnerDefault {
        //             ownerOption = OwnerDefaultOption.SpecifyGameObject,
        //             gameObject = floatingPlatObjVar,
        //         },
        //         trueEvent = endEvent,
        //         falseEvent = FsmEvent.Finished,
        //     }
        // );
        // checkAlreadyFloatingState.AddTransition(endEvent.Name, "Splash");
        // // platCtrlFSM.AddGlobalTransition(LavaDeathEventName, checkAlreadyFloatingState.Name);
        
         FsmState checkNextDropPlatState = platCtrlFSM.AddState("Check Next Drop Plat State");
         checkNextDropPlatState.Position = new Rect(inactiveState.Position.position + Vector2.right * 600, new Vector2(inactiveState.Position.width * 1.5f, inactiveState.Position.height));
         checkNextDropPlatState.AddActions(
             new BoolTest {
                 boolVariable = dropANextBoolVar,
                 isTrue = platBEvent,
                 isFalse = platAEvent,
                 everyFrame = false,
             }
         );
         // checkAlreadyFloatingState.AddTransition(FsmEvent.Finished.Name, checkNextDropPlatState.Name);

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
         setPlatBFloatingState.GetAction<SetGameObject>(0)?.gameObject = platformBObjVar;
         checkNextDropPlatState.AddTransition(platBEvent.Name, setPlatBFloatingState.Name);
        
        var respawnPlatRiseState = platCtrlFSM.CopyState(bubbleUpState.Name, "Respawn Plat Rise");
        // respawnPlatRiseState.Position = new Rect(checkAlreadyFloatingState.Position.position + Vector2.up * 300, checkAlreadyFloatingState.Position.size);
        respawnPlatRiseState.Position = new Rect(checkNextDropPlatState.Position.position + Vector2.up * 200, splashState.Position.size);
        respawnPlatRiseState.GetAction<SetPosition2d>(2)?.gameObject.GameObject = floatingPlatObjVar;
        respawnPlatRiseState.GetAction<ActivateGameObject>(3)?.gameObject.GameObject = floatingPlatObjVar;
        respawnPlatRiseState.GetAction<FindNamedChild>(4)?.gameObject.GameObject = floatingPlatObjVar;
        respawnPlatRiseState.GetAction<FindNamedChild>(8)?.gameObject.GameObject = floatingPlatObjVar;
        var animYPosToState = respawnPlatRiseState.GetAction<AnimateYPositionTo>(10);
        animYPosToState?.GameObject.GameObject = floatingPlatObjVar;
        animYPosToState?.time.Value = 0.5f;
        // Remove Wait action
        respawnPlatRiseState.RemoveAction(0);
        // Remove SetGameObject to Platform A action
        respawnPlatRiseState.RemoveAction(11 - 1);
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
        respawnPlatRiseState.RemoveTransition("PEARL COLLECTED");
        respawnPlatRiseState.AddTransition(FsmEvent.Finished.Name, setRespawnState.Name);
        
        FsmState waitBeforeSinkState = platCtrlFSM.AddState("Wait Before Sink");
        waitBeforeSinkState.Position = new Rect(setRespawnState.Position.position + Vector2.up * 100, setRespawnState.Position.size);
        waitBeforeSinkState.AddActions(
            new Wait {
                time = 2,
            }
        );
        setRespawnState.AddTransition(FsmEvent.Finished.Name, waitBeforeSinkState.Name);
        
        FsmState sinkAnticState = platCtrlFSM.AddState("Sink Antic");
        sinkAnticState.Position = new Rect(waitBeforeSinkState.Position.position + Vector2.up * 100, waitBeforeSinkState.Position.size);
        sinkAnticState.AddActions(
            new ObjectJitterLocal {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = floatingPlatObjVar,
                },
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
        waitBeforeSinkState.AddTransition(FsmEvent.Finished.Name, sinkAnticState.Name);
        sinkAnticState.AddTransition(FsmEvent.Finished.Name, "Splash Away");
        
        // PlayMakerFSM setHazardRespawnState = respawnPlat.LocateMyFSM("Set Hazard Respawn");
        // setHazardRespawnState.AddGlobalTransition(LavaDeathEventName, "Set");

        platCtrlFSM.AddTransition(inactiveState.Name, LavaDeathEventName, checkNextDropPlatState.Name);
        platCtrlFSM.AddTransition(splashState.Name, LavaDeathEventName, setRespawnState.Name);
        
        EventRegister.SubscribeEvent(EventRegister.GetRegisterGuaranteed(respawnPlat, LavaDeathEventName));
    }

    private static void AddIceArena()
    {
        var iceParent = new GameObject("Ice Parent");
        var iceWater = Object.Instantiate(AssetManager.Get("Water"), iceParent.transform) as GameObject;
        iceWater.transform.position = new Vector3(-80, 54.38f, -6.64f);
        iceWater.transform.Find("water_components_short_simple (1)").SetPosition3D(163.96f, 6.78f, 0.68f);
        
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
        for (int i = 0; i <= NumDrifters; i++)
        {
            float posX = startX + i * deltaX;
            float posY = i % 2 == 0 ? startY : endY;
            var crystalDrifter = Object.Instantiate(crystalDrifterPrefab, DriftersParent.transform) as GameObject;
            crystalDrifter.transform.SetPosition2D(posX, posY);
            crystalDrifter?.AddComponent<CrystalDrifter>();
            PlayMakerFSM.BroadcastEvent("SUMMONABLE");
        }
        
        AddElementalArena(AngelMode.Ice, iceParent);
    }

    private static void AddMagmaArena()
    {
        var magmaParent = new GameObject("Magma Parent");
        var heatPlaneObj = Object.Instantiate(AssetManager.Get("HeatPlane"), magmaParent.transform) as GameObject;
        heatPlaneObj.transform.position = Vector2.zero;
        var lavaBoxObj = Object.Instantiate(AssetManager.Get("Lava Box"), magmaParent.transform) as GameObject;
        lavaBoxObj.transform.position = new Vector2(32.18f, 8.9f);
        var lavaHaze = Object.Instantiate(AssetManager.Get("lava haze"), magmaParent.transform) as GameObject;
        lavaHaze.transform.position = new Vector2(32.18f, 8.9f);
        lavaHaze.transform.localScale = new Vector3(100, 2, 1);
        var lavaHazeRenderer = lavaHaze.GetComponent<SpriteRenderer>();
        lavaHazeRenderer.color = new Color(lavaHazeRenderer.color.r, lavaHazeRenderer.color.g, lavaHazeRenderer.color.b, 0.5f);
        var lavaSet = Object.Instantiate(AssetManager.Get("lava_set"), magmaParent.transform) as GameObject;
        lavaSet.transform.position = new Vector2(38.22f, 7.5f);

        AddElementalArena(AngelMode.Magma, magmaParent);
    }

    private static void AddMuckArena()
    {
        var muckParent = new GameObject("Muck Parent");
        var swampWaterSet = Object.Instantiate(AssetManager.Get("swamp_water_set (8)"), muckParent.transform) as GameObject;
        swampWaterSet.transform.position = new Vector3(34.33f, 8.3f, -3);
        swampWaterSet.transform.Find("acid_top_version_03_030 (18)").SetPosition3D(45.96f, 8.35f, -0.54f);
        swampWaterSet.transform.SetScaleX(1);
        var surfaceWaterRegionObj = Object.Instantiate(AssetManager.Get("Surface Water Region (3)"), muckParent.transform) as GameObject;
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
            
            var swampMaggotsObj = Object.Instantiate(swampMaggotsPrefab, muckParent.transform);
            swampMaggotsObj?.transform.position = nextMaggotPos;
            prevMaggotPosList.Add(nextMaggotPos);

            if (prevMaggotPosList.Count >= MaxMaggots)
            {
                break;
            }
        } while (keepSpawningMaggots);
        // var muckHaze = Object.Instantiate(AssetManager.Get("lava haze"), muckParent.transform) as GameObject;
        // muckHaze.transform.SetPosition2D(32.18f, 8.9f);
        // muckHaze.transform.localScale = new Vector3(100, 2, 1);
        // var muckHazeRenderer = muckHaze.GetComponent<SpriteRenderer>();
        // muckHazeRenderer.color = new Color(0.3868f, 0.3868f, 0.3868f, 0.3176f);

        AddElementalArena(AngelMode.Muck, muckParent);
    }

    private static void AddPlasmiumArena()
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

    private static void AddVoidArena()
    {
        var voidParent = new GameObject("Void Parent");
        var blackWaterObj = Object.Instantiate(AssetManager.Get("abyss_black-water"), voidParent.transform) as GameObject;
        blackWaterObj.transform.SetPosition2D(35.12f, 14.88f);
        var abyssWaterCtrlObj = Object.Instantiate(AssetManager.Get("Abyss Water Control"), voidParent.transform) as GameObject;
        abyssWaterCtrlObj.transform.position = new Vector2(0, 3.86f);
        for (int i = 0; i < 6; i++)
        {
            var abyssTendrilsObj = Object.Instantiate(AssetManager.Get("Abyss Tendrils (4)"), voidParent.transform) as GameObject;
            // Abyss Tendrils automatically level with water
            abyssTendrilsObj.transform.position = new Vector2(20, 10);   
        }
        
        AddElementalArena(AngelMode.Void, voidParent);
    }

    private static void AddElementalArena(AngelMode mode, GameObject elementalArena)
    {
        if (mode != AngelModeManager.CurrentMode)
        {
            elementalArena.transform.position = Vector2.down * ArenaSlideOffset;
            elementalArena.SetActive(false);
        }
        _modeArenaMap[mode] = elementalArena;
    }
}