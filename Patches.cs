using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elementia;

internal static class Patches
{
    private const string PlasmidiaBossSceneName = "Bay_Cave_10";
    
    private static readonly string[] ColoredNames = [
        "angel",
        "Angel_Lense_Grab",
        "Angel_Lense_Grab B",
        "Angel_Lense_Grab C",
        "Blue Angel",
        "BlueAngel Heatseeker",
        "BlueAngel Heatseeker Storm Variant",
        "Corpse Blue Angel",
        "Eye Flare",
        "Eye Flare2",
        "lense",
        "lense_flare",
        "Main Body",
        "Main Body2",
        "RapidShot Control",
    ];
    
    internal static void Initialize()
    {
        SceneManager.activeSceneChanged += OnSceneChange;
    }
    
    internal static void Deinitialize()
    {
        SceneManager.activeSceneChanged -= OnSceneChange;
    }

    private static void OnSceneChange(Scene from, Scene to)
    {
        if (to.name != PlasmidiaBossSceneName) return;
        
        foreach (var name in ColoredNames)
        {
            var gameObject = GameObject.Find(name);
            if (!gameObject) continue;

            AddAngelModeColorModifier(gameObject);
        }

        BlueAngelArenaModifier.SetUpArena();
    }
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(HealthManager), nameof(HealthManager.Awake))]
    private static void IncreasePlasmidiaHP(HealthManager __instance)
    {
        if (__instance.name != "Blue Angel") return;

        __instance.hp = 2500;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayMakerFSM), nameof(PlayMakerFSM.Awake))]
    private static void ModifyPlasmidia(PlayMakerFSM __instance)
    {
        if (__instance.name != "Blue Angel" || __instance.FsmName != "Control") return;
        
        var blueAngelObj = __instance.gameObject;
        GameManager.instance.StartCoroutine(BlueAngelFSMManager.ModifyFSMs(blueAngelObj));
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.Awake))]
    private static void ModifyGameManager(GameManager __instance)
    {
        __instance.gameObject.AddComponent<AngelModeManager>();
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PersonalObjectPool), nameof(PersonalObjectPool.Awake))]
    private static void ModifyPoolObjects(PersonalObjectPool __instance)
    {
        if (__instance.name !=  "Blue Angel") return;
        
        foreach (var pool in __instance.startupPool)
        {
            if (ColoredNames.Contains(pool.prefab.name))
            {
                AddAngelModeColorModifier(pool.prefab);
            }
        }
    }
    
    private static void AddAngelModeColorModifier(GameObject gameObject)
    {
        if (gameObject.GetComponent<AngelModeColorModifier>()) return;
        gameObject.AddComponent<AngelModeColorModifier>();
    }
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(tk2dSprite), nameof(tk2dSprite.Awake))]
    private static void CheckTk2D(tk2dSprite __instance)
    {
        if (ColoredNames.Contains(__instance.name.Replace("(Clone)", "")))
        {
            AddAngelModeColorModifier(__instance.gameObject);
        }
    }
}