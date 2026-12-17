using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using TeamCherry.SharedUtils;
using UnityEngine;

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
    
    private static Vector3[] _maggotPositions = [
        new Vector3(28.94f, 7.94f, -2.63f),
        new Vector3(31.65f, 7.41f, -2.12f),
        new Vector3(33.75f, 7.61f, -3.03f),
        new Vector3(37.15f, 7.34f, -2.86f),
        new Vector3(40.64f, 7.22f, -2.18f),
        new Vector3(43.64f, 7.12f, -2.34f),
    ];
    
    internal static void ModifyArena()
    {
        GameManager.instance.StartCoroutine(ModifyArenaRoutine());
    }

    internal static void ChangeMode(AngelMode newMode)
    {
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
                // foreach (var surfaceWaterRegion in arena.GetComponentsInChildren<SurfaceWaterRegion>())
                // {
                //     if (surfaceWaterRegion.heroColliderInside)
                //     {
                //         
                //     }
                // }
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

    private static IEnumerator ModifyArenaRoutine()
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
        var respawnPlat = GameObject.Find("Drop Plat C");
        PlayMakerFSM respawnPlatCtrlFSM = respawnPlat.LocateMyFSM("Control");

        FsmGameObject floatingPlatObjVar = respawnPlatCtrlFSM.GetGameObjectVariable("Platform Floating");
        
        FsmState bubbleUpState = respawnPlatCtrlFSM.GetState("Bubble Up");
        var heroMagmaRespawnState = respawnPlatCtrlFSM.CopyState(bubbleUpState.Name, "Hero Magma Respawn");
        heroMagmaRespawnState.Position = new Rect(bubbleUpState.Position.position + Vector2.right * 200, bubbleUpState.Position.size);
        // Remove Wait action
        heroMagmaRespawnState.RemoveAction(0);
        heroMagmaRespawnState.GetAction<AnimateYPositionTo>(9).time.Value = 0.5f;
        heroMagmaRespawnState.AddMethod(() => HeroController.instance.SetHazardRespawn(respawnPlat.transform.position + Vector3.up * 12, false));
        heroMagmaRespawnState.RemoveTransition("PEARL COLLECTED");
        respawnPlatCtrlFSM.AddGlobalTransition(LavaDeathEventName, heroMagmaRespawnState.Name);
        
        FsmState waitBeforeSinkState = respawnPlatCtrlFSM.AddState("Wait Before Sink");
        waitBeforeSinkState.Position = new Rect(heroMagmaRespawnState.Position.position + Vector2.up * 100, heroMagmaRespawnState.Position.size);
        waitBeforeSinkState.AddActions(
            new Wait {
                time = 2,
            }
        );
        heroMagmaRespawnState.AddTransition(FsmEvent.Finished.Name, waitBeforeSinkState.Name);
        
        FsmState sinkAnticState = respawnPlatCtrlFSM.AddState("Sink Antic");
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
        
        EventRegister.SubscribeEvent(EventRegister.GetRegisterGuaranteed(respawnPlat, LavaDeathEventName));
    }

    private static void AddIceArena()
    {
        var iceParent = new GameObject("Ice Parent");
        var iceWater = Object.Instantiate(AssetManager.Get("Water"), iceParent.transform) as GameObject;
        iceWater.transform.position = new Vector3(-80, 54.38f, -6.64f);
        
        _frostSpeedProfile = ScriptableObject.CreateInstance<FrostSpeedProfile>();
        _frostSpeedProfile.frostSpeed = 7;

        DriftersParent = new GameObject("Drifters Parent");
        DriftersParent.transform.SetParent(iceParent.transform);
        var crystalDrifterPrefab =  AssetManager.Get("Crystal Drifter");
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
        swampWaterSet.transform.position = new Vector2(34.33f, 7.91f);
        var surfaceWaterRegionObj = Object.Instantiate(GameObject.Find("Surface Water Region Normal"), muckParent.transform);
        var maggotRegion = surfaceWaterRegionObj.GetComponent<MaggotRegion>();
        maggotRegion.overrideActive = new OverrideBool {
            IsEnabled = true,
            Value = true,
        };
        maggotRegion.forceSwampColour = true;
        maggotRegion.Start();
        var swampMaggotsPrefab = AssetManager.Get("swamp_maggot_animated0000 (19)") as GameObject;
        foreach (var maggotPos in _maggotPositions)
        {
            var swampMaggotsObj = Object.Instantiate(swampMaggotsPrefab, muckParent.transform);
            swampMaggotsObj.transform.position = maggotPos;
        }
        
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
        blackWaterObj.transform.position = new Vector2(35.12f, 14.88f);
        var abyssWaterCtrlObj = Object.Instantiate(AssetManager.Get("Abyss Water Control"), voidParent.transform) as GameObject;
        abyssWaterCtrlObj.transform.position = new Vector2(0, 3.86f);
        for (int i = 0; i < 6; i++)
        {
            var abyssTendrilsObj = Object.Instantiate(AssetManager.Get("Abyss Tendrils (4)"), voidParent.transform) as GameObject;
            // Abyss Tendrils automatically level with water
            abyssTendrilsObj.transform.position = new Vector2(20, 0);   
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