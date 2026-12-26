using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elementia;

internal static class Patches
{
    private const string PlasmidiaBossSceneName = "Bay_Cave_10";
    
    private static readonly string[] ColoredNames = [
        "Blue Angel",
        "Dive Effect",
        
        "haze2",
        "haze2 (1)",
        
        #region Blast
        "flower_ring_burst (7)",
        "streaks (1)",  
        "dots1 (1)",
        "dots2 (1)",
        "flower_ring_burst (4)",
        "flower_ring_burst (5)",
        "ring",
        "ring (1)",
        #endregion
        
        #region Bubble
        "soul_burst_particles (5)",
        "flower_ring_burst_back (4)",
        "Burst (5)",
        "soul_burst_particles (4)",
        "flower_ring_burst_back (3)",
        "soul_burst_particles (3)",
        "flower_ring_burst (3)",
        
        "Lifeblood Heal Effect Large Variant(Clone)",
        "Soul Burst",
        #endregion
        
        #region RapidShot
        "Antic",
        "Base",
        "Base (1)",
        "Base (2)",
        "Base (3)",
        "Base (4)",
        "Base (5)",
        "streaks",  
        "dots1",
        "dots2",
        "end_particles",
        "Angel_eye_beam0003",
        #endregion
        
        #region Lens Grab Attack
        "circle1",
        "circle2",
        "circle3",
        #endregion
        
        #region Lens Grab Cutscene
        "lense",
        "angel",
        
        "Eye_Flare",
        "Eye_Flare2",
        "Main Body",
        "Main Body2",
        
        "haze2 (6)",
        "haze2 (5)",
        "haze2 (1)",
        "haze2 (2)",
        
        "flare_back",
        "flare_front",
        "dice_shield_effects_pyramid (5)",
        "dice_shield_effects_pyramid (6)",
        "dice_shield_effects_pyramid (7)",
        "dice_shield_effects_pyramid (8)",
        
        "abyss_0007_blue_root_07",
        "abyss_0007_blue_root_07 (2)",
        "abyss_0007_blue_root_07 (4)",
        "abyss_0007_blue_root_07 (6)",
        "abyss_0007_blue_root_07 (8)",
        "abyss_0007_blue_root_07 (10)",
        "abyss_0007_blue_root_07 (12)",
        "abyss_0007_blue_root_07 (17)",
        "abyss_0007_blue_root_07 (27)",
        "abyss_0007_blue_root_07 (28)",
        "abyss_0007_blue_root_07 (19)",
        "abyss_0007_blue_root_07 (21)",
        "abyss_0007_blue_root_07 (23)",
        "abyss_0007_blue_root_07 (25)",
        "abyss_0007_blue_root_07 (14)",
        "abyss_0007_blue_root_07 (1)",
        "abyss_0007_blue_root_07 (3)",
        "abyss_0007_blue_root_07 (5)",
        "abyss_0007_blue_root_07 (7)",
        "abyss_0007_blue_root_07 (9)",
        "abyss_0007_blue_root_07 (11)",
        "abyss_0007_blue_root_07 (13)",
        "abyss_0007_blue_root_07 (15)",
        "abyss_0007_blue_root_07 (18)",
        "abyss_0007_blue_root_07 (20)",
        "abyss_0007_blue_root_07 (22)",
        "abyss_0007_blue_root_07 (24)",
        "abyss_0007_blue_root_07 (26)",
        "abyss_0007_blue_root_07 (16)",
        #endregion
        
        #region Lens Grab Damage
        "bg",
        "bg1",
        "bg3",
        "bg5",
        #endregion
    ];

    private static readonly string[] TintedSpriteNames = [
        "haze2 (6)",
        "haze2 (5)",
        "haze2 (1)",
        "haze2 (2)",
        "bg1",
        "bg5",
        "dice_shield_effects_pyramid (5)",
        "dice_shield_effects_pyramid (6)",      
    ];

    private static Dictionary<string, string[]> ShaderToNamesMap = new() {
        ["Sprites-Default-HueShift"] = [
            "Dive Effect",
            
            "flower_ring_burst (7)",
            "streaks (1)",  
            "dots1 (1)",
            "dots2 (1)",
            "flower_ring_burst (4)",
            "flower_ring_burst (5)",
            "ring",
            "ring (1)",
            "Lifeblood Heal Effect Large Variant(Clone)",
            "Soul Burst",
            
            "soul_burst_particles (5)",
            "flower_ring_burst_back (4)",
            "Burst (5)",
            "soul_burst_particles (4)",
            "flower_ring_burst_back (3)",
            "soul_burst_particles (3)",
            "flower_ring_burst (3)",
            
            "streaks",  
            "dots1",
            "dots2",
            "end_particles",
            
            "haze2",
            "haze2 (1)",
            
            "Antic",
            "Base",
            "Base (1)",
            "Base (2)",
            "Base (3)",
            "Base (4)",
            "Base (5)",
            
            "lense",
            "angel",
            
            "Eye_Flare",
            "Eye_Flare2",
            "Main Body",
            "Main Body2",
            
            "haze2 (6)",
            "haze2 (5)",
            "haze2 (1)",
            "haze2 (2)",
            
            "flare_back",
            "flare_front",
            "dice_shield_effects_pyramid (5)",
            "dice_shield_effects_pyramid (6)",
            "dice_shield_effects_pyramid (7)",
            "dice_shield_effects_pyramid (8)",
            
            "abyss_0007_blue_root_07",
            "abyss_0007_blue_root_07 (2)",
            "abyss_0007_blue_root_07 (4)",
            "abyss_0007_blue_root_07 (6)",
            "abyss_0007_blue_root_07 (8)",
            "abyss_0007_blue_root_07 (10)",
            "abyss_0007_blue_root_07 (12)",
            "abyss_0007_blue_root_07 (17)",
            "abyss_0007_blue_root_07 (27)",
            "abyss_0007_blue_root_07 (28)",
            "abyss_0007_blue_root_07 (19)",
            "abyss_0007_blue_root_07 (21)",
            "abyss_0007_blue_root_07 (23)",
            "abyss_0007_blue_root_07 (25)",
            "abyss_0007_blue_root_07 (14)",
            "abyss_0007_blue_root_07 (1)",
            "abyss_0007_blue_root_07 (3)",
            "abyss_0007_blue_root_07 (5)",
            "abyss_0007_blue_root_07 (7)",
            "abyss_0007_blue_root_07 (9)",
            "abyss_0007_blue_root_07 (11)",
            "abyss_0007_blue_root_07 (13)",
            "abyss_0007_blue_root_07 (15)",
            "abyss_0007_blue_root_07 (18)",
            "abyss_0007_blue_root_07 (20)",
            "abyss_0007_blue_root_07 (22)",
            "abyss_0007_blue_root_07 (24)",
            "abyss_0007_blue_root_07 (26)",
            "abyss_0007_blue_root_07 (16)",
            
            "bg",
            "bg1",
            "bg3",
            "bg5",
        ],
        ["Sprites-Screen-HueShift"] = [
            "Angel_eye_beam0003",
            "circle1",
            "circle2",
            "circle3",
        ],
        ["LavaBase-HueShift"] = [
            "Base",
            "Base (1)",
            "Base (2)",
            "Base (3)",
            "Base (4)",
            "Base (5)",
        ],
        ["Sprites-DefaultColorFlash"] = [
            "Blue Angel",
        ],
    };
    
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

        GameManager.instance.StartCoroutine(ColorSceneObjects());
    }

    private static IEnumerator ColorSceneObjects()
    {
        yield return new WaitUntil(() => Object.FindFirstObjectByType<BlueAngelArenaModifier>()?.Ready == true);
        
        foreach (var gameObject in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(obj =>
                     // Don't include manually-placed objects (Ice Parent, Void Parent, etc.)
                     !obj.transform.root.name.Contains("Parent") && 
                     ColoredNames.Contains(obj.name)))
        {
            var colorModifier = AddAngelModeColorModifier(gameObject);
            if (TintedSpriteNames.Contains(gameObject.name))
            {
                colorModifier.isTintedSprite = true;
            } 
            else
            {
                foreach ((string shaderName, string[] names) in ShaderToNamesMap)
                {
                    if (names.Contains(gameObject.name))
                    {
                        colorModifier.shader = AssetManager.Get<Shader>(shaderName);
                    }
                }                
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PersistentBoolItem), nameof(PersistentBoolItem.Awake))]
    private static void CheckBeatElementia(PersistentBoolItem __instance)
    {
        if (__instance.SerializedItemData.ID == nameof(PlayerData.instance.defeatedBlueAngel))
        {
            __instance.SetValueOverride(ElementiaPlugin.Instance.SaveData.DefeatedElementia);   
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayMakerFSM), nameof(PlayMakerFSM.Awake))]
    private static void ModifyPlasmidiaFSM(PlayMakerFSM __instance)
    {
        if (__instance.name != "Blue Angel" || __instance.FsmName != "Control") return;
        
        var blueAngelManager = new GameObject("Blue Angel Manager",
            typeof(AngelModeManager),
            typeof(BlueAngelArenaModifier)
        );
        
        __instance.gameObject.AddComponent<BlueAngelBossModifier>();
        __instance.gameObject.AddComponent<BlueAngelFSMManager>();
    }
    
    private static string[] ColoredPoolObjects = [
      "BlueAngel Heatseeker",
      "BlueAngel Heatseeker Storm Variant",
    ];

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PersonalObjectPool), nameof(PersonalObjectPool.Awake))]
    private static void ModifyPoolObjects(PersonalObjectPool __instance)
    {
        if (__instance.name !=  "Blue Angel") return;
        
        foreach (var pool in __instance.startupPool)
        {
            if (ColoredPoolObjects.Contains(pool.prefab.name))
            {
                AddAngelModeColorModifier(pool.prefab);
            }
        }
    }
    
    private static AngelModeColorModifier AddAngelModeColorModifier(GameObject gameObject)
    {
        if (gameObject.TryGetComponent<AngelModeColorModifier>(out var existingComponent))
        {
            return existingComponent;
        }
        
        return gameObject.AddComponent<AngelModeColorModifier>();
    }
}